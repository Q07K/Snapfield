using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Snapfield.Core.Net;

/// <summary>Start-up chores every headless receiver shares.</summary>
public static class ReceiverHost
{
    public const int DefaultPort = 45654;

    /// <summary>
    /// The pairing code kept in <c>receiver.json</c> under <paramref name="configDir"/>,
    /// made on first run. It stays the same across restarts so the controller's
    /// saved connection keeps working.
    /// </summary>
    public static string LoadOrCreatePin(string configDir) =>
        LoadOrCreate(configDir, "Pin", () => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"));

    /// <summary>
    /// The device name kept next to the pairing code, taken from
    /// <paramref name="current"/> on first run. The controller finds a machine's
    /// saved layout by this name, so it must not follow a host name that changes
    /// with the network.
    /// </summary>
    public static string LoadOrCreateName(string configDir, Func<string> current) =>
        LoadOrCreate(configDir, "Name", current);

    /// <summary>One value of <c>receiver.json</c>; made and saved when missing,
    /// leaving the other values in the file alone.</summary>
    private static string LoadOrCreate(string configDir, string key, Func<string> create)
    {
        var file = Path.Combine(configDir, "receiver.json");
        var settings = new JsonObject();
        try
        {
            if (File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject saved)
            {
                if (saved[key] is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0)
                    return s;
                settings = saved;
            }
        }
        catch { /* corrupt config — regenerate */ }

        var value = create();
        try
        {
            Directory.CreateDirectory(configDir);
            settings[key] = value;
            File.WriteAllText(file, settings.ToJsonString());
        }
        catch { /* unwritable config dir — the value just won't persist */ }
        return value;
    }

    /// <summary>This machine's IPv4 addresses, for the start-up banner.</summary>
    public static IReadOnlyList<string> LocalIps()
    {
        var ips = new List<string>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                        ips.Add(ua.Address.ToString());
            }
        }
        catch { }
        return ips.Count > 0 ? ips : new List<string> { "?" };
    }
}
