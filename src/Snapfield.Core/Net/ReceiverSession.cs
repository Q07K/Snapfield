using Snapfield.Core.Persistence;

namespace Snapfield.Core.Net;

/// <summary>Where a headless receiver puts the controller's input.</summary>
public interface IInputInjector
{
    /// <summary>Warp to a position in the pixel space advertised in Hello.</summary>
    void MoveTo(int x, int y);
    /// <summary>0 = left, 1 = right, 2 = middle.</summary>
    void Button(int button, bool down);
    /// <summary>Windows wheel delta: ±120 per detent, positive is up / right.</summary>
    void Wheel(int delta, bool horizontal);
    /// <summary>A Windows virtual-key code.</summary>
    void Key(int vk, bool down);
    /// <summary>Let go of every held key and button.</summary>
    void ReleaseAll();
}

/// <summary>The receiving machine's clipboard, both directions.</summary>
public interface IReceiverClipboard
{
    /// <summary>The user copied text here; it should go to the controller.</summary>
    event Action<string>? TextChanged;
    /// <summary>The user copied an image here (PNG bytes).</summary>
    event Action<byte[]>? ImageChanged;
    event Action<string>? Status;

    void Apply(string text);
    void ApplyPng(byte[] png);
}

/// <summary>
/// The receiver session shared by the headless receivers (Linux, macOS):
/// accepts one controller, answers Hello with this machine's screens (so it
/// lands on the PC's physical plane like any monitor), and routes input
/// messages into the platform injector. Mirrors the desktop/Android receiver
/// lifecycle: re-listen on drop, keep listening on a wrong-pin attempt.
/// </summary>
public sealed class ReceiverSession : IDisposable
{
    private const int RelistenDelayMs = 500;

    private readonly string _machineId;
    private readonly int _port;
    private readonly Func<string> _pin;
    private readonly MonitorState[] _monitors;
    private readonly IInputInjector _injector;
    private readonly IReceiverClipboard? _clipboard;
    private readonly bool _advertise;
    private readonly Beacon _beacon = new();

    private PeerLink? _link;
    private int _gen;
    private volatile bool _connected;
    private volatile bool _disposed;

    public event Action<string>? Status;

    /// <summary>A controller is on the link right now.</summary>
    public bool IsConnected => _connected;

    /// <param name="clipboard">Null turns clipboard sync off, both directions.</param>
    /// <param name="advertise">False keeps the discovery beacon off (tests).</param>
    public ReceiverSession(string machineId, int port, Func<string> pin,
        MonitorState[] monitors, IInputInjector injector, IReceiverClipboard? clipboard,
        bool advertise = true)
    {
        _machineId = machineId;
        _port = port;
        _pin = pin;
        _monitors = monitors;
        _injector = injector;
        _clipboard = clipboard;
        _advertise = advertise;
        if (_clipboard is null) return; // sync off — nothing to subscribe to
        _clipboard.TextChanged += text =>
        { _link?.Send(NetMessage.ClipboardText(text)); Status?.Invoke($"클립보드 전송 ({text.Length}자)"); };
        _clipboard.ImageChanged += png =>
        { _link?.Send(NetMessage.ClipboardPng(png)); Status?.Invoke($"클립보드 이미지 전송 ({png.Length / 1024}KB)"); };
        _clipboard.Status += s => Status?.Invoke(s);
    }

    public void Start()
    {
        if (_advertise) _beacon.Start(_machineId, _port);
        Listen();
        Status?.Invoke($"연결 대기 중 — 포트 {_port}");
    }

    private void Listen()
    {
        if (_disposed) return;
        var gen = Interlocked.Increment(ref _gen);
        _connected = false;
        try { _link?.Dispose(); } catch { }
        var link = new PeerLink();
        _link = link;
        link.Connected += () =>
        {
            if (!Current(gen)) return;
            _connected = true;
            Status?.Invoke("암호화 연결됨 — 컨트롤러의 hello 대기 중 …");
        };
        link.MessageReceived += m => { if (Current(gen)) OnMessage(link, m); };
        link.Disconnected += reason => { if (Current(gen)) OnDown(reason); };
        link.Listen(_port, _pin());
    }

    private bool Current(int gen) => !_disposed && gen == _gen;

    private void OnDown(string reason)
    {
        _connected = false;
        _injector.ReleaseAll(); // never leave a key/button stuck down on a dead link
        Status?.Invoke(reason.StartsWith("AUTH:", StringComparison.Ordinal)
            ? "연결 코드가 일치하지 않습니다. 계속 대기합니다."
            : $"연결 끊김: {reason} — 다시 대기합니다.");
        var gen = _gen;
        new Thread(() =>
        {
            Thread.Sleep(RelistenDelayMs);
            if (Current(gen)) Listen();
        }) { IsBackground = true, Name = "Snapfield.Relisten" }.Start();
    }

    private void OnMessage(PeerLink link, NetMessage msg)
    {
        if (_clipboard is null && msg.Type is MsgType.Clipboard or MsgType.ClipboardImage) return;
        switch (msg.Type)
        {
            case MsgType.Hello:
                link.Send(NetMessage.Hello(_machineId, _monitors));
                Status?.Invoke($"'{msg.MachineId ?? "controller"}'에 연결됨. 제어 대기 중.");
                break;
            case MsgType.CursorMove: _injector.MoveTo(msg.X, msg.Y); break;
            case MsgType.MouseButton: _injector.Button(msg.Button, msg.Down); break;
            case MsgType.MouseWheel: _injector.Wheel(msg.WheelDelta, msg.Horizontal); break;
            case MsgType.Key: _injector.Key(msg.Vk, msg.Down); break;
            case MsgType.ControlEnter: Status?.Invoke("조작 기기가 이 화면을 넘겨받았습니다."); break;
            case MsgType.ControlLeave:
                _injector.ReleaseAll();
                Status?.Invoke("조작 기기가 이 화면을 떠났습니다.");
                break;
            case MsgType.Clipboard:
                if (msg.Text is { Length: > 0 } text) { _clipboard!.Apply(text); Status?.Invoke($"클립보드 수신 ({text.Length}자)"); }
                break;
            case MsgType.ClipboardImage:
                if (msg.Text is { Length: > 0 } b64)
                    try
                    {
                        var png = Convert.FromBase64String(b64);
                        _clipboard!.ApplyPng(png);
                        Status?.Invoke($"클립보드 이미지 수신 ({png.Length / 1024}KB)");
                    }
                    catch { /* malformed image — skip */ }
                break;
            // Layout / files / ping / switcher: visual or Windows-specific — not consumed here (yet).
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _connected = false;
        Interlocked.Increment(ref _gen);
        _beacon.Dispose();
        try { _link?.Dispose(); } catch { }
    }
}
