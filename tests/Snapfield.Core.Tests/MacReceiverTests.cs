using Snapfield.MacReceiver;

namespace Snapfield.Core.Tests;

public class MacVkMapTests
{
    [Fact]
    public void EveryLetterAndDigitHasItsOwnKey()
    {
        var keycodes = new HashSet<int>();
        for (var vk = 0x41; vk <= 0x5A; vk++)
        {
            Assert.True(MacVkMap.TryGet(vk, out var key), $"letter 0x{vk:X} is not mapped.");
            Assert.True(keycodes.Add(key), $"letter 0x{vk:X} shares keycode {key} with another key.");
        }
        for (var vk = 0x30; vk <= 0x39; vk++)
        {
            Assert.True(MacVkMap.TryGet(vk, out var key), $"digit 0x{vk:X} is not mapped.");
            Assert.True(keycodes.Add(key), $"digit 0x{vk:X} shares keycode {key} with another key.");
        }
    }

    /// <summary>Spot checks against the Carbon kVK_ANSI_* table, which is not alphabetical.</summary>
    [Theory]
    [InlineData(0x41, 0)]   // A
    [InlineData(0x43, 8)]   // C
    [InlineData(0x56, 9)]   // V
    [InlineData(0x5A, 6)]   // Z
    [InlineData(0x30, 29)]  // 0
    [InlineData(0x35, 23)]  // 5
    [InlineData(0x36, 22)]  // 6
    [InlineData(0x0D, 36)]  // Enter
    [InlineData(0x20, 49)]  // Space
    [InlineData(0x1B, 53)]  // Esc
    [InlineData(0x25, 123)] // Left
    [InlineData(0x70, 122)] // F1
    [InlineData(0x7B, 111)] // F12
    public void KnownKeysLandOnTheirMacKeycode(int vk, int expected)
    {
        Assert.True(MacVkMap.TryGet(vk, out var key));
        Assert.Equal(expected, key);
    }

    /// <summary>Physical position: the key next to the space bar is Option, the Windows key is Command.</summary>
    [Theory]
    [InlineData(0xA2, MacVkMap.Control, MacVkMap.FlagControl)]
    [InlineData(0xA3, MacVkMap.RightControl, MacVkMap.FlagControl)]
    [InlineData(0xA4, MacVkMap.Option, MacVkMap.FlagOption)]
    [InlineData(0xA5, MacVkMap.RightOption, MacVkMap.FlagOption)]
    [InlineData(0x5B, MacVkMap.Command, MacVkMap.FlagCommand)]
    [InlineData(0x5C, MacVkMap.RightCommand, MacVkMap.FlagCommand)]
    [InlineData(0xA0, MacVkMap.Shift, MacVkMap.FlagShift)]
    [InlineData(0xA1, MacVkMap.RightShift, MacVkMap.FlagShift)]
    public void ModifiersKeepTheirPhysicalPosition(int vk, int keycode, ulong flag)
    {
        Assert.True(MacVkMap.TryGet(vk, out var key));
        Assert.Equal(keycode, key);
        Assert.Equal(flag, MacVkMap.ModifierFlag(key));
    }

    [Fact]
    public void OrdinaryKeysCarryNoModifierFlag()
    {
        Assert.True(MacVkMap.TryGet(0x41, out var a));
        Assert.Equal(0UL, MacVkMap.ModifierFlag(a));
    }

    /// <summary>fn-D starts dictation on a Mac, fn-E the emoji picker, and so
    /// on: a letter must never go out with the function bit, whatever the
    /// system put on the event.</summary>
    [Fact]
    public void AnInheritedFunctionBitIsNotSentWithALetter()
    {
        Assert.True(MacVkMap.TryGet(0x44, out var d));
        const ulong nonCoalesced = 0x100, capsLock = 0x10000;
        var fromSystem = nonCoalesced | capsLock | MacVkMap.FlagFunction | MacVkMap.FlagNumericPad | MacVkMap.FlagCommand;

        var sent = MacVkMap.Compose(fromSystem, MacVkMap.FlagShift, MacVkMap.KeyFlags(d));

        Assert.Equal(nonCoalesced | capsLock | MacVkMap.FlagShift, sent);
    }

    [Theory]
    [InlineData(0x25, MacVkMap.FlagFunction | MacVkMap.FlagNumericPad)] // Left
    [InlineData(0x24, MacVkMap.FlagFunction)]                           // Home
    [InlineData(0x74, MacVkMap.FlagFunction)]                           // F5
    [InlineData(0x65, MacVkMap.FlagNumericPad)]                         // Numpad 5
    [InlineData(0x41, 0UL)]                                             // A
    [InlineData(0x20, 0UL)]                                             // Space
    [InlineData(0x0D, 0UL)]                                             // Enter
    public void KeysCarryTheFlagsARealKeyboardSends(int vk, ulong expected)
    {
        Assert.True(MacVkMap.TryGet(vk, out var keycode));
        Assert.Equal(expected, MacVkMap.KeyFlags(keycode));
    }

    /// <summary>한/영 switches the input source; it must not also type a key.</summary>
    [Fact]
    public void HangulKeyIsNotAKeycode() => Assert.False(MacVkMap.TryGet(MacVkMap.VkHangul, out _));
}

public class WheelStepsTests
{
    [Fact]
    public void OneDetentIsThreeLines()
    {
        var wheel = new WheelSteps();
        Assert.Equal(3, wheel.Take(120, horizontal: false));
        Assert.Equal(-3, wheel.Take(-120, horizontal: false));
    }

    [Fact]
    public void SmallDeltasAddUpInsteadOfVanishing()
    {
        var wheel = new WheelSteps();
        var lines = 0;
        for (var i = 0; i < 12; i++) lines += wheel.Take(10, horizontal: false); // one detent, in crumbs
        Assert.Equal(3, lines);
    }

    [Fact]
    public void ReversingDropsTheLeftover()
    {
        var wheel = new WheelSteps();
        Assert.Equal(0, wheel.Take(30, horizontal: false));
        // Without the reset the +30 would cancel most of this and nothing would scroll.
        Assert.Equal(-1, wheel.Take(-40, horizontal: false));
    }

    [Fact]
    public void AxesAreCountedApart()
    {
        var wheel = new WheelSteps();
        Assert.Equal(0, wheel.Take(30, horizontal: false));
        Assert.Equal(0, wheel.Take(30, horizontal: true));
        Assert.Equal(1, wheel.Take(10, horizontal: true));
        Assert.Equal(1, wheel.Take(10, horizontal: false));
    }
}

public class PressOnceTests
{
    [Fact]
    public void AHeldKeyCountsOnce()
    {
        var key = new PressOnce();
        Assert.True(key.Update(down: true, nowMs: 0));
        Assert.False(key.Update(down: true, nowMs: 1000)); // the longest delay Windows offers
        for (var t = 1500; t <= 10_000; t += 500)          // and its slowest repeat
            Assert.False(key.Update(down: true, nowMs: t));
        Assert.False(key.Update(down: false, nowMs: 10_010));
        Assert.True(key.Update(down: true, nowMs: 10_050));
    }

    /// <summary>A dedicated 한/영 key may never report its up.</summary>
    [Fact]
    public void WithNoUpALaterDownIsANewPress()
    {
        var key = new PressOnce();
        Assert.True(key.Update(down: true, nowMs: 0));
        Assert.True(key.Update(down: true, nowMs: 2000));
        Assert.True(key.Update(down: true, nowMs: 4000));
    }

    /// <summary>Another key going down ends the repeat, so what follows is a
    /// new press however soon it comes: 한/영, a letter, 한/영.</summary>
    [Fact]
    public void WithNoUpADownAfterAnotherKeyIsANewPress()
    {
        var key = new PressOnce();
        Assert.True(key.Update(down: true, nowMs: 0));
        key.OtherKeyDown();
        Assert.True(key.Update(down: true, nowMs: 300));
        Assert.False(key.Update(down: true, nowMs: 800));
    }

    /// <summary>The up can be lost when control leaves mid-press.</summary>
    [Fact]
    public void ResetForgetsAHeldKey()
    {
        var key = new PressOnce();
        key.Update(down: true, nowMs: 0);
        key.Reset();
        Assert.True(key.Update(down: true, nowMs: 100));
    }
}

public class ClickTrackerTests
{
    [Fact]
    public void QuickPressesInPlaceCountUp()
    {
        var clicks = new ClickTracker();
        Assert.Equal(1, clicks.Press(0, 100, 100, nowMs: 1000));
        Assert.Equal(2, clicks.Press(0, 101, 100, nowMs: 1200));
        Assert.Equal(3, clicks.Press(0, 101, 101, nowMs: 1400));
        Assert.Equal(3, clicks.Current);
    }

    [Fact]
    public void ASlowSecondPressStartsOver()
    {
        var clicks = new ClickTracker();
        clicks.Press(0, 100, 100, nowMs: 1000);
        Assert.Equal(1, clicks.Press(0, 100, 100, nowMs: 1000 + ClickTracker.IntervalMs + 1));
    }

    [Fact]
    public void APressSomewhereElseStartsOver()
    {
        var clicks = new ClickTracker();
        clicks.Press(0, 100, 100, nowMs: 1000);
        Assert.Equal(1, clicks.Press(0, 140, 100, nowMs: 1100));
    }

    [Fact]
    public void AnotherButtonStartsOver()
    {
        var clicks = new ClickTracker();
        clicks.Press(0, 100, 100, nowMs: 1000);
        Assert.Equal(1, clicks.Press(1, 100, 100, nowMs: 1100));
    }
}

public class InputSourcePickTests
{
    private const string Abc = "com.apple.keylayout.ABC";
    private const string Us = "com.apple.keylayout.US";
    private const string Korean = "com.apple.inputmethod.Korean.2SetKorean";
    private const string Japanese = "com.apple.inputmethod.Kotoeri.RomajiTyping.Japanese";

    [Fact]
    public void FromLatinGoesToKorean() =>
        Assert.Equal(Korean, InputSource.PickTarget(Abc, new[] { Abc, Japanese, Korean }));

    [Fact]
    public void FromKoreanGoesBackToLatin() =>
        Assert.Equal(Abc, InputSource.PickTarget(Korean, new[] { Korean, Abc }));

    [Fact]
    public void AbcOrUsIsPreferredOverOtherLayouts() =>
        Assert.Equal(Us, InputSource.PickTarget(Korean, new[] { "com.apple.keylayout.Dvorak", Us, Korean }));

    [Fact]
    public void WithoutKoreanAnotherInputMethodWillDo() =>
        Assert.Equal(Japanese, InputSource.PickTarget(Abc, new[] { Abc, Japanese }));

    [Fact]
    public void NothingToSwitchToIsNull()
    {
        Assert.Null(InputSource.PickTarget(Abc, new[] { Abc }));
        Assert.Null(InputSource.PickTarget(Korean, new[] { Korean }));
    }
}

/// <summary>
/// The parts that call into macOS, run for real — on a Mac only. They look but
/// do not touch: no input is posted, and the clipboard test uses a private
/// pasteboard, not the user's.
/// </summary>
public class MacNativeTests
{
    [Fact]
    public void ScreensAreDetectedWithARealSize()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var screens = MacScreens.Detect(overrideMm: null);

        Assert.NotEmpty(screens);
        Assert.All(screens, s =>
        {
            Assert.True(s.W > 0 && s.H > 0, $"{s.Name} has no size.");
            Assert.True(s.MmW >= 10 && s.MmH >= 10, $"{s.Name} has no physical size.");
        });
        Assert.Equal(screens.Count, screens.Select(s => s.Id).Distinct().Count());

        var monitors = MacScreens.AsMonitors(screens, "mac");
        Assert.All(monitors, m => Assert.Equal("mac", m.MachineId));
        var (_, _, w, h) = MacScreens.Union(screens);
        Assert.True(w >= screens.Max(s => s.W) && h >= screens.Max(s => s.H));
    }

    [Fact]
    public void ManualSizeAppliesToTheMainScreen()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var screens = MacScreens.Detect(overrideMm: "500x300");

        Assert.Contains(screens, s => s.MmW == 500 && s.MmH == 300);
    }

    [Fact]
    public void InputSourcesCanBeRead()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var current = InputSource.Current();
        var enabled = InputSource.Enabled();

        Assert.False(string.IsNullOrEmpty(current));
        Assert.Contains(current, enabled);
    }

    /// <summary>Builds each kind of event the injector posts, without posting
    /// it: a wrong native signature shows up here as a null or a crash.</summary>
    [Fact]
    public void InputEventsCanBeBuilt()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var source = CG.CGEventSourceCreate(CG.SourceStateHidSystem);
        var events = new[]
        {
            CG.CGEventCreateMouseEvent(source, CG.MouseMoved, new CGPoint(10, 20), 0),
            CG.CGEventCreateMouseEvent(source, CG.LeftMouseDown, new CGPoint(10, 20), 0),
            CG.CGEventCreateMouseEvent(source, CG.OtherMouseDragged, new CGPoint(10, 20), 2),
            CG.CGEventCreateKeyboardEvent(source, 0, true),
            CG.CGEventCreateKeyboardEvent(source, 123, false),
            CG.CGEventCreateScrollWheelEvent2(source, CG.ScrollUnitLine, 1, 3, 0, 0),
            CG.CGEventCreateScrollWheelEvent2(source, CG.ScrollUnitLine, 2, 0, -3, 0),
        };
        try
        {
            Assert.All(events, ev => Assert.NotEqual(IntPtr.Zero, ev));
            foreach (var ev in events)
            {
                var flags = CG.CGEventGetFlags(ev) & ~MacVkMap.AllModifierFlags | MacVkMap.FlagCommand | MacVkMap.FlagShift;
                CG.CGEventSetFlags(ev, flags);
                Assert.Equal(MacVkMap.FlagCommand | MacVkMap.FlagShift, CG.CGEventGetFlags(ev) & MacVkMap.AllModifierFlags);
            }
            CG.CGEventSetIntegerValueField(events[1], CG.MouseEventClickState, 2);
            CG.CGEventSetIntegerValueField(events[3], CG.KeyboardEventAutorepeat, 1);
        }
        finally
        {
            foreach (var ev in events) if (ev != IntPtr.Zero) CF.CFRelease(ev);
            if (source != IntPtr.Zero) CF.CFRelease(source);
        }
    }

    [Fact]
    public void ClipboardRoundTripsTextAndImages()
    {
        if (!OperatingSystem.IsMacOS()) return;

        using var probe = new MacClipboard();
        Assert.True(probe.Ready());
        var pool = ObjC.objc_autoreleasePoolPush();
        var pb = ObjC.Send(ObjC.Send(ObjC.Class("NSPasteboard"), ObjC.Sel("pasteboardWithUniqueName")), ObjC.Sel("retain"));
        ObjC.objc_autoreleasePoolPop(pool);
        try
        {
            using var clipboard = new MacClipboard(() => pb);
            var texts = new List<string>();
            var images = new List<byte[]>();
            clipboard.TextChanged += texts.Add;
            clipboard.ImageChanged += images.Add;
            clipboard.Poll(notify: false); // prime, as Start() does

            // What the PC sends lands on the pasteboard and is not sent back.
            clipboard.Apply("PC에서 온 글 ✓");
            Assert.Equal("PC에서 온 글 ✓", ReadText(pb));
            clipboard.Poll(notify: true);
            Assert.Empty(texts);

            // A local copy goes out once.
            WriteText(pb, "맥에서 복사한 글");
            clipboard.Poll(notify: true);
            clipboard.Poll(notify: true);
            Assert.Equal(new[] { "맥에서 복사한 글" }, texts);

            // A copy made while no controller is connected does not go out, and
            // copying the same thing again after the reconnect does.
            var connected = false;
            clipboard.CanSend = () => connected;
            WriteText(pb, "끊긴 동안 복사한 글");
            clipboard.Poll(notify: true);
            Assert.Single(texts);
            connected = true;
            WriteText(pb, "끊긴 동안 복사한 글");
            clipboard.Poll(notify: true);
            Assert.Equal("끊긴 동안 복사한 글", texts[^1]);
            Assert.Equal(2, texts.Count);

            // Images: the PC's PNG lands byte for byte and is not sent back.
            var png = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");
            clipboard.ApplyPng(png);
            Assert.Equal(png, ObjC.ToBytes(ObjC.Send(pb, ObjC.Sel("dataForType:"), ObjC.NSString("public.png"))));
            clipboard.Poll(notify: true);
            Assert.Empty(images);

            // A TIFF copied locally (what most apps put there) goes out as PNG.
            var rep = ObjC.Send(ObjC.Class("NSBitmapImageRep"), ObjC.Sel("imageRepWithData:"),
                ObjC.Send(pb, ObjC.Sel("dataForType:"), ObjC.NSString("public.png")));
            var tiff = ObjC.Send(rep, ObjC.Sel("TIFFRepresentation"));
            Assert.NotEqual(IntPtr.Zero, tiff);
            ObjC.SendNInt(pb, ObjC.Sel("clearContents"));
            ObjC.SendBool(pb, ObjC.Sel("setData:forType:"), tiff, ObjC.NSString("public.tiff"));
            clipboard.Poll(notify: true);
            var sent = Assert.Single(images);
            Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, sent[..4]);
        }
        finally
        {
            ObjC.Send(pb, ObjC.Sel("releaseGlobally"));
            ObjC.Send(pb, ObjC.Sel("release"));
        }
    }

    private static string? ReadText(IntPtr pb) =>
        ObjC.ToString(ObjC.Send(pb, ObjC.Sel("stringForType:"), ObjC.NSString("public.utf8-plain-text")));

    private static void WriteText(IntPtr pb, string text)
    {
        ObjC.SendNInt(pb, ObjC.Sel("clearContents"));
        ObjC.SendBool(pb, ObjC.Sel("setString:forType:"), ObjC.NSString(text), ObjC.NSString("public.utf8-plain-text"));
    }
}
