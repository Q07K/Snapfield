using System.Runtime.InteropServices;
using Snapfield.Core.Net;

namespace Snapfield.MacReceiver;

/// <summary>
/// Clipboard sync through NSPasteboard. The pasteboard has no change
/// notification, only a counter that goes up on every write, so a short poll
/// watches the counter and reads the content when it moves.
///
/// Text wins over an image when a copy carries both (a spreadsheet cell, a
/// styled paragraph), the same order the Windows side uses. Echoes are dropped
/// by <see cref="ClipboardEcho"/>, which also keeps a second sync on the same
/// pair of machines from bouncing content back and forth.
/// </summary>
public sealed class MacClipboard : IReceiverClipboard, IDisposable
{
    private const int TextCap = 500_000;
    private const int PngCap = 8 * 1024 * 1024;
    private const int PollMs = 500;
    private const nuint BitmapTypePng = 4; // NSBitmapImageFileTypePNG

    private const string TypeText = "public.utf8-plain-text";
    private const string TypePng = "public.png";
    private const string TypeTiff = "public.tiff";

    public event Action<string>? TextChanged;
    public event Action<byte[]>? ImageChanged;
    public event Action<string>? Status;

    /// <summary>Is there anyone to send to? A copy made with no controller on
    /// the link must not count as sent, or the same copy right after a reconnect
    /// would be dropped as an echo. Unset means always.</summary>
    public Func<bool>? CanSend { get; set; }

    private readonly ClipboardEcho _echo = new();
    private readonly object _gate = new();
    private nint _seenChange = -1;
    private volatile bool _disposed;
    private bool _ready;

    private bool EnsureAppKit()
    {
        if (_ready) return true;
        try
        {
            // NSPasteboard lives in AppKit, which a console process has not loaded.
            NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");
            _ready = ObjC.Class("NSPasteboard") != IntPtr.Zero;
        }
        catch { _ready = false; }
        return _ready;
    }

    private readonly Func<IntPtr>? _pasteboard;

    public MacClipboard() { }

    /// <summary>Tests point this at a private pasteboard, not the user's.</summary>
    internal MacClipboard(Func<IntPtr> pasteboard) => _pasteboard = pasteboard;

    private IntPtr Pasteboard() => _pasteboard?.Invoke()
        ?? ObjC.Send(ObjC.Class("NSPasteboard"), ObjC.Sel("generalPasteboard"));

    internal bool Ready() => EnsureAppKit();

    public void Start()
    {
        if (!Ready())
        {
            Status?.Invoke("클립보드에 접근할 수 없습니다 — 클립보드 동기화 꺼짐.");
            return;
        }
        var t = new Thread(() =>
        {
            // The first pass only notes the counter: whatever was on the
            // clipboard before we started is not synced by surprise.
            var first = true;
            while (!_disposed)
            {
                try { Poll(notify: !first); } catch { /* raced a change — the next pass catches up */ }
                first = false;
                Thread.Sleep(PollMs);
            }
        }) { IsBackground = true, Name = "Snapfield.ClipPoll" };
        t.Start();
    }

    internal void Poll(bool notify)
    {
        string? text = null;
        byte[]? png = null;
        lock (_gate)
        {
            var pool = ObjC.objc_autoreleasePoolPush();
            try
            {
                var pb = Pasteboard();
                var change = ObjC.SendNInt(pb, ObjC.Sel("changeCount"));
                if (change == _seenChange) return;
                _seenChange = change;
                if (!notify || CanSend?.Invoke() == false) return;

                text = ObjC.ToString(ObjC.Send(pb, ObjC.Sel("stringForType:"), ObjC.NSString(TypeText)));
                if (string.IsNullOrEmpty(text)) png = ReadPng(pb);
            }
            finally { ObjC.objc_autoreleasePoolPop(pool); }
        }

        if (!string.IsNullOrEmpty(text))
        {
            if (text.Length <= TextCap && _echo.ShouldSend(ClipboardEcho.TextKey(text)))
                TextChanged?.Invoke(text);
        }
        else if (png is { Length: > 0 } && png.Length <= PngCap && _echo.ShouldSend(ClipboardEcho.BytesKey(png)))
        {
            ImageChanged?.Invoke(png);
        }
    }

    /// <summary>The image on the pasteboard as PNG. Screenshots are PNG already;
    /// most apps copy TIFF, which is converted.</summary>
    private static byte[]? ReadPng(IntPtr pb)
    {
        var dataForType = ObjC.Sel("dataForType:");
        var png = ObjC.Send(pb, dataForType, ObjC.NSString(TypePng));
        if (png != IntPtr.Zero) return ObjC.ToBytes(png);

        var tiff = ObjC.Send(pb, dataForType, ObjC.NSString(TypeTiff));
        if (tiff == IntPtr.Zero) return null;
        var rep = ObjC.Send(ObjC.Class("NSBitmapImageRep"), ObjC.Sel("imageRepWithData:"), tiff);
        if (rep == IntPtr.Zero) return null;
        var noProperties = ObjC.Send(ObjC.Class("NSDictionary"), ObjC.Sel("dictionary"));
        return ObjC.ToBytes(ObjC.Send(rep, ObjC.Sel("representationUsingType:properties:"), BitmapTypePng, noProperties));
    }

    // ── PC → Mac ──────────────────────────────────────────────────────────────
    public void Apply(string text)
    {
        if (!Ready() || !_echo.ShouldApply(ClipboardEcho.TextKey(text))) return;
        Write(pb => ObjC.SendBool(pb, ObjC.Sel("setString:forType:"), ObjC.NSString(text), ObjC.NSString(TypeText)));
    }

    public void ApplyPng(byte[] png)
    {
        if (!Ready() || !_echo.ShouldApply(ClipboardEcho.BytesKey(png))) return;
        Write(pb =>
        {
            var data = ObjC.Send(ObjC.Class("NSData"), ObjC.Sel("dataWithBytes:length:"), png, (nuint)png.Length);
            return ObjC.SendBool(pb, ObjC.Sel("setData:forType:"), data, ObjC.NSString(TypePng));
        });
    }

    private void Write(Func<IntPtr, bool> put)
    {
        lock (_gate)
        {
            var pool = ObjC.objc_autoreleasePoolPush();
            try
            {
                var pb = Pasteboard();
                ObjC.SendNInt(pb, ObjC.Sel("clearContents"));
                put(pb);
                // Our own write moved the counter; it is not a copy to send back.
                _seenChange = ObjC.SendNInt(pb, ObjC.Sel("changeCount"));
            }
            catch { /* the pasteboard refused — the next copy tries again */ }
            finally { ObjC.objc_autoreleasePoolPop(pool); }
        }
    }

    public void Dispose() => _disposed = true;
}
