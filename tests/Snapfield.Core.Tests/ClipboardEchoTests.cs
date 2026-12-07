using Snapfield.Core.Net;

namespace Snapfield.Core.Tests;

/// <summary>
/// GitHub #6: with Windows Phone Link's clipboard sync also on, a PC copy went
/// PC → phone (Snapfield) → PC (Phone Link) → phone (Snapfield) … forever.
/// </summary>
public class ClipboardEchoTests
{
    private long _now;
    private ClipboardEcho NewEcho() => new(TimeSpan.FromSeconds(15), () => _now);

    [Fact]
    public void SameContentInsideTheWindowIsAnEcho()
    {
        var echo = NewEcho();
        var x = ClipboardEcho.TextKey("x");

        Assert.True(echo.ShouldSend(x));
        _now += 3_000;
        Assert.False(echo.ShouldSend(x));   // came back: drop
        Assert.False(echo.ShouldApply(x));  // arrived again: the clipboard has it
    }

    [Fact]
    public void AppliedContentIsNotSentBack()
    {
        var echo = NewEcho();
        var x = ClipboardEcho.TextKey("from the phone");

        Assert.True(echo.ShouldApply(x));
        _now += 1_000;
        Assert.False(echo.ShouldSend(x));
    }

    [Fact]
    public void CopyingTheSameThingAgainLaterStillGoesOut()
    {
        // PC copies X, the phone copies Y (unreadable, never synced), the PC
        // copies X again a while later: X must reach the phone again.
        var echo = NewEcho();
        var x = ClipboardEcho.TextKey("x");

        Assert.True(echo.ShouldSend(x));
        _now += 16_000;
        Assert.True(echo.ShouldSend(x));
    }

    [Fact]
    public void ARecentListNotOneSlot()
    {
        // X, then Y, then X's echo arriving late: a single "last" slot already
        // forgot X and let it loop.
        var echo = NewEcho();
        var x = ClipboardEcho.TextKey("x");
        var y = ClipboardEcho.TextKey("y");

        Assert.True(echo.ShouldSend(x));
        Assert.True(echo.ShouldApply(y));
        Assert.False(echo.ShouldSend(x));
    }

    [Fact]
    public void TheTradeOff_CopyingBackAndForthWithinTheWindowIsDropped()
    {
        // The guard can't tell an echo from a real re-copy: X, Y, X again
        // within the window leaves the peer on Y. Copying X once more after
        // the window sends it. Pinned so a window change is a deliberate one.
        var echo = NewEcho();
        var x = ClipboardEcho.TextKey("x");
        var y = ClipboardEcho.TextKey("y");

        Assert.True(echo.ShouldSend(x));
        _now += 2_000;
        Assert.True(echo.ShouldSend(y));
        _now += 2_000;
        Assert.False(echo.ShouldSend(x));
        _now += 15_000;
        Assert.True(echo.ShouldSend(x));
    }

    [Fact]
    public void KeysTellTextAndImagesApart()
    {
        Assert.NotEqual(ClipboardEcho.TextKey("a"), ClipboardEcho.TextKey("b"));
        Assert.Equal(ClipboardEcho.TextKey("한글"), ClipboardEcho.TextKey("한글"));
        Assert.NotEqual(ClipboardEcho.TextKey("a"), ClipboardEcho.BytesKey("a"u8.ToArray()));
    }

    [Fact]
    public void LoopWithANaiveSecondSyncEnds()
    {
        var sim = new TwoSyncs(New(), New());
        sim.PcUserCopies("hello");

        Assert.True(sim.Run(), "the clipboard kept bouncing");
        Assert.Equal("hello", sim.PcClip);
        Assert.Equal("hello", sim.PhoneClip);
        Assert.True(sim.SnapfieldSends <= 2, $"{sim.SnapfieldSends} sends");
    }

    [Fact]
    public void LoopEndsWhenThePhoneCopies()
    {
        var sim = new TwoSyncs(New(), New());
        sim.PhoneUserCopies("from phone");

        Assert.True(sim.Run(), "the clipboard kept bouncing");
        Assert.Equal("from phone", sim.PcClip);
        Assert.True(sim.SnapfieldSends <= 2, $"{sim.SnapfieldSends} sends");
    }

    [Fact]
    public void LoopEndsWhenOnlyOneEndHasTheGuard()
    {
        // Mixed versions: v0.17.6 on the other end.
        Assert.True(new TwoSyncs(New(), new OldPhone()).PcCopyThenRun("x"), "new PC, old phone");
        Assert.True(new TwoSyncs(new OldPc(), New()).PcCopyThenRun("x"), "old PC, new phone");
    }

    [Fact]
    public void WithoutTheGuardTheModelDoesLoop()
    {
        // The model reproduces the report with the v0.17.6 rules on both ends.
        var sim = new TwoSyncs(new OldPc(), new OldPhone());
        Assert.False(sim.PcCopyThenRun("hello"));
    }

    /// <summary>
    /// Snapfield and a second sync (Phone Link) on the same PC and phone. Each
    /// sync ignores its own writes but takes every other change for a fresh
    /// copy, so each one keeps re-delivering what the other just delivered.
    /// All in one instant, well inside the window.
    /// </summary>
    private IEnd New() => new Guarded(NewEcho());

    private interface IEnd { bool ShouldSend(string key); bool ShouldApply(string key); }

    private sealed class Guarded(ClipboardEcho echo) : IEnd
    {
        public bool ShouldSend(string key) => echo.ShouldSend(key);
        public bool ShouldApply(string key) => echo.ShouldApply(key);
    }

    /// <summary>v0.17.6 desktop: drop only the last text received; always write.</summary>
    private sealed class OldPc : IEnd
    {
        private string _lastApplied = "";
        public bool ShouldSend(string key) => key != _lastApplied;
        public bool ShouldApply(string key) { _lastApplied = key; return true; }
    }

    /// <summary>v0.17.6 Android: one slot each for received and sent; always write.</summary>
    private sealed class OldPhone : IEnd
    {
        private string _lastApplied = "", _lastSent = "";
        public bool ShouldSend(string key)
        {
            if (key == _lastApplied || key == _lastSent) return false;
            _lastSent = key; return true;
        }
        public bool ShouldApply(string key) { _lastApplied = key; return true; }
    }

    private sealed class TwoSyncs(IEnd pc, IEnd phone)
    {
        private enum By { User, Snapfield, PhoneLink }

        private readonly Queue<Action> _events = new();
        public string PcClip = "", PhoneClip = "";
        public int SnapfieldSends;

        public void PcUserCopies(string text) => SetPc(text, By.User);
        public void PhoneUserCopies(string text) => SetPhone(text, By.User);

        public bool PcCopyThenRun(string text) { PcUserCopies(text); return Run(); }

        /// <summary>True when everything settles; false if it is still going after many steps.</summary>
        public bool Run()
        {
            for (var i = 0; i < 1_000; i++)
            {
                if (_events.Count == 0) return true;
                _events.Dequeue()();
            }
            return false;
        }

        private void SetPc(string text, By by)
        {
            PcClip = text;
            if (by != By.Snapfield) _events.Enqueue(() => PcSnapfieldSees(text));
            if (by != By.PhoneLink) _events.Enqueue(() => SetPhone(text, By.PhoneLink));
        }

        private void SetPhone(string text, By by)
        {
            PhoneClip = text;
            if (by != By.Snapfield) _events.Enqueue(() => PhoneSnapfieldSees(text));
            if (by != By.PhoneLink) _events.Enqueue(() => SetPc(text, By.PhoneLink));
        }

        private void PcSnapfieldSees(string text)
        {
            var k = ClipboardEcho.TextKey(text);
            if (!pc.ShouldSend(k)) return;
            SnapfieldSends++;
            _events.Enqueue(() => { if (phone.ShouldApply(k)) SetPhone(text, By.Snapfield); });
        }

        private void PhoneSnapfieldSees(string text)
        {
            var k = ClipboardEcho.TextKey(text);
            if (!phone.ShouldSend(k)) return;
            SnapfieldSends++;
            _events.Enqueue(() => { if (pc.ShouldApply(k)) SetPc(text, By.Snapfield); });
        }
    }
}
