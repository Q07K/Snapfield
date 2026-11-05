using Snapfield.Core.Input;
using Xunit;

namespace Snapfield.Core.Tests;

public class ParkedMoveTests
{
    // Parking point and positions from a real capture trace (GYU, 2880x1800 panel).
    private const int ParkX = 1440, ParkY = 900;

    [Fact]
    public void CursorOnParkingPoint_IsMeasuredFromIt_WithoutReparking()
    {
        // Captured moves are swallowed, so the cursor is still parked: a warp
        // here moves nothing, and injecting it from inside the hook is what let
        // the free-spinning wheel through to the controller.
        var move = ParkedMove.Measure(hookX: 1405, hookY: 904, cursorX: 1440, cursorY: 900, ParkX, ParkY);

        Assert.Equal((-35, 4), (move.DxPx, move.DyPx));
        Assert.False(move.Repark);
    }

    [Theory]
    [InlineData(1405, 904)] // a timed-out move Windows let through
    [InlineData(1440, 907)] // drift on one axis only
    public void CursorOffParkingPoint_IsReparked(int cursorX, int cursorY)
    {
        var move = ParkedMove.Measure(1400, 910, cursorX, cursorY, ParkX, ParkY);

        Assert.True(move.Repark);
    }

    [Fact]
    public void CursorOffParkingPoint_MoveIsMeasuredFromWhereItReallyIs()
    {
        // A move let through left the cursor at (1405,904) — the remote already
        // got that step. The hook then proposes (1372,912): the remote must see
        // only this step (-33,+8), not it plus the drift from the park (-68,+12).
        var move = ParkedMove.Measure(1372, 912, 1405, 904, ParkX, ParkY);

        Assert.Equal((-33, 8), (move.DxPx, move.DyPx));
    }
}
