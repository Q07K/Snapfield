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

    protected override void OnStartup(StartupEventArgs e)
    {
        // Two instances mean two sets of global input hooks whose SendInput
        // calls wait on each other — under load that wedges input system-wide
        // (observed as a captured-state hang). The app lives in the tray, so a
        // "second launch" is almost always a user who lost the tray icon.
        _singleInstance = new Mutex(initiallyOwned: true, @"Local\Snapfield.SingleInstance", out var isFirst);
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
        _tray = new TrayManager(this);

        ShowMain(MainTab.Connect);

        if (SettingsStore.Load().RestoreOnLaunch)
            Network.RestoreLastSession();
    }

    /// <summary>Shows the main window and optionally jumps to a tab.</summary>
    public void ShowMain(MainTab? tab = null)
    {
        if (_main is null)
        {
            _main = new MainWindow { DataContext = new MainViewModel(Network) };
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
        _tray?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
