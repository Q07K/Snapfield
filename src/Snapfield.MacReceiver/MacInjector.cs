using Snapfield.Core.Net;

namespace Snapfield.MacReceiver;

/// <summary>
/// Input injection through Quartz Event Services: synthetic mouse and keyboard
/// events posted at the HID level, so they move the real system cursor and
/// reach whichever app is in front. Needs the Accessibility permission.
///
/// Positions are in the global display space, in points — the same space
/// <see cref="MacScreens"/> advertises to the controller.
/// </summary>
public sealed class MacInjector : IInputInjector, IDisposable
{
    private readonly object _gate = new();
    private readonly IntPtr _source;
    private readonly (double X, double Y, double W, double H) _union;

    private readonly bool[] _buttons = new bool[3];
    private readonly HashSet<int> _pressed = new();   // keycodes held down
    private readonly ClickTracker _clicks = new();
    private readonly WheelSteps _wheel = new();
    private readonly PressOnce _hangul = new();
    private double _x, _y;
    private ulong _modifiers;

    /// <summary>Set to see every key as it is injected (--verbose).</summary>
    public Action<string>? Log { get; set; }

    /// <param name="union">The bounding box of every screen, in points.</param>
    public MacInjector((double X, double Y, double W, double H) union)
    {
        _union = union;
        _x = union.X + union.W / 2;
        _y = union.Y + union.H / 2;
        _source = CG.CGEventSourceCreate(CG.SourceStateHidSystem);
        // By default the system swallows real input for a moment after a
        // synthetic event; the Mac's own mouse and keyboard should stay live.
        if (_source != IntPtr.Zero) CG.CGEventSourceSetLocalEventsSuppressionInterval(_source, 0);
    }

    public void MoveTo(int x, int y)
    {
        lock (_gate)
        {
            var nx = Math.Clamp(x, _union.X, _union.X + _union.W - 1);
            var ny = Math.Clamp(y, _union.Y, _union.Y + _union.H - 1);
            var dx = nx - _x;
            var dy = ny - _y;
            _x = nx; _y = ny;

            // While a button is held the move must be a drag of that button, or
            // nothing follows the cursor (selections, window drags, sliders).
            var (type, button) = _buttons[0] ? (CG.LeftMouseDragged, 0u)
                : _buttons[1] ? (CG.RightMouseDragged, 1u)
                : _buttons[2] ? (CG.OtherMouseDragged, 2u)
                : (CG.MouseMoved, 0u);
            var ev = CG.CGEventCreateMouseEvent(_source, type, new CGPoint(_x, _y), button);
            if (ev == IntPtr.Zero) return;
            CG.CGEventSetIntegerValueField(ev, CG.MouseEventDeltaX, (long)Math.Round(dx));
            CG.CGEventSetIntegerValueField(ev, CG.MouseEventDeltaY, (long)Math.Round(dy));
            Post(ev);
        }
    }

    public void Button(int button, bool down)
    {
        if (button is < 0 or > 2) return;
        lock (_gate)
        {
            if (_buttons[button] == down) return; // a repeated down/up would confuse click counting
            _buttons[button] = down;
            var clicks = down
                ? _clicks.Press(button, _x, _y, Environment.TickCount64)
                : _clicks.Current;
            PostButton(button, down, clicks);
        }
    }

    private void PostButton(int button, bool down, int clicks)
    {
        var type = (button, down) switch
        {
            (0, true) => CG.LeftMouseDown,
            (0, false) => CG.LeftMouseUp,
            (1, true) => CG.RightMouseDown,
            (1, false) => CG.RightMouseUp,
            (_, true) => CG.OtherMouseDown,
            (_, false) => CG.OtherMouseUp,
        };
        var ev = CG.CGEventCreateMouseEvent(_source, type, new CGPoint(_x, _y), (uint)button);
        if (ev == IntPtr.Zero) return;
        CG.CGEventSetIntegerValueField(ev, CG.MouseEventClickState, clicks);
        Post(ev);
    }

    /// <summary>Windows wheel delta → scroll lines. Positive is up on both
    /// sides; horizontally Windows counts right as positive and Quartz left.</summary>
    public void Wheel(int delta, bool horizontal)
    {
        lock (_gate)
        {
            var lines = _wheel.Take(delta, horizontal);
            if (lines == 0) return;
            var ev = horizontal
                ? CG.CGEventCreateScrollWheelEvent2(_source, CG.ScrollUnitLine, 2, 0, -lines, 0)
                : CG.CGEventCreateScrollWheelEvent2(_source, CG.ScrollUnitLine, 1, lines, 0, 0);
            if (ev == IntPtr.Zero) return;
            Post(ev);
        }
    }

    public void Key(int vk, bool down)
    {
        if (vk == MacVkMap.VkHangul)
        {
            // Switch on the first down only; the hook repeats it while held.
            bool press;
            lock (_gate) press = _hangul.Update(down, Environment.TickCount64);
            Log?.Invoke($"키 vk=0x{vk:X2} {(down ? "누름" : "뗌")}{(down && !press ? "(반복)" : "")} → 한/영");
            if (press) MainThread.Post(() =>
            {
                var before = Log is null ? null : InputSource.Current();
                var switched = InputSource.Toggle();
                Log?.Invoke($"입력 소스 {before} → {InputSource.Current()} ({(switched ? "바꿈" : "바꿀 대상 없음")})");
            });
            return;
        }
        if (down) lock (_gate) _hangul.OtherKeyDown();
        if (!MacVkMap.TryGet(vk, out var keycode))
        {
            Log?.Invoke($"키 vk=0x{vk:X2} {(down ? "누름" : "뗌")} → 맥에 대응하는 키 없음");
            return;
        }
        lock (_gate)
        {
            var repeat = false;
            if (down) repeat = !_pressed.Add(keycode);
            else if (!_pressed.Remove(keycode)) return; // an up with no down — nothing to release

            var flag = MacVkMap.ModifierFlag(keycode);
            if (flag != 0)
            {
                if (repeat) return; // a held modifier does not repeat
                _modifiers = ModifiersHeld();
            }
            PostKey(keycode, down, repeat, vk);
        }
    }

    private ulong ModifiersHeld()
    {
        ulong flags = 0;
        foreach (var keycode in _pressed) flags |= MacVkMap.ModifierFlag(keycode);
        return flags;
    }

    private void PostKey(int keycode, bool down, bool repeat, int vk = 0)
    {
        var ev = CG.CGEventCreateKeyboardEvent(_source, (ushort)keycode, down);
        if (ev == IntPtr.Zero) return;
        if (repeat) CG.CGEventSetIntegerValueField(ev, CG.KeyboardEventAutorepeat, 1);
        if (Log is { } log)
        {
            var fromSystem = CG.CGEventGetFlags(ev);
            var sent = MacVkMap.Compose(fromSystem, _modifiers, MacVkMap.KeyFlags(keycode));
            log($"키 vk=0x{vk:X2} {(down ? "누름" : "뗌")}{(repeat ? "(반복)" : "")} → 키코드 {keycode}, 플래그 시스템 0x{fromSystem:X} → 보냄 0x{sent:X}");
        }
        Post(ev, MacVkMap.KeyFlags(keycode));
    }

    /// <summary>Stamp the flags on the event and send it.</summary>
    private void Post(IntPtr ev, ulong keyFlags = 0)
    {
        var flags = MacVkMap.Compose(CG.CGEventGetFlags(ev), _modifiers, keyFlags);
        CG.CGEventSetFlags(ev, flags);
        CG.CGEventPost(CG.HidEventTap, ev);
        CF.CFRelease(ev);
    }

    /// <summary>Release everything (control left / link dropped): a key or
    /// button left down would keep typing or dragging on the Mac.</summary>
    public void ReleaseAll()
    {
        lock (_gate)
        {
            // Ordinary keys first, then modifiers, so nothing fires un-modified.
            var held = _pressed.OrderBy(k => MacVkMap.ModifierFlag(k) != 0).ToArray();
            foreach (var keycode in held)
            {
                _pressed.Remove(keycode);
                if (MacVkMap.ModifierFlag(keycode) != 0) _modifiers = ModifiersHeld();
                PostKey(keycode, down: false, repeat: false);
            }
            _modifiers = 0;
            for (var b = 0; b < _buttons.Length; b++)
            {
                if (!_buttons[b]) continue;
                _buttons[b] = false;
                PostButton(b, down: false, _clicks.Current);
            }
            _wheel.Reset();
            _hangul.Reset();
        }
    }

    public void Dispose()
    {
        ReleaseAll();
        if (_source != IntPtr.Zero) CF.CFRelease(_source);
    }
}
