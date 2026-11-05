using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using Snapfield.Core.Persistence;

namespace Snapfield.App;

/// <summary>
/// Run-at-login registration. The app requires administrator elevation (see
/// app.manifest — UIPI would otherwise kill hooks/injection over elevated
/// windows), and the HKCU Run key silently skips exes that require elevation.
/// A Task Scheduler logon task with RunLevel=Highest starts the app elevated
/// WITHOUT a UAC prompt — the same pattern Microsoft PowerToys uses.
/// </summary>
public static class StartupTask
{
    private const string TaskName = "Snapfield";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "Snapfield";

    public static bool IsEnabled => SchTasks($"/Query /TN \"{TaskName}\"") == 0;

    public static void Set(bool enable)
    {
        if (enable && Environment.ProcessPath is string exe)
            Register(exe);
        else if (!enable)
            SchTasks($"/Delete /F /TN \"{TaskName}\"");
    }

    /// <summary>
    /// One-time upgrade path: releases before elevation used an HKCU Run entry,
    /// which Windows now skips (it won't launch an exe that requires admin).
    /// Carry the user's autostart choice over to the scheduler task.
    /// </summary>
    public static void MigrateFromRunKey()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key?.GetValue(RunValueName) is null) return;
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
            Set(true);
        }
        catch { /* best-effort */ }
    }

    /// <summary>
    /// Brings an existing task up to date with this exe (see <see cref="LogonTask"/>):
    /// after an update it still starts the old version, and releases before
    /// 0.16.11 registered it on the scheduler's battery-limited defaults.
    /// Never creates one.
    /// </summary>
    public static void Refresh()
    {
        try
        {
            if (Environment.ProcessPath is not string exe) return;
            var xml = SchTasks($"/Query /TN \"{TaskName}\" /XML", out var output) == 0 ? output : null;
            if (LogonTask.ShouldReregister(xml, exe))
                Register(exe);
        }
        catch { /* best-effort */ }
    }

    // schtasks' own switches can't override the battery, time-limit and
    // priority defaults, so the task goes in as XML (UTF-16, as it declares).
    private static void Register(string exe)
    {
        var file = Path.Combine(Path.GetTempPath(), $"Snapfield-task-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, LogonTask.Xml(exe, WindowsIdentity.GetCurrent().User!.Value), Encoding.Unicode);
            SchTasks($"/Create /F /TN \"{TaskName}\" /XML \"{file}\"");
        }
        catch { /* best-effort */ }
        finally { try { File.Delete(file); } catch { } }
    }

    private static int SchTasks(string args) => SchTasks(args, out _);

    private static int SchTasks(string args, out string stdout)
    {
        stdout = "";
        try
        {
            using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
            });
            if (p is null) return -1;
            // Drain while it runs, but never wait on the pipe past the timeout.
            var output = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(10_000) || !output.Wait(1_000)) { try { p.Kill(); } catch { } return -1; }
            stdout = output.Result;
            return p.ExitCode;
        }
        catch { return -1; }
    }
}
