using System.Buffers.Binary;
using System.Globalization;
using System.Net.Sockets;

namespace Snapfield.Core.Diagnostics;

/// <summary>
/// What Windows' own TCP stack knows about one connection (SIO_TCP_INFO,
/// TCP_INFO_v0): the smoothed round trip and how much it had to send twice.
/// This is the network's side of the story, measured below the app — a stutter
/// with new retransmits or a long round trip is the link, not Snapfield.
/// </summary>
public readonly record struct TcpSample(uint RttUs, uint MinRttUs, ulong BytesOut, uint BytesRetrans, uint TimeoutEpisodes)
{
    private const int InfoSize = 88;
    private const int SioTcpInfo = unchecked((int)0xD8000027);

    public static TcpSample? Parse(ReadOnlySpan<byte> info)
    {
        if (info.Length < InfoSize) return null;
        return new TcpSample(
            RttUs: BinaryPrimitives.ReadUInt32LittleEndian(info[20..]),
            MinRttUs: BinaryPrimitives.ReadUInt32LittleEndian(info[24..]),
            BytesOut: BinaryPrimitives.ReadUInt64LittleEndian(info[48..]),
            BytesRetrans: BinaryPrimitives.ReadUInt32LittleEndian(info[68..]),
            TimeoutEpisodes: BinaryPrimitives.ReadUInt32LittleEndian(info[80..]));
    }

    /// <summary>Null off Windows, on a closed socket, or on a Windows too old to answer.</summary>
    public static TcpSample? TryRead(Socket socket)
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            var buf = new byte[InfoSize];
            var n = socket.IOControl(SioTcpInfo, BitConverter.GetBytes(0), buf); // version 0
            return n >= InfoSize ? Parse(buf) : null;
        }
        catch { return null; }
    }
}

/// <summary>Turns a once-a-second stream of samples into the few lines worth
/// keeping: the first one, anything that looks like trouble, and a heartbeat.</summary>
public sealed class TcpHealthTracker
{
    private const uint SlowRttUs = 30_000;   // a LAN round trip is a few ms
    private const long HeartbeatMs = 60_000;

    private TcpSample? _last;
    private long _lastLineMs;

    public string? Observe(TcpSample s, long nowMs)
    {
        var prev = _last;
        _last = s;

        string? kind = null;
        var extra = "";
        if (prev is not { } p) kind = "baseline";
        else if (s.BytesRetrans > p.BytesRetrans || s.TimeoutEpisodes > p.TimeoutEpisodes)
        {
            kind = "LOSS";
            extra = $" retrans+{s.BytesRetrans - p.BytesRetrans}B timeouts+{s.TimeoutEpisodes - p.TimeoutEpisodes}";
        }
        else if (s.RttUs >= SlowRttUs) kind = "RTT-HIGH";
        else if (nowMs - _lastLineMs >= HeartbeatMs) kind = "ok";

        if (kind is null) return null;
        _lastLineMs = nowMs;
        return string.Create(CultureInfo.InvariantCulture,
            $"{kind}{extra} rtt={s.RttUs / 1000.0:0.0}ms minrtt={s.MinRttUs / 1000.0:0.0}ms out={s.BytesOut}B retransTotal={s.BytesRetrans}B timeoutsTotal={s.TimeoutEpisodes}");
    }
}
