using System.Windows;
using Snapfield.App.ViewModels;
using Snapfield.Core.Persistence;
using Snapfield.Platform.Monitors;

namespace Snapfield.App;

/// <summary>
/// Tray-resident application with a single main window (three tabs: 연결 · 배치 ·
/// 설정). The network session lives at app level and keeps running when the
/// window is closed to the tray. Exit is via the tray menu only.
/// </summary>
public partial class App : Application
{
    private TrayManager? _tray;
    private MainWindow? _main;

    /// <summary>App-wide network session; survives window close.</summary>
    public NetworkViewModel Network { get; private set; } = null!;

    public bool IsExiting { get; private set; }

    public static new App Current => (App)Application.Current;

    // Held for the app's lifetime; a second instance sees it and bows out.
    private static Mutex? _singleInstance;

    /// <summary>Folder the diagnostic log goes to (diagnostic builds only).</summary>
    public static string DiagDir { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Snapfield", "diag");

    // A build whose exe name contains "diag" (Snapfield-v0.17.0-diag.exe) logs
    // link health and input-path stalls; a normal release never does.
    private static void StartDiagnosticsIfDiagBuild()
    {
        var exe = System.IO.Path.GetFileName(Environment.ProcessPath) ?? "";
        if (!exe.Contains("diag", StringComparison.OrdinalIgnoreCase) &&
            Environment.GetEnvironmentVariable("SNAPFIELD_DIAG") != "1") return;
        try
        {
            var path = System.IO.Path.Combine(DiagDir, $"diag-{Environment.MachineName}-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            Snapfield.Core.Diagnostics.DiagLog.Start(path);
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
            Snapfield.Core.Diagnostics.DiagLog.Write("app", $"Snapfield {v} ({exe}) on {Environment.MachineName}, {Environment.OSVersion.VersionString}, power={System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus}");
        }
        catch { /* diagnostics are best-effort */ }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Two instances mean two sets of global input hooks whose SendInput
        // calls wait on each other — under load that wedges input system-wide
        // (observed as a captured-state hang). The app lives in the tray, so a
        // "second launch" is almost always a user who lost the tray icon.
        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceName, out var isFirst);
        // Started by the previous version's updater: it lets go of the mutex
        // just before launching us, so a short wait covers the handover.
        var updatedFrom = ArgValue(e.Args, UpdatedFromArg);
        if (!isFirst && updatedFrom is not null) isFirst = WaitForSingleInstance(TimeSpan.FromSeconds(15));
        if (!isFirst)
        {
            MessageBox.Show(
                "Snapfield이 이미 실행 중입니다.\n작업 표시줄 오른쪽 트레이의 Snapfield 아이콘을 클릭해 여세요.",
                "Snapfield", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        MonitorEnumerator.EnableDpiAwareness();
        base.OnStartup(e);
        StartDiagnosticsIfDiagBuild();

        // Pre-elevation releases registered autostart via the HKCU Run key,
        // which Windows now skips (the exe requires admin) — move the setting
        // to the elevated scheduler task once.
        StartupTask.MigrateFromRunKey();
        // Each release downloads under a new name, and older ones registered
        // autostart with battery limits — keep an existing task on this exe.
        StartupTask.Refresh();

        // The transparent capture-cursor is a SYSTEM-wide change that survives a
        // crash/kill — heal it unconditionally on every launch, and put the
        // cursor back before dying on any unhandled failure.
        Snapfield.Platform.Input.CursorHider.ForceRestore();
        AppDomain.CurrentDomain.UnhandledException += (_, _) => Snapfield.Platform.Input.CursorHider.ForceRestore();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Snapfield.Platform.Input.CursorHider.ForceRestore();
        DispatcherUnhandledException += (_, _) => Snapfield.Platform.Input.CursorHider.ForceRestore();

        Network = new NetworkViewModel();
        Updates = new UpdateViewModel();
        _tray = new TrayManager(this);
        // With the window open the toast stack shows it; in the tray, a balloon does.
        Updates.Toast += (title, _, _) => { if (_main is not { IsVisible: true }) _tray?.ShowUpdateAvailable(title); };

        ShowMain(MainTab.Connect);

        // An update restart picks the session back up even when restore-on-launch
        // is off: the user was connected a moment ago and only asked for a new version.
        if (e.Args.Contains(ResumeArg))
            Network.ResumeAfterUpdate(ArgValues(e.Args, ResumeHostArg));
        else if (SettingsStore.Load().RestoreOnLaunch)
            Network.RestoreLastSession();

        if (updatedFrom is not null)
        {
            (_main?.DataContext as MainViewModel)?.ShowToast(
                $"{Updates.CurrentVersionText}으로 업데이트했어요", "새 버전으로 다시 시작했어요.", "Ok");
            RemovePreviousExe(updatedFrom);
        }
    }

    // ── In-window update: hand the app over to a freshly downloaded exe ────────
    private const string SingleInstanceName = @"Local\Snapfield.SingleInstance";
    private const string UpdatedFromArg = "--updated-from";
    private const string ResumeArg = "--resume";
    private const string ResumeHostArg = "--resume-host";

    /// <summary>App-wide update check; survives window close.</summary>
    public UpdateViewModel Updates { get; private set; } = null!;

    private static string? ArgValue(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static List<string> ArgValues(string[] args, string name)
    {
        var values = new List<string>();
        for (var i = 0; i + 1 < args.Length; i++)
            if (args[i] == name) values.Add(args[++i]);
        return values;
    }

    private static bool WaitForSingleInstance(TimeSpan timeout)
    {
        try { return _singleInstance!.WaitOne(timeout); }
        catch (AbandonedMutexException) { return true; } // the old instance died holding it — it is ours now
    }

    /// <summary>
    /// Restarts into <paramref name="newExe"/> (already downloaded and verified).
    /// The session and the single-instance mutex go first — two live instances
    /// mean two sets of input hooks — then the new exe starts and this one
    /// exits. Returns false, with the session back up, when the new exe would
    /// not start. UI thread only (the mutex belongs to it).
    /// </summary>
    public bool RestartInto(string newExe)
    {
        var wasActive = Network.IsActive;
        var hosts = Network.ConnectedHosts();
        Network.ShutDown();
        try { _singleInstance?.ReleaseMutex(); } catch (ApplicationException) { /* not held */ }

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(newExe) { UseShellExecute = true };
            psi.ArgumentList.Add(UpdatedFromArg);
            psi.ArgumentList.Add(Environment.ProcessPath ?? "");
            if (wasActive) psi.ArgumentList.Add(ResumeArg);
            foreach (var host in hosts) { psi.ArgumentList.Add(ResumeHostArg); psi.ArgumentList.Add(host); }
            using var started = System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or System.IO.IOException)
        {
            WaitForSingleInstance(TimeSpan.Zero);
            if (wasActive) Network.ResumeAfterUpdate(hosts);
            return false;
        }

        ExitFromTray();
        return true;
    }

    // The previous release's exe would otherwise pile up next to this one, and
    // launching it by mistake would move autostart back to the old version.
    // Only a release download is removed — never a dev, diag or renamed build.
    private static void RemovePreviousExe(string oldExe)
    {
        if (!LogonTask.IsReleaseName(System.IO.Path.GetFileName(oldExe))) return;
        if (string.Equals(oldExe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return;
        new Thread(() =>
        {
            for (var attempt = 0; attempt < 30; attempt++) // the old process may still be exiting
            {
                try { System.IO.File.Delete(oldExe); return; }
                catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { Thread.Sleep(1000); }
            }
        }) { IsBackground = true, Name = "Snapfield.UpdateCleanup" }.Start();
    }

    /// <summary>Shows the main window and optionally jumps to a tab.</summary>
    public void ShowMain(MainTab? tab = null)
    {
        if (_main is null)
        {
            _main = new MainWindow { DataContext = new MainViewModel(Network, Updates) };
            _main.Closed += (_, _) => _main = null;
        }
        if (tab is { } t && _main.DataContext is MainViewModel vm) vm.Tab = t;
        _main.Show();
        if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal;
        _main.Activate();
    }

    public void NotifyHiddenToTray() => _tray?.ShowHideHint();

    public void ExitFromTray()
    {
        IsExiting = true;
        (_main?.DataContext as MainViewModel)?.ShutDown();
        Network.ShutDown();
        Updates.ShutDown();
        _tray?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
