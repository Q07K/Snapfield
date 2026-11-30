using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Snapfield.Core.Persistence;

/// <summary>
/// The run-at-login scheduler task: what it contains, and when an existing one
/// must be registered again. Every release downloads under its own name
/// (Snapfield-v0.16.10.exe), so a task keeps starting the exe that registered
/// it — after an update, the next reboot silently brings the old version back.
/// Releases before 0.16.11 also left the scheduler's defaults, which skip the
/// logon start on battery, stop the app when the PC unplugs, kill it after 72 h
/// and run it below normal priority.
/// </summary>
public static class LogonTask
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    private static readonly (string Name, string Value)[] Overrides =
    [
        ("DisallowStartIfOnBatteries", "false"),
        ("StopIfGoingOnBatteries", "false"),
        ("ExecutionTimeLimit", "PT0S"), // no limit
        ("Priority", "5"), // 4–6 = normal; the default 7 is below normal
    ];

    // CI names release assets Snapfield-v<version>.exe; browsers add " (1)" or
    // "(1)" to a repeat download.
    private static readonly Regex ReleaseName = new(@"^Snapfield-v\d+\.\d+\.\d+( ?\(\d+\))?\.exe$", RegexOptions.IgnoreCase);

    /// <summary>Whether a file name is a release download (<c>Snapfield-vX.Y.Z.exe</c>), not a dev or renamed test build.</summary>
    public static bool IsReleaseName(string fileName) => ReleaseName.IsMatch(fileName);

    /// <summary>
    /// The task for <paramref name="exe"/> as <c>schtasks /Create /XML</c> input:
    /// at this user's logon, elevated without a UAC prompt, with the defaults
    /// above overridden.
    /// </summary>
    public static string Xml(string exe, string userSid)
    {
        var task = new XElement(Ns + "Task", new XAttribute("version", "1.2"),
            new XElement(Ns + "Principals",
                new XElement(Ns + "Principal", new XAttribute("id", "Author"),
                    new XElement(Ns + "UserId", userSid),
                    new XElement(Ns + "LogonType", "InteractiveToken"),
                    new XElement(Ns + "RunLevel", "HighestAvailable"))),
            new XElement(Ns + "Settings", Overrides.Select(s => new XElement(Ns + s.Name, s.Value))),
            new XElement(Ns + "Triggers", new XElement(Ns + "LogonTrigger", new XElement(Ns + "UserId", userSid))),
            new XElement(Ns + "Actions", new XAttribute("Context", "Author"),
                new XElement(Ns + "Exec", new XElement(Ns + "Command", $"\"{exe}\""))));
        using var writer = new StringWriter(); // declares encoding="utf-16" — save the file as UTF-16
        new XDocument(task).Save(writer);
        return writer.ToString();
    }

    /// <summary>The exe the task runs (Task/Actions/Exec/Command, stored quoted); null when there is none.</summary>
    public static string? ParseCommand(string taskXml) => Command(Parse(taskXml));

    /// <summary>
    /// Whether the task (<c>schtasks /Query /XML</c> output; null when there is
    /// none) should be registered again for <paramref name="runningExe"/>.
    /// A missing or unreadable task is never touched — autostart off stays off.
    /// Only a release download takes over a task that points elsewhere: a dev
    /// build (Snapfield.App.exe in bin/, a renamed copy in a scratch folder)
    /// would leave autostart on an exe that gets cleaned away.
    /// </summary>
    public static bool ShouldReregister(string? taskXml, string runningExe)
    {
        var task = taskXml is null ? null : Parse(taskXml);
        if (Command(task) is not string command) return false;
        if (!string.Equals(command, runningExe, StringComparison.OrdinalIgnoreCase))
            return ReleaseName.IsMatch(Path.GetFileName(runningExe));
        var settings = task!.Element(Ns + "Settings");
        return !Overrides.All(s => settings?.Element(Ns + s.Name)?.Value == s.Value);
    }

    private static XElement? Parse(string taskXml)
    {
        try { return XDocument.Parse(taskXml).Root; }
        catch (XmlException) { return null; }
    }

    private static string? Command(XElement? task) =>
        task?.Element(Ns + "Actions")?.Element(Ns + "Exec")?.Element(Ns + "Command")?.Value.Trim().Trim('"');
}
