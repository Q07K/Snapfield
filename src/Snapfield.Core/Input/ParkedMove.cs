namespace Snapfield.Core.Input;

/// <summary>
/// One mouse move while control is on a remote machine, as seen by the local
/// low-level hook.
///
/// The hook swallows every captured move, so the real cursor never leaves the
/// parking point and the hook's proposed position is simply park + this move.
/// The cursor only ends up elsewhere when Windows let a move through anyway
/// (a hook timeout) — then the move is measured from where the cursor really
/// is, because the remote already received the step that pushed it there.
/// </summary>
/// <param name="DxPx">Horizontal movement, local pixels.</param>
/// <param name="DyPx">Vertical movement, local pixels.</param>
/// <param name="Repark">The cursor left the parking point and must be warped
/// back. Only then should the engine inject: a warp while already parked moves
/// nothing, and SendInput from inside the hook can stall it past the system's
/// hook timeout, which is exactly what lets input leak to this machine.</param>
public readonly record struct ParkedMove(int DxPx, int DyPx, bool Repark)
{
    public static ParkedMove Measure(int hookX, int hookY, int cursorX, int cursorY, int parkX, int parkY) =>
        new(hookX - cursorX, hookY - cursorY, cursorX != parkX || cursorY != parkY);
}
