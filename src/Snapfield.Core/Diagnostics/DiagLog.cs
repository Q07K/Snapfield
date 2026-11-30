using System.Collections.Concurrent;
using System.Text;

namespace Snapfield.Core.Diagnostics;

/// <summary>
/// Opt-in diagnostic log for "is it the network or is it us" questions: link
/// health, send stalls, slow hook callbacks. Off unless <see cref="Start"/> is
/// called (diagnostic builds only), and then <see cref="Write"/> only queues —
/// callers include the low-level hook threads, which must never wait on disk.
/// </summary>
public static class DiagLog
{
    private static readonly object Gate = new();
    private static ConcurrentQueue<string>? _queue;
    private static AutoResetEvent? _wake;
    private static Thread? _thread;
    private static volatile bool _enabled;

    public static bool Enabled => _enabled;

    public static void Start(string path)
    {
        lock (Gate)
        {
            if (_enabled) return;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var queue = new ConcurrentQueue<string>();
            var wake = new AutoResetEvent(false);
            _queue = queue; _wake = wake;
            _enabled = true;
            _thread = new Thread(() => Drain(path, queue, wake)) { IsBackground = true, Name = "Snapfield.DiagLog" };
            _thread.Start();
        }
    }

    public static void Write(string category, string text)
    {
        if (!_enabled) return;
        _queue?.Enqueue($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {category,-5} {text}");
        try { _wake?.Set(); } catch (ObjectDisposedException) { }
    }

    /// <summary>Flushes what is queued and closes the file.</summary>
    public static void Stop()
    {
        lock (Gate)
        {
            if (!_enabled) return;
            _enabled = false;
            _wake!.Set();
            _thread!.Join(2000);
            _wake.Dispose();
            _queue = null; _wake = null; _thread = null;
        }
    }

    private static void Drain(string path, ConcurrentQueue<string> queue, AutoResetEvent wake)
    {
        try
        {
            using var file = new StreamWriter(path, append: true, new UTF8Encoding(false));
            while (true)
            {
                var running = _enabled; // read BEFORE draining: a line queued just before Stop is still written
                while (queue.TryDequeue(out var line)) file.WriteLine(line);
                file.Flush();
                if (!running) return;
                wake.WaitOne(1000);
            }
        }
        catch { /* diagnostics must never take the app down */ }
    }
}
