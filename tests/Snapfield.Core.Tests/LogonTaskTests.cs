using System.Xml.Linq;
using Snapfield.Core.Persistence;
using Xunit;

namespace Snapfield.Core.Tests;

public class LogonTaskTests
{
    // `schtasks /Query /TN Snapfield /XML` on a PC whose task v0.16.9 registered
    // with `/SC ONLOGON /RL HIGHEST`, i.e. on the scheduler's defaults
    // (GYU, 2026-11; user name and SID replaced).
    private const string OldTaskXml = """
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo>
            <Date>2026-11-05T16:51:33</Date>
            <Author>PC\me</Author>
            <URI>\Snapfield</URI>
          </RegistrationInfo>
          <Principals>
            <Principal id="Author">
              <UserId>S-1-5-21-0-0-0-1001</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
          <Settings>
            <DisallowStartIfOnBatteries>true</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>true</StopIfGoingOnBatteries>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <IdleSettings>
              <Duration>PT10M</Duration>
              <WaitTimeout>PT1H</WaitTimeout>
              <StopOnIdleEnd>true</StopOnIdleEnd>
              <RestartOnIdle>false</RestartOnIdle>
            </IdleSettings>
          </Settings>
          <Triggers>
            <LogonTrigger>
              <StartBoundary>2026-11-05T16:51:00</StartBoundary>
            </LogonTrigger>
          </Triggers>
          <Actions Context="Author">
            <Exec>
              <Command>"C:\Users\me\Downloads\Snapfield-v0.16.9.exe"</Command>
            </Exec>
          </Actions>
        </Task>
        """;

    // The same query for a task registered from LogonTask.Xml (captured from a
    // throwaway registration on the same PC; names replaced).
    private const string CurrentTaskXml = """
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo>
            <URI>\Snapfield</URI>
          </RegistrationInfo>
          <Principals>
            <Principal id="Author">
              <UserId>S-1-5-21-0-0-0-1001</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
          <Settings>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <Priority>5</Priority>
            <IdleSettings>
              <StopOnIdleEnd>true</StopOnIdleEnd>
              <RestartOnIdle>false</RestartOnIdle>
            </IdleSettings>
          </Settings>
          <Triggers>
            <LogonTrigger>
              <UserId>PC\me</UserId>
            </LogonTrigger>
          </Triggers>
          <Actions Context="Author">
            <Exec>
              <Command>"C:\Users\me\Downloads\Snapfield-v0.16.11.exe"</Command>
            </Exec>
          </Actions>
        </Task>
        """;

    private const string OldExe = @"C:\Users\me\Downloads\Snapfield-v0.16.9.exe";
    private const string CurrentExe = @"C:\Users\me\Downloads\Snapfield-v0.16.11.exe";
    private const string Sid = "S-1-5-21-0-0-0-1001";

    [Fact]
    public void ParseCommand_ReadsTheExeFromSchtasksXml()
    {
        // schtasks stores the command quoted; compared with quotes, every
        // launch would look like a different exe.
        Assert.Equal(OldExe, LogonTask.ParseCommand(OldTaskXml));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<?xml version=\"1.0\"?><Task")]
    [InlineData("<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Actions><ComHandler /></Actions></Task>")]
    public void ParseCommand_UnreadableTask_IsNull(string xml)
    {
        Assert.Null(LogonTask.ParseCommand(xml));
    }

    [Theory]
    [InlineData(@"C:\Users\me\Downloads\Snapfield-v0.16.12.exe")]
    [InlineData(@"C:\Users\me\Downloads\Snapfield-v0.16.12 (1).exe")] // Chrome/Edge repeat download
    [InlineData(@"C:\Users\me\Downloads\Snapfield-v0.16.12(1).exe")] // Firefox repeat download
    [InlineData(@"D:\Apps\Snapfield-v0.16.8.exe")] // rolling back is the user's choice too
    public void ShouldReregister_ReleaseDownloadElsewhere_IsTrue(string runningExe)
    {
        if (!OperatingSystem.IsWindows()) return; // elsewhere Path does not split on a backslash

        Assert.True(LogonTask.ShouldReregister(CurrentTaskXml, runningExe));
    }

    [Fact]
    public void ShouldReregister_NoTask_IsFalse()
    {
        // Autostart is off: a launch must never turn it on.
        Assert.False(LogonTask.ShouldReregister(null, CurrentExe));
    }

    [Fact]
    public void ShouldReregister_TaskAlreadyCurrentForThisExe_IsFalse()
    {
        // Paths are case-insensitive on Windows; a case-sensitive compare would
        // re-register the task on every launch.
        Assert.False(LogonTask.ShouldReregister(CurrentTaskXml, @"c:\users\me\downloads\Snapfield-v0.16.11.exe"));
    }

    [Fact]
    public void ShouldReregister_SameExeOnSchedulerDefaults_IsTrue()
    {
        // Registered by a release that left the defaults: still on this exe, but
        // it would skip autostart on battery and get killed on unplug.
        Assert.True(LogonTask.ShouldReregister(OldTaskXml, OldExe));
    }

    [Theory]
    [InlineData(@"C:\src\Snapfield\src\Snapfield.App\bin\Release\net8.0-windows\Snapfield.App.exe")]
    [InlineData(@"C:\Users\me\AppData\Local\Temp\scratch\publish\Snapfield.App.exe")]
    [InlineData(@"C:\Users\me\AppData\Local\Temp\scratch\testbuild\Snapfield-v0.16.10-test.exe")] // named after the release it patches
    [InlineData(@"C:\Users\me\Downloads\Snapfield-main.exe")] // manual CI run, not a release
    public void ShouldReregister_DevBuild_IsFalse(string runningExe)
    {
        // A test build launched from bin/ or a scratch folder must not take over
        // autostart — the folder gets cleaned and the next logon starts nothing.
        Assert.False(LogonTask.ShouldReregister(OldTaskXml, runningExe));
    }

    [Fact]
    public void Xml_StartsOnBatteryAndIsNeverStopped()
    {
        // The scheduler's defaults skip the logon start on battery, stop the app
        // when the PC unplugs, kill it after 72 h, and run it below normal priority.
        var xml = LogonTask.Xml(CurrentExe, Sid);

        Assert.Equal("false", Value(xml, "DisallowStartIfOnBatteries"));
        Assert.Equal("false", Value(xml, "StopIfGoingOnBatteries"));
        Assert.Equal("PT0S", Value(xml, "ExecutionTimeLimit"));
        Assert.Equal("5", Value(xml, "Priority"));
    }

    [Fact]
    public void Xml_StartsThisExeElevatedAtThisUsersLogon()
    {
        var xml = LogonTask.Xml(CurrentExe, Sid);

        Assert.Equal(Sid, Value(xml, "UserId"));
        Assert.Equal("InteractiveToken", Value(xml, "LogonType"));
        Assert.Equal("HighestAvailable", Value(xml, "RunLevel"));
        // Without a user the trigger fires at anyone's logon — and starts a second
        // instance in this user's session when they are signed in too.
        Assert.Equal(Sid, Value(Value(xml, "LogonTrigger", raw: true)!, "UserId"));
        Assert.Equal(CurrentExe, LogonTask.ParseCommand(xml));
    }

    [Fact]
    public void Xml_PathWithAmpersand_SurvivesTheRoundTrip()
    {
        const string exe = @"D:\Tools & Apps\Snapfield-v0.16.11.exe";

        Assert.Equal(exe, LogonTask.ParseCommand(LogonTask.Xml(exe, Sid)));
    }

    // The first element with this local name: its text, or (raw) its markup.
    private static string? Value(string xml, string element, bool raw = false) =>
        XDocument.Parse(xml).Descendants().FirstOrDefault(e => e.Name.LocalName == element) is { } e
            ? raw ? e.ToString() : e.Value
            : null;
}
