using System.Net;
using System.Net.Sockets;
using Snapfield.Core.Net;
using Snapfield.Core.Persistence;

namespace Snapfield.Core.Tests;

/// <summary>
/// The session the headless receivers (Linux, macOS) share, driven by a real
/// controller link over loopback with the platform parts faked.
/// </summary>
public class ReceiverSessionTests
{
    private const string Pin = "246810";
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(15);

    private sealed class FakeInjector : IInputInjector
    {
        public readonly List<string> Calls = new();
        public readonly ManualResetEventSlim Released = new(false);
        private readonly object _gate = new();

        private void Add(string call) { lock (_gate) Calls.Add(call); }
        public string[] Snapshot() { lock (_gate) return Calls.ToArray(); }

        public void MoveTo(int x, int y) => Add($"move {x},{y}");
        public void Button(int button, bool down) => Add($"button {button} {down}");
        public void Wheel(int delta, bool horizontal) => Add($"wheel {delta} {horizontal}");
        public void Key(int vk, bool down) => Add($"key {vk} {down}");
        public void ReleaseAll() { Add("release"); Released.Set(); }
    }

    private sealed class FakeClipboard : IReceiverClipboard
    {
        public event Action<string>? TextChanged;
        public event Action<byte[]>? ImageChanged;
#pragma warning disable CS0067 // the session subscribes; these tests never raise it
        public event Action<string>? Status;
#pragma warning restore CS0067

        public readonly List<string> AppliedText = new();
        public readonly List<byte[]> AppliedPng = new();

        public void Apply(string text) { lock (AppliedText) AppliedText.Add(text); }
        public void ApplyPng(byte[] png) { lock (AppliedPng) AppliedPng.Add(png); }
        public void RaiseText(string text) => TextChanged?.Invoke(text);
        public void RaiseImage(byte[] png) => ImageChanged?.Invoke(png);
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private static MonitorState[] OneScreen() => new[]
    {
        new MonitorState
        {
            MachineId = "receiver", DeviceId = "screen-1", DisplayName = "screen",
            PixelWidth = 1512, PixelHeight = 982, PhysicalWidthMm = 302, PhysicalHeightMm = 196,
        },
    };

    /// <summary>A started session plus a controller link that has finished the handshake.</summary>
    private sealed class Rig : IDisposable
    {
        public readonly FakeInjector Injector = new();
        public readonly FakeClipboard Clipboard = new();
        public readonly ReceiverSession Session;
        public PeerLink Controller = new();
        public readonly List<NetMessage> Received = new();
        private readonly AutoResetEvent _got = new(false);

        public Rig(bool clipboardOn = true)
        {
            var port = FreePort();
            Session = new ReceiverSession("receiver", port, () => Pin, OneScreen(),
                Injector, clipboardOn ? Clipboard : null, advertise: false);
            Session.Start();

            // The listener binds on its own thread, so an early dial is refused:
            // dial again with a fresh link until one gets through.
            var deadline = DateTime.UtcNow + Wait;
            var up = new ManualResetEventSlim(false);
            while (true)
            {
                var attempt = new PeerLink();
                var down = new ManualResetEventSlim(false);
                attempt.Connected += () => up.Set();
                attempt.Disconnected += _ => down.Set();
                attempt.MessageReceived += m => { lock (Received) Received.Add(m); _got.Set(); };
                Controller = attempt;
                attempt.Connect("127.0.0.1", port, Pin);
                WaitHandle.WaitAny(new[] { up.WaitHandle, down.WaitHandle }, Wait);
                if (up.IsSet || DateTime.UtcNow >= deadline) break;
                attempt.Dispose();
                Thread.Sleep(50);
            }
            Assert.True(up.IsSet, "the controller never connected to the session.");
        }

        public NetMessage WaitFor(MsgType type)
        {
            var deadline = DateTime.UtcNow + Wait;
            while (DateTime.UtcNow < deadline)
            {
                lock (Received)
                {
                    var hit = Received.FirstOrDefault(m => m.Type == type);
                    if (hit is not null) return hit;
                }
                _got.WaitOne(200);
            }
            throw new Xunit.Sdk.XunitException($"no {type} message arrived.");
        }

        public void WaitUntil(Func<bool> condition, string what)
        {
            var deadline = DateTime.UtcNow + Wait;
            while (DateTime.UtcNow < deadline)
            {
                if (condition()) return;
                Thread.Sleep(20);
            }
            throw new Xunit.Sdk.XunitException(what);
        }

        public void Dispose()
        {
            Controller.Dispose();
            Session.Dispose();
        }
    }

    [Fact]
    public void HelloIsAnsweredWithThisMachinesScreens()
    {
        using var rig = new Rig();

        rig.Controller.Send(NetMessage.Hello("controller", Array.Empty<MonitorState>()));

        var hello = rig.WaitFor(MsgType.Hello);
        Assert.Equal("receiver", hello.MachineId);
        var screen = Assert.Single(hello.Monitors!);
        Assert.Equal("screen-1", screen.DeviceId);
        Assert.Equal(1512, screen.PixelWidth);
    }

    [Fact]
    public void InputMessagesReachTheInjectorInOrder()
    {
        using var rig = new Rig();

        rig.Controller.Send(NetMessage.Cursor(100, 200));
        rig.Controller.Send(NetMessage.MouseBtn(0, true));
        rig.Controller.Send(NetMessage.MouseBtn(0, false));
        rig.Controller.Send(NetMessage.Wheel(-120, false));
        rig.Controller.Send(NetMessage.KeyEvent(0x41, 0, true, false));
        rig.Controller.Send(NetMessage.KeyEvent(0x41, 0, false, false));

        rig.WaitUntil(() => rig.Injector.Snapshot().Length >= 6, "not every input message was injected.");
        Assert.Equal(new[]
        {
            "move 100,200", "button 0 True", "button 0 False",
            "wheel -120 False", "key 65 True", "key 65 False",
        }, rig.Injector.Snapshot());
    }

    [Fact]
    public void LeavingReleasesHeldKeys()
    {
        using var rig = new Rig();

        rig.Controller.Send(NetMessage.KeyEvent(0x10, 0, true, false));
        rig.Controller.Send(NetMessage.Leave());

        Assert.True(rig.Injector.Released.Wait(Wait), "ControlLeave did not release held input.");
    }

    [Fact]
    public void ADroppedLinkReleasesHeldKeys()
    {
        using var rig = new Rig();
        rig.Controller.Send(NetMessage.KeyEvent(0x10, 0, true, false));
        rig.WaitUntil(() => rig.Injector.Snapshot().Length >= 1, "the key never arrived.");

        rig.Controller.Dispose();

        Assert.True(rig.Injector.Released.Wait(Wait), "a dropped link left input held down.");
    }

    [Fact]
    public void ClipboardGoesBothWays()
    {
        using var rig = new Rig();
        var png = new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 1, 2, 3 };

        rig.Controller.Send(NetMessage.ClipboardText("from the PC"));
        rig.Controller.Send(NetMessage.ClipboardPng(png));
        rig.WaitUntil(() => { lock (rig.Clipboard.AppliedPng) return rig.Clipboard.AppliedPng.Count == 1; },
            "the PC's clipboard never reached this machine.");
        lock (rig.Clipboard.AppliedText) Assert.Equal(new[] { "from the PC" }, rig.Clipboard.AppliedText);
        Assert.Equal(png, rig.Clipboard.AppliedPng[0]);

        rig.Clipboard.RaiseText("from here");
        Assert.Equal("from here", rig.WaitFor(MsgType.Clipboard).Text);

        rig.Clipboard.RaiseImage(png);
        Assert.Equal(Convert.ToBase64String(png), rig.WaitFor(MsgType.ClipboardImage).Text);
    }

    /// <summary>--no-clipboard: nothing the PC copies may land here either.</summary>
    [Fact]
    public void WithClipboardOffNothingIsAppliedOrSent()
    {
        using var rig = new Rig(clipboardOn: false);

        rig.Controller.Send(NetMessage.ClipboardText("from the PC"));
        rig.Controller.Send(NetMessage.ClipboardPng(new byte[] { 1, 2, 3 }));
        rig.Clipboard.RaiseText("from here");
        // Messages are handled in order: once the key is in and Hello is
        // answered, both clipboard messages have been through as well.
        rig.Controller.Send(NetMessage.KeyEvent(0x41, 0, true, false));
        rig.Controller.Send(NetMessage.Hello("controller", Array.Empty<MonitorState>()));
        rig.WaitUntil(() => rig.Injector.Snapshot().Contains("key 65 True"), "input stopped working.");
        rig.WaitFor(MsgType.Hello);

        Assert.Empty(rig.Clipboard.AppliedText);
        Assert.Empty(rig.Clipboard.AppliedPng);
        lock (rig.Received) Assert.DoesNotContain(rig.Received, m => m.Type == MsgType.Clipboard);
    }

    [Fact]
    public void IsConnectedFollowsTheLink()
    {
        using var rig = new Rig();
        rig.WaitUntil(() => rig.Session.IsConnected, "a live link was not reported as connected.");

        rig.Controller.Dispose();

        rig.WaitUntil(() => !rig.Session.IsConnected, "a dropped link still counted as connected.");
    }

    /// <summary>The controller finds the saved layout by this name; a host name
    /// that changes with the network must not change it.</summary>
    [Fact]
    public void NameFromTheFirstRunIsKeptNextToThePin()
    {
        var dir = Path.Combine(Path.GetTempPath(), "snapfield-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var pin = ReceiverHost.LoadOrCreatePin(dir);
            Assert.Equal("책상-맥", ReceiverHost.LoadOrCreateName(dir, () => "책상-맥"));
            Assert.Equal("책상-맥", ReceiverHost.LoadOrCreateName(dir, () => "dhcp-10-0-0-7"));
            Assert.Equal(pin, ReceiverHost.LoadOrCreatePin(dir));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void PinIsCreatedOnceAndKept()
    {
        var dir = Path.Combine(Path.GetTempPath(), "snapfield-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var first = ReceiverHost.LoadOrCreatePin(dir);
            Assert.Matches("^[0-9]{6}$", first);
            Assert.Equal(first, ReceiverHost.LoadOrCreatePin(dir));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    /// <summary>The Linux receiver wrote this file with a serializer before the
    /// code moved here; a pin saved back then must still load.</summary>
    [Fact]
    public void PinSavedByAnOlderReceiverStillLoads()
    {
        var dir = Path.Combine(Path.GetTempPath(), "snapfield-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "receiver.json"), "{\"Pin\":\"004711\"}");
            Assert.Equal("004711", ReceiverHost.LoadOrCreatePin(dir));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }
}
