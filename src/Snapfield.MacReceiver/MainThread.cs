using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Snapfield.MacReceiver;

/// <summary>
/// Work for the process's main thread. The text input source calls (한/영
/// switching) and all of AppKit are only allowed there; input arrives on the
/// link's reader thread.
///
/// In a terminal the main thread sits in <see cref="Run"/> draining a queue.
/// As an app bundle the main thread belongs to AppKit's run loop, so the same
/// queue is drained from the main dispatch queue instead.
/// </summary>
public static class MainThread
{
    private static readonly BlockingCollection<Action> Queue = new();

    private delegate void DispatchWork(IntPtr context);
    private static readonly DispatchWork DrainHandler = _ => Drain(); // kept alive: native code holds the pointer
    private static IntPtr _drainPointer, _mainQueue;

    [DllImport("/usr/lib/libSystem.B.dylib")]
    private static extern void dispatch_async_f(IntPtr queue, IntPtr context, IntPtr work);

    /// <summary>Switch to the main dispatch queue. Call before AppKit takes the main thread.</summary>
    public static void UseDispatchQueue()
    {
        // dispatch_get_main_queue() is a macro for the address of this symbol.
        _mainQueue = NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libSystem.B.dylib"), "_dispatch_main_q");
        _drainPointer = Marshal.GetFunctionPointerForDelegate(DrainHandler);
    }

    public static void Post(Action work)
    {
        try { Queue.Add(work); } catch (InvalidOperationException) { return; /* shutting down */ }
        if (_mainQueue != IntPtr.Zero) dispatch_async_f(_mainQueue, IntPtr.Zero, _drainPointer);
    }

    private static void Drain()
    {
        while (Queue.TryTake(out var work))
        {
            try { work(); } catch { /* one failed job must not end the app */ }
        }
    }

    /// <summary>Run queued work on the calling thread until <see cref="Stop"/>.</summary>
    public static void Run()
    {
        foreach (var work in Queue.GetConsumingEnumerable())
        {
            try { work(); } catch { /* one failed job must not end the daemon */ }
        }
    }

    public static void Stop() => Queue.CompleteAdding();
}
