using System.Buffers.Binary;
using Snapfield.Core.Diagnostics;
using Xunit;

namespace Snapfield.Core.Tests;

public class TcpSampleTests
{
    [Fact]
    public void Parse_ReadsTheFieldsOfWindowsTcpInfoV0()
    {
        // TCP_INFO_v0 as Windows lays it out (88 bytes, natural alignment).
        var raw = new byte[88];
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(20), 4_200);   // RttUs
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(24), 900);     // MinRttUs
        BinaryPrimitives.WriteUInt64LittleEndian(raw.AsSpan(48), 123_456); // BytesOut
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(68), 2_920);   // BytesRetrans
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(80), 3);       // TimeoutEpisodes

        var s = TcpSample.Parse(raw);

        Assert.Equal(new TcpSample(RttUs: 4_200, MinRttUs: 900, BytesOut: 123_456, BytesRetrans: 2_920, TimeoutEpisodes: 3), s);
    }

    [Fact]
    public void TryRead_OnALiveSocket_ReportsWhatWasActuallySent()
    {
        if (!OperatingSystem.IsWindows()) return; // SIO_TCP_INFO is Windows-only

        // Guards the hand-written struct offsets against the real OS.
        using var listener = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
            System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        listener.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        listener.Listen(1);
        using var client = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
            System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        client.Connect(listener.LocalEndPoint!);
        using var server = listener.Accept();
        client.Send(new byte[5_000]);
        var got = 0;
        var buf = new byte[8_192];
        while (got < 5_000) got += server.Receive(buf);

        var s = TcpSample.TryRead(client);

        Assert.NotNull(s);
        Assert.Equal(5_000UL, s.Value.BytesOut);
        Assert.Equal(0u, s.Value.BytesRetrans);
        Assert.InRange(s.Value.RttUs, 0u, 500_000u);
    }

    [Fact]
    public void Parse_RejectsAShortBuffer()
    {
        Assert.Null(TcpSample.Parse(new byte[40]));
    }
}

public class TcpHealthTrackerTests
{
    private static TcpSample Sample(uint rttUs = 2_000, uint retrans = 0, uint timeouts = 0, ulong bytesOut = 10_000) =>
        new(rttUs, MinRttUs: 800, bytesOut, retrans, timeouts);

    [Fact]
    public void FirstSample_IsLoggedAsTheBaseline()
    {
        var t = new TcpHealthTracker();

        var line = t.Observe(Sample(), nowMs: 0);

        Assert.StartsWith("baseline", line);
    }

    [Fact]
    public void QuietLink_SaysNothingBetweenHeartbeats()
    {
        var t = new TcpHealthTracker();
        t.Observe(Sample(), 0);

        Assert.Null(t.Observe(Sample(), 1_000));
        Assert.Null(t.Observe(Sample(), 59_000));
    }

    [Fact]
    public void QuietLink_HeartbeatsOnceAMinute()
    {
        var t = new TcpHealthTracker();
        t.Observe(Sample(), 0);

        var line = t.Observe(Sample(), 60_000);

        Assert.StartsWith("ok", line);
        Assert.Null(t.Observe(Sample(), 61_000));
    }

    [Fact]
    public void NewRetransmittedBytes_AreReportedAsLoss_WithTheIncrease()
    {
        var t = new TcpHealthTracker();
        t.Observe(Sample(retrans: 1_000, timeouts: 1), 0);

        var line = t.Observe(Sample(retrans: 2_460, timeouts: 2), 1_000);

        Assert.StartsWith("LOSS", line);
        Assert.Contains("retrans+1460B", line);
        Assert.Contains("timeouts+1", line);
    }

    [Fact]
    public void SameRetransmitTotal_IsNotReportedAgain()
    {
        var t = new TcpHealthTracker();
        t.Observe(Sample(retrans: 0), 0);
        t.Observe(Sample(retrans: 1_460), 1_000);

        Assert.Null(t.Observe(Sample(retrans: 1_460), 2_000));
    }

    [Fact]
    public void SlowRoundTrip_IsReported()
    {
        var t = new TcpHealthTracker();
        t.Observe(Sample(), 0);

        var line = t.Observe(Sample(rttUs: 85_000), 1_000);

        Assert.StartsWith("RTT-HIGH", line);
        Assert.Contains("rtt=85.0ms", line);
    }
}

public class DiagLogTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"snapfield-diag-{Guid.NewGuid():N}.log");

    public void Dispose()
    {
        DiagLog.Stop();
        try { File.Delete(_path); } catch { }
    }

    [Fact]
    public void Disabled_WritesNothingAndCreatesNoFile()
    {
        DiagLog.Write("t-a", "hello");

        Assert.False(DiagLog.Enabled);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Started_ARealLinkLogsItsConnectionAndTcpBaseline()
    {
        if (!OperatingSystem.IsWindows()) return;
        var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        var port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        DiagLog.Start(_path);
        using var receiver = new Snapfield.Core.Net.PeerLink();
        using var controller = new Snapfield.Core.Net.PeerLink();
        var up = new CountdownEvent(2);
        receiver.Connected += () => up.Signal();
        controller.Connected += () => up.Signal();
        receiver.Listen(port, "123456");
        Thread.Sleep(300); // the listener binds on its own thread
        controller.Connect("127.0.0.1", port, "123456");
        Assert.True(up.Wait(TimeSpan.FromSeconds(10)), "the links never connected");
        controller.Send(Snapfield.Core.Net.NetMessage.Cursor(10, 20));
        Thread.Sleep(500); // first sample is taken as the link comes up
        DiagLog.Stop();

        var log = File.ReadAllText(_path);
        Assert.Matches($@"link  UP \S*127\.0\.0\.1\]?:{port}\b", log); // dual-stack sockets print [::ffff:127.0.0.1]
        Assert.Contains("tcp   baseline rtt=", log);
    }

    [Fact]
    public void Started_WritesTimestampedLinesInOrder()
    {
        DiagLog.Start(_path);
        DiagLog.Write("t-a", "first");
        DiagLog.Write("t-a", "second");
        DiagLog.Stop(); // flushes

        var lines = File.ReadAllLines(_path).Where(l => l.Contains(" t-a ")).ToArray(); // other tests may log concurrently
        Assert.Equal(2, lines.Length);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} t-a +first$", lines[0]);
        Assert.EndsWith("second", lines[1]);
    }
}
