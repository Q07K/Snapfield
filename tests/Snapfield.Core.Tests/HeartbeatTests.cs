using System.Net;
using System.Net.Sockets;
using Snapfield.Core.Net;
using Snapfield.Core.Persistence;

namespace Snapfield.Core.Tests;

/// <summary>
/// The link heartbeat (v0.17.6). A controller that sleeps or loses Wi-Fi never
/// closes its socket, so the receiver used to sit "connected" until TCP gave up.
/// These run two real PeerLinks through a loopback proxy that can go silent
/// without closing anything — what a dead network looks like from both ends.
/// </summary>
public class HeartbeatTests
{
    private const int Interval = 200;
    private const int Timeout = 1200;

    [Fact]
    public void BeatsKeepAnIdleLinkUpAndNeverReachTheApp()
    {
        using var pair = LinkPair.Start(announce: true);

        Thread.Sleep(Timeout * 3); // several timeouts of app-level silence

        Assert.False(pair.ControllerDown.IsSet, $"controller dropped: {pair.ControllerReason}");
        Assert.False(pair.ReceiverDown.IsSet, $"receiver dropped: {pair.ReceiverReason}");
        Assert.True(pair.ControllerLink.IsConnected && pair.ReceiverLink.IsConnected);
        Assert.DoesNotContain(MsgType.Heartbeat, pair.Seen);
    }

    [Fact]
    public void SilentNetworkDropsBothEndsWithinTheTimeout()
    {
        using var pair = LinkPair.Start(announce: true);
        Thread.Sleep(Interval * 5); // let both sides arm

        pair.Proxy.GoSilent();

        Assert.True(pair.ReceiverDown.Wait(Timeout * 4), "receiver never noticed the silent controller");
        Assert.True(pair.ControllerDown.Wait(Timeout * 4), "controller never noticed the silent receiver");
        Assert.Contains("응답 없음", pair.ReceiverReason);
        Assert.Contains("응답 없음", pair.ControllerReason);
    }

    /// <summary>A peer that never announces heartbeats (any build before
    /// v0.17.6) gets none, and silence never times its link out.</summary>
    [Fact]
    public void PeersThatDoNotAnnounceGetNoBeatsAndNoTimeout()
    {
        using var pair = LinkPair.Start(announce: false);
        Thread.Sleep(Interval * 3);

        var before = pair.Proxy.BytesForwarded;
        Thread.Sleep(Interval * 10);
        Assert.Equal(before, pair.Proxy.BytesForwarded); // nothing on the wire while idle

        pair.Proxy.GoSilent();
        Thread.Sleep(Timeout * 3);
        Assert.False(pair.ControllerDown.IsSet, $"controller dropped: {pair.ControllerReason}");
        Assert.False(pair.ReceiverDown.IsSet, $"receiver dropped: {pair.ReceiverReason}");
    }

    /// <summary>The timeout counts any bytes, not whole messages: a large frame
    /// still streaming in after the timeout has passed is not mistaken for death.</summary>
    [Fact]
    public void ALargeFrameSlowerThanTheTimeoutDoesNotDropTheLink()
    {
        using var pair = LinkPair.Start(announce: true);
        Thread.Sleep(Interval * 5);

        // ~400 KB at ~100 KB/s through the proxy: about 4 s, far past the
        // timeout (and under the 5 s send timeout, which is not under test).
        pair.Proxy.Throttle(bytesPerSecond: 100_000);
        var big = new string('x', 400_000);
        var got = new ManualResetEventSlim(false);
        pair.ReceiverLink.MessageReceived += m => { if (m.Type == MsgType.Clipboard && m.Text?.Length == big.Length) got.Set(); };
        pair.ControllerLink.Send(NetMessage.ClipboardText(big));

        Assert.True(got.Wait(TimeSpan.FromSeconds(20)), $"big frame never arrived (receiver down: {pair.ReceiverReason})");
        Assert.False(pair.ReceiverDown.IsSet, $"receiver dropped: {pair.ReceiverReason}");
    }

    // ── harness ─────────────────────────────────────────────────────────────

    private sealed class LinkPair : IDisposable
    {
        public required PeerLink ControllerLink { get; init; }
        public required PeerLink ReceiverLink { get; init; }
        public required SilenceProxy Proxy { get; init; }
        public ManualResetEventSlim ControllerDown { get; } = new(false);
        public ManualResetEventSlim ReceiverDown { get; } = new(false);
        public string ControllerReason { get; set; } = "";
        public string ReceiverReason { get; set; } = "";
        public List<MsgType> Seen { get; } = new();

        public static LinkPair Start(bool announce)
        {
            var port = FreePort();
            var rx = new PeerLink { HeartbeatIntervalMs = Interval, HeartbeatTimeoutMs = Timeout };
            var tx = new PeerLink { HeartbeatIntervalMs = Interval, HeartbeatTimeoutMs = Timeout };
            var proxy = new SilenceProxy(port);
            var pair = new LinkPair { ControllerLink = tx, ReceiverLink = rx, Proxy = proxy };

            NetMessage Hello(string id) => announce
                ? NetMessage.Hello(id, Array.Empty<MonitorState>())
                : new NetMessage { Type = MsgType.Hello, MachineId = id }; // what an old build sends

            var identified = new ManualResetEventSlim(false);
            rx.MessageReceived += m =>
            {
                lock (pair.Seen) pair.Seen.Add(m.Type);
                if (m.Type == MsgType.Hello) rx.Send(Hello("receiver"));
            };
            tx.MessageReceived += m =>
            {
                lock (pair.Seen) pair.Seen.Add(m.Type);
                if (m.Type == MsgType.Hello) identified.Set();
            };
            rx.Disconnected += r => { pair.ReceiverReason = r; pair.ReceiverDown.Set(); };
            tx.Disconnected += r => { pair.ControllerReason = r; pair.ControllerDown.Set(); };
            tx.Connected += () => tx.Send(Hello("controller"));

            rx.Listen(port, "1234");
            Thread.Sleep(100); // let the listener bind
            tx.Connect("127.0.0.1", proxy.Port, "1234");
            Assert.True(identified.Wait(TimeSpan.FromSeconds(10)), "the Hello exchange never completed");
            return pair;
        }

        public void Dispose()
        {
            ControllerLink.Dispose();
            ReceiverLink.Dispose();
            Proxy.Dispose();
        }
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    /// <summary>Forwards one connection to a target port. <see cref="GoSilent"/>
    /// keeps both sockets open but stops delivering anything — no FIN, no RST,
    /// just nothing, like a peer whose network vanished.</summary>
    private sealed class SilenceProxy : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly List<TcpClient> _sockets = new();
        private volatile bool _silent;
        private volatile int _bytesPerSecond;
        private long _forwarded;

        public int Port { get; }
        public long BytesForwarded => Interlocked.Read(ref _forwarded);
        public void GoSilent() => _silent = true;
        public void Throttle(int bytesPerSecond) => _bytesPerSecond = bytesPerSecond;

        public SilenceProxy(int targetPort)
        {
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            new Thread(() =>
            {
                try
                {
                    var a = _listener.AcceptTcpClient();
                    var b = new TcpClient();
                    b.Connect(IPAddress.Loopback, targetPort);
                    lock (_sockets) { _sockets.Add(a); _sockets.Add(b); }
                    Pump(a, b);
                    Pump(b, a);
                }
                catch { /* disposed */ }
            }) { IsBackground = true }.Start();
        }

        private void Pump(TcpClient from, TcpClient to) => new Thread(() =>
        {
            var buf = new byte[4096];
            try
            {
                var src = from.GetStream();
                var dst = to.GetStream();
                while (true)
                {
                    var rate = _bytesPerSecond;
                    var n = src.Read(buf, 0, rate > 0 ? Math.Min(buf.Length, rate / 50) : buf.Length);
                    if (n <= 0) return;
                    if (_silent) continue; // swallow: the far end hears nothing
                    dst.Write(buf, 0, n);
                    Interlocked.Add(ref _forwarded, n);
                    if (rate > 0) Thread.Sleep(20);
                }
            }
            catch { /* disposed */ }
        }) { IsBackground = true }.Start();

        public void Dispose()
        {
            try { _listener.Stop(); } catch { }
            lock (_sockets) foreach (var s in _sockets) try { s.Close(); } catch { }
        }
    }
}
