using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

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
    public static string LoadOrCreatePin(string configDir)
    {
        var file = Path.Combine(configDir, "receiver.json");
        try
        {
            if (File.Exists(file))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("Pin", out var saved) &&
                    saved.ValueKind == JsonValueKind.String &&
                    saved.GetString() is { Length: > 0 } p)
                    return p;
            }
        }
        catch { /* corrupt config — regenerate */ }

        var pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        try
        {
            Directory.CreateDirectory(configDir);
            File.WriteAllText(file, $"{{\"Pin\":\"{pin}\"}}");
        }
        catch { /* unwritable config dir — pin just won't persist */ }
        return pin;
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
