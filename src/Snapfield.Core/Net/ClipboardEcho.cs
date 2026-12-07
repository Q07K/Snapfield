using System.Security.Cryptography;
using System.Text;

namespace Snapfield.Core.Net;

/// <summary>
/// Keeps clipboard sync from feeding itself (GitHub #6). Another sync on the
/// same pair of devices — Windows Phone Link with clipboard sync on — rewrites
/// whatever Snapfield just delivered as a fresh copy of its own, so the
/// content came straight back and went out again, forever.
///
/// Every clipboard content this end sent or applied is remembered for
/// <see cref="Window"/>. The same content again inside that window is an echo:
/// don't send it, and don't write it to the clipboard either (the write alone
/// would wake the other sync up again). One dropped echo ends the loop, since
/// nothing else drives it. The window is bounded so copying the same thing
/// again later still goes through.
///
/// The Android receiver mirrors this in <c>ClipboardEcho.kt</c>.
/// </summary>
public sealed class ClipboardEcho
{
    /// <summary>Long enough for a slow round trip through another sync.</summary>
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(15);

    private const int Capacity = 16;

    private readonly TimeSpan _window;
    private readonly Func<long> _nowMs;
    private readonly object _gate = new();
    private readonly List<(string Key, long AtMs)> _recent = new();

    public ClipboardEcho() : this(DefaultWindow, () => Environment.TickCount64) { }

    public ClipboardEcho(TimeSpan window, Func<long> nowMs)
    {
        _window = window;
        _nowMs = nowMs;
    }

    public TimeSpan Window => _window;

    /// <summary>
    /// A local clipboard change is about to go out. True: send it (and it is
    /// now remembered). False: it is what we just sent or applied — drop it.
    /// </summary>
    public bool ShouldSend(string key) => Claim(key);

    /// <summary>
    /// Content arrived from the peer. True: write it to the clipboard (and it
    /// is now remembered). False: we just sent or applied the same thing, so
    /// the clipboard already has it — rewriting would only restart the echo.
    /// </summary>
    public bool ShouldApply(string key) => Claim(key);

    /// <summary>Remember content this end put on the clipboard or sent by other means.</summary>
    public void Note(string key)
    {
        lock (_gate) { Prune(_nowMs()); Remember(key, _nowMs()); }
    }

    private bool Claim(string key)
    {
        lock (_gate)
        {
            var now = _nowMs();
            Prune(now);
            foreach (var (k, _) in _recent)
                if (k == key) return false;
            Remember(key, now);
            return true;
        }
    }

    private void Remember(string key, long now)
    {
        _recent.RemoveAll(e => e.Key == key);
        _recent.Add((key, now));
        if (_recent.Count > Capacity) _recent.RemoveAt(0);
    }

    private void Prune(long now)
    {
        var limit = (long)_window.TotalMilliseconds;
        _recent.RemoveAll(e => now - e.AtMs > limit);
    }

    public static string TextKey(string text) =>
        "t:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string BytesKey(byte[] data) =>
        "b:" + Convert.ToHexString(SHA256.HashData(data));
}
