namespace Snapfield.MacReceiver;

/// <summary>
/// Turns Windows wheel deltas (±120 per detent) into whole scroll lines. A
/// detent is three lines, the Windows default. Free-spinning wheels send many
/// small deltas, so the remainder carries over instead of being dropped.
/// </summary>
public sealed class WheelSteps
{
    public const int DeltaPerLine = 40;

    private int _vertical, _horizontal;

    /// <summary>Lines to scroll now for this delta; 0 while the remainder builds up.</summary>
    public int Take(int delta, bool horizontal)
    {
        ref var acc = ref (horizontal ? ref _horizontal : ref _vertical);
        // A reversal starts over: leftover from the old direction must not eat
        // the first movement of the new one.
        if (acc != 0 && Math.Sign(acc) != Math.Sign(delta)) acc = 0;
        acc += delta;
        var lines = acc / DeltaPerLine;
        acc -= lines * DeltaPerLine;
        return lines;
    }

    public void Reset() => _vertical = _horizontal = 0;
}

/// <summary>
/// A key that switches something once per press. The PC's keyboard hook repeats
/// the down while the key is held; only the first one counts.
/// </summary>
public sealed class PressOnce
{
    private bool _held;

    /// <summary>True when this is the first down of a press.</summary>
    public bool Update(bool down)
    {
        var first = down && !_held;
        _held = down;
        return first;
    }

    public void Reset() => _held = false;
}

/// <summary>
/// macOS wants every mouse-down to say which click of a run it is; that number
/// is what makes a double-click select a word. Counts presses of one button
/// that land close together in time and place.
/// </summary>
public sealed class ClickTracker
{
    public const int IntervalMs = 500;
    public const double SlopPoints = 4;

    private int _button = -1;
    private long _atMs;
    private double _x, _y;
    private int _count;

    /// <summary>Call on mouse-down; returns the click number (1, 2, 3 …).</summary>
    public int Press(int button, double x, double y, long nowMs)
    {
        var again = button == _button
            && nowMs - _atMs <= IntervalMs
            && Math.Abs(x - _x) <= SlopPoints
            && Math.Abs(y - _y) <= SlopPoints;
        _count = again ? _count + 1 : 1;
        _button = button; _atMs = nowMs; _x = x; _y = y;
        return _count;
    }

    /// <summary>The click number of the press still in progress, for its mouse-up.</summary>
    public int Current => Math.Max(1, _count);
}
