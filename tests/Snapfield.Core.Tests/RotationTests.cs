using Snapfield.Core.Geometry;
using Snapfield.Core.Input;
using Snapfield.Core.Model;
using Xunit;

namespace Snapfield.Core.Tests;

/// <summary>
/// A phone turned on its side re-announces itself with swapped pixels. The saved
/// placement was made the other way up, so its mm rect has to turn with it —
/// without covering the monitor it sits against.
/// </summary>
public class RotationTests
{
    private static MonitorInfo Pc() => new()
    {
        MachineId = "PC",
        DeviceId = "27",
        PixelBounds = new PixelRect(0, 0, 3840, 2160),
        PhysicalBounds = new PhysicalRect(0, 0, 600, 340),
    };

    /// <summary>A 70×150 mm phone; pixels and mm can disagree on purpose.</summary>
    private static MonitorInfo Phone(bool landscape, PhysicalRect at) => new()
    {
        MachineId = "phone",
        DeviceId = "android-display0",
        PixelBounds = landscape ? new PixelRect(0, 0, 2340, 1080) : new PixelRect(0, 0, 1080, 2340),
        PhysicalBounds = at,
    };

    private static MonitorInfo Detected(bool landscape) =>
        Phone(landscape, landscape ? new PhysicalRect(0, 0, 150, 70) : new PhysicalRect(0, 0, 70, 150));

    private static PhysicalRect Turn(PhysicalRect saved, bool toLandscape) =>
        PhysicalLayoutBuilder.Calibrated(
                new[] { Pc() },
                new[] { Detected(toLandscape) },
                new DesktopLayout(new[] { Pc(), Phone(!toLandscape, saved) }))
            .Single(m => m.MachineId == "phone").PhysicalBounds;

    [Theory]
    // The edge that touches the PC stays put; the phone turns about the middle of it.
    [InlineData(600, 100, 600, 140)]   // right of the PC
    [InlineData(-70, 100, -150, 140)]  // left
    [InlineData(200, 340, 160, 340)]   // below
    [InlineData(200, -150, 160, -70)]  // above
    [InlineData(620, 100, 620, 140)]   // right, with a 20 mm gap: the gap is kept
    public void TurningThePhone_TurnsItsPlacement_AgainstTheSameEdge(double x, double y, double wantX, double wantY)
    {
        var start = new PhysicalRect(x, y, 70, 150);

        var landscape = Turn(start, toLandscape: true);
        Assert.Equal(new PhysicalRect(wantX, wantY, 150, 70), landscape);

        // Turning back lands exactly where the user had put it: no drift.
        Assert.Equal(start, Turn(landscape, toLandscape: false));
    }

    [Fact]
    public void SameOrientation_KeepsTheSavedPlacement()
    {
        // A hand-corrected size (72×155, not the reported 70×150) survives a reconnect.
        var saved = new PhysicalRect(600, 100, 72, 155);
        var got = PhysicalLayoutBuilder.Calibrated(
            new[] { Pc() }, new[] { Detected(landscape: false) },
            new DesktopLayout(new[] { Pc(), Phone(false, saved) }));
        Assert.Equal(saved, got.Single(m => m.MachineId == "phone").PhysicalBounds);
    }

    [Fact]
    public void CorrectedSize_IsTurned_NotReplaced()
    {
        var got = Turn(new PhysicalRect(600, 100, 72, 155), toLandscape: true);
        Assert.Equal((155d, 72d), (got.WidthMm, got.HeightMm));
    }

    [Fact]
    public void LayoutSavedByAnOlderBuild_LandscapePixelsOnAPortraitRect_IsRepaired()
    {
        // v0.17.7 and older wrote exactly this after connecting to a turned phone.
        var mixed = Phone(landscape: true, new PhysicalRect(600, 100, 70, 150));
        var got = PhysicalLayoutBuilder.Calibrated(
            new[] { Pc() }, new[] { Detected(landscape: true) }, new DesktopLayout(new[] { Pc(), mixed }));
        Assert.Equal(new PhysicalRect(600, 140, 150, 70), got.Single(m => m.MachineId == "phone").PhysicalBounds);
    }

    [Fact]
    public void TurnedPhone_IsReachableEdgeToEdge()
    {
        var phone = Phone(true, Turn(new PhysicalRect(600, 100, 70, 150), toLandscape: true));
        var r = new CursorRouter("PC", new DesktopLayout(new[] { Pc(), phone }));
        r.SeatLocal(1920, 1080);
        Assert.Equal(RouteTransition.ToRemote, r.OnLocalAbsolute(3839, 1100).Transition);

        var far = r.OnDelta(1000, 0);
        Assert.Equal("phone", far.Owner!.MachineId);
        Assert.InRange(far.PixelX, 2330, 2339); // the old portrait bound was 1079
    }

    // ── turning the phone while the PC cursor is on it ───────────────────────

    [Theory]
    [InlineData(-64)] // near the top of the upright phone: outside the turned one
    [InlineData(0)]
    [InlineData(64)]
    public void TurningUnderTheCursor_KeepsTheCursorOnThePhone(double dyMm)
    {
        var start = new PhysicalRect(600, 100, 70, 150);
        var r = new CursorRouter("PC", new DesktopLayout(new[] { Pc(), Phone(false, start) }));
        r.SeatLocal(1920, 1080);
        r.OnLocalAbsolute(3839, 1111); // y ≈ 175 mm, the phone's middle
        Assert.Equal("phone", r.Active!.MachineId);
        r.OnDelta(2, dyMm);

        r.UpdateLayout(new DesktopLayout(new[] { Pc(), Phone(true, Turn(start, toLandscape: true)) }));
        var res = r.OnDelta(0.1, 0);

        Assert.Equal(RouteTransition.None, res.Transition);
        Assert.Equal("phone", res.Owner!.MachineId);
        Assert.InRange(res.PixelX, 0, 2339);
        Assert.InRange(res.PixelY, 0, 1079);

        // …and the way home still works.
        Assert.Equal(RouteTransition.ToLocal, r.OnDelta(-30, 0).Transition);
    }
}
