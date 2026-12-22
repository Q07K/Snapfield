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
/// the down while the key is held; only the first one counts. The up cannot be
/// relied on to tell presses apart: Windows emits a dedicated 한/영 key's scan
/// code once per press, with no separate up. So a down is a repeat only while
/// downs keep coming at the pace of a held key.
/// </summary>
public sealed class PressOnce
{
    /// <summary>Windows waits about 1 s at most before the first repeat, and
    /// less between the rest; the margin is for the network.</summary>
    public const int RepeatGapMs = 1200;

    private bool _held;
    private long _atMs;

    /// <summary>True when this is the first down of a press.</summary>
    public bool Update(bool down, long nowMs)
    {
        var first = down && !(_held && nowMs - _atMs <= RepeatGapMs);
        _held = down;
        _atMs = nowMs;
        return first;
    }

    /// <summary>Another key went down: only the last key pressed repeats, so
    /// the next down of this one is a new press.</summary>
    public void OtherKeyDown() => _held = false;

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
