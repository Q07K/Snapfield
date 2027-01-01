using Snapfield.Core.Geometry;
using Snapfield.Core.Model;
using Snapfield.Core.Transforms;

namespace Snapfield.Core.Input;

/// <summary>
/// The machine-independent brain of the input engine. It tracks a single "virtual
/// cursor" on the global physical plane and decides, on every movement, which
/// monitor now owns it and whether control just crossed the local/remote seam.
///
/// Two kinds of input drive it:
///   * <see cref="OnLocalAbsolute"/> — while the cursor is on THIS machine, the OS
///     reports absolute pixel positions. The router watches for the cursor pressing
///     against an edge whose physical neighbour is a remote monitor, and hands off.
///   * <see cref="OnDelta"/> — once control is remote, the local cursor is pinned and
///     we feed it raw movement deltas (in mm). When the virtual cursor re-enters a
///     local monitor, the router asks the engine to warp the real cursor back.
///
/// Pure and deterministic: no Win32, fully unit-testable.
/// </summary>
public sealed class CursorRouter
{
    private readonly string _localMachineId;
    private CoordinateMapper _mapper;
    private DesktopLayout _layout;

    /// <summary>How far (mm) to probe across an edge when testing for a remote neighbour.</summary>
    public double ProbeMm { get; set; } = 1.0;

    /// <summary>
    /// How many pixels inside the local monitor a returning cursor lands, away
    /// from every edge. Landing ON the edge row put the very next hook event
    /// back on the handoff trigger (sensor jitter was enough), which re-captured
    /// instantly — the cursor ping-ponged between the seam and the parked centre.
    /// Worst on a top seam: entry from a machine above always rounded to row 0.
    /// </summary>
    public double ReentryInsetPx { get; set; } = 3.0;

    /// <summary>Margin (mm) kept from the exclusive right/bottom rect edges when
    /// clamping, so a clamped point still hit-tests to the monitor it was clamped
    /// into (Clamp lands ON the edge, Contains excludes it).</summary>
    private const double EdgeEpsMm = 0.05;

    /// <summary>
    /// How far beyond an edge (mm) a remote monitor may sit and still be reachable
    /// by hitting that edge. Absorbs calibration gaps and lets a fast, slightly
    /// off-band flick still cross to the remote on that side.
    /// </summary>
    public double SeamGapMm { get; set; } = 80.0;

    public CursorRouter(string localMachineId, DesktopLayout layout)
    {
        _localMachineId = localMachineId;
        _layout = layout;
        _mapper = new CoordinateMapper(layout);
    }

    public PhysicalPoint Virtual { get; private set; }
    public MonitorInfo? Active { get; private set; }
    public bool IsLocalActive => Active is not null && Active.MachineId == _localMachineId;

    public void UpdateLayout(DesktopLayout layout)
    {
        _layout = layout;
        _mapper = new CoordinateMapper(layout);

        // The screen under a remote cursor may have moved or turned (a phone on
        // its side): keep the cursor on it. Left where it was, the point can fall
        // outside the new rect, and the next move would hop to whichever monitor
        // is nearest — usually home.
        if (Active is null || IsLocalActive || layout.Find(Active.Key) is not { } now) return;
        Active = now;
        Virtual = now.PhysicalBounds.ClampInside(Virtual, EdgeEpsMm);
    }

    /// <summary>Initialise the virtual cursor from a real local pixel position.</summary>
    public void SeatLocal(double pixelX, double pixelY)
    {
        var p = _mapper.PixelToPhysical(_localMachineId, pixelX, pixelY);
        if (p is null)
        {
            Active = _mapper.NearestMonitor(default);
            Virtual = Active?.PhysicalBounds.Center ?? default;
            return;
        }
        Virtual = p.Value;
        Active = _mapper.HitTest(p.Value) ?? _mapper.NearestMonitor(p.Value);
    }

    /// <summary>
    /// Feed an absolute local cursor position (pixels in this machine's virtual
    /// desktop). Returns a handoff decision when the cursor presses against an edge
    /// backed by a remote monitor.
    /// </summary>
    public RouteResult OnLocalAbsolute(double pixelX, double pixelY)
    {
        // The low-level hook reports the PROPOSED position, which lands past the
        // desktop edge on a fast move (Windows clamps the real cursor only after
        // the hook). Such an event is the strongest "pressing this edge" signal
        // there is — clamp it back onto the nearest local monitor and keep the
        // clipped-off distance as momentum for the remote entry point. Discarding
        // it made fast crossings stall at the seam until a slow wiggle produced
        // an event exactly on the edge row.
        double overshootX = 0, overshootY = 0; // mm
        var phys = _mapper.PixelToPhysical(_localMachineId, pixelX, pixelY);
        if (phys is null)
        {
            var host = NearestLocalByPixel(pixelX, pixelY);
            if (host is null) return new RouteResult(RouteTransition.None, Active, 0, 0);
            var pb = host.PixelBounds;
            var cx = Math.Clamp(pixelX, pb.Left, pb.Right - 1);
            var cy = Math.Clamp(pixelY, pb.Top, pb.Bottom - 1);
            if (host.PixelsPerMmX > 0) overshootX = (pixelX - cx) / host.PixelsPerMmX;
            if (host.PixelsPerMmY > 0) overshootY = (pixelY - cy) / host.PixelsPerMmY;
            (pixelX, pixelY) = (cx, cy);
            phys = _mapper.PixelToPhysical(host, cx, cy);
        }

        var p = phys.Value;
        Virtual = p;
        var owner = _mapper.HitTest(p);
        if (owner is not null) Active = owner;

        // Only a LOCAL monitor can be under an absolute local position. Look for a
        // remote monitor just across whichever edge(s) the cursor is pinned against.
        var handoff = ProbeRemoteAcrossEdges(owner ?? Active, pixelX, pixelY, p);
        if (handoff is not null)
        {
            var target = handoff.Value.Monitor;
            // Enter the remote as deep as the flick overshot, like a native seam.
            var seed = target.PhysicalBounds.ClampInside(new PhysicalPoint(
                handoff.Value.Seed.XMm + overshootX,
                handoff.Value.Seed.YMm + overshootY), EdgeEpsMm);
            Virtual = seed;
            Active = target;
            var (rx, ry) = PixelWithin(target, seed, 0);
            return new RouteResult(RouteTransition.ToRemote, target, rx, ry);
        }
        return new RouteResult(RouteTransition.None, Active, pixelX, pixelY);
    }

    /// <summary>The local monitor nearest to a pixel position (squared distance
    /// in this machine's virtual-desktop pixel space).</summary>
    private MonitorInfo? NearestLocalByPixel(double x, double y)
    {
        MonitorInfo? best = null;
        var bestD = double.MaxValue;
        foreach (var m in _layout.MonitorsOf(_localMachineId))
        {
            var pb = m.PixelBounds;
            var dx = Math.Max(Math.Max(pb.Left - x, x - (pb.Right - 1)), 0);
            var dy = Math.Max(Math.Max(pb.Top - y, y - (pb.Bottom - 1)), 0);
            var d = dx * dx + dy * dy;
            if (d < bestD) { bestD = d; best = m; }
        }
        return best;
    }

    /// <summary>
    /// Warps the virtual cursor to the centre of a machine's largest monitor
    /// (the machine-switch hotkey). Returns the landing monitor and pixel, with
    /// a ToRemote/ToLocal transition when the local/remote side changed.
    /// </summary>
    public RouteResult JumpToMachine(string machineId)
    {
        MonitorInfo? target = null;
        double best = -1;
        foreach (var m in _layout.MonitorsOf(machineId))
        {
            var area = m.PhysicalBounds.WidthMm * m.PhysicalBounds.HeightMm;
            if (area > best) { best = area; target = m; }
        }
        if (target is null) return new RouteResult(RouteTransition.None, Active, 0, 0);

        var wasLocal = IsLocalActive;
        Virtual = target.PhysicalBounds.Center;
        Active = target;
        var (px, py) = PixelWithin(target, Virtual, 0);
        var transition = (wasLocal, IsLocalActive) switch
        {
            (true, false) => RouteTransition.ToRemote,
            (false, true) => RouteTransition.ToLocal,
            _ => RouteTransition.None,
        };
        return new RouteResult(transition, target, px, py);
    }

    /// <summary>
    /// Feed a movement delta (mm) while control is remote/captured. Moves the virtual
    /// cursor and reports whether it has returned to a local monitor.
    /// </summary>
    public RouteResult OnDelta(double dxMm, double dyMm)
    {
        var p = new PhysicalPoint(Virtual.XMm + dxMm, Virtual.YMm + dyMm);
        var owner = _mapper.HitTest(p);
        if (owner is null && Active is not null)
        {
            // Pushing off the active monitor into a calibration gap: bridge to
            // the neighbour beyond that edge, exactly like the local-edge
            // handoff does. Without this, remote→remote seams with any daylight
            // stuck the cursor — while the canvas arrows promised they cross.
            owner = BridgeAcrossGap(Active, p, dxMm, dyMm);
            if (owner is not null) p = owner.PhysicalBounds.ClampInside(p, EdgeEpsMm);
        }
        if (owner is null)
        {
            // In a gap or off-plane: keep the cursor pinned to the nearest monitor.
            owner = _mapper.NearestMonitor(p);
            if (owner is not null) p = owner.PhysicalBounds.ClampInside(p, EdgeEpsMm);
        }

        var wasLocal = IsLocalActive;
        Virtual = p;
        Active = owner;
        var nowLocal = IsLocalActive;

        var transition = (wasLocal, nowLocal) switch
        {
            (false, true) => RouteTransition.ToLocal,
            (true, false) => RouteTransition.ToRemote,
            _ => RouteTransition.None,
        };

        // A returning cursor lands inset from every edge so the next hook event
        // cannot sit on a handoff trigger row (see ReentryInsetPx).
        var (px, py) = owner is null
            ? (0.0, 0.0)
            : PixelWithin(owner, p, transition == RouteTransition.ToLocal ? ReentryInsetPx : 0);
        return new RouteResult(transition, owner, px, py);
    }

    // ── Edge probing ─────────────────────────────────────────────────────────

    private enum Edge { Right, Left, Down, Up }
    private readonly record struct Handoff(MonitorInfo Monitor, PhysicalPoint Seed);

    /// <summary>
    /// When the cursor is pinned against a local monitor edge, decide whether it
    /// crosses to a remote monitor. First a point-probe just across the seam at the
    /// cursor's position handles the aligned case and lets a LOCAL neighbour block
    /// the seam; if that misses, an edge scan finds the nearest remote monitor
    /// beyond that edge and hands off to it — so a fast flick that lands slightly
    /// off the remote's band still crosses (entry is clamped into the remote).
    /// </summary>
    private Handoff? ProbeRemoteAcrossEdges(MonitorInfo? local, double pixelX, double pixelY, PhysicalPoint p)
    {
        if (local is null) return null;
        var pb = local.PixelBounds;
        if (pixelX >= pb.Right - 1) { var h = Cross(local, Edge.Right, p.YMm); if (h is not null) return h; }
        if (pixelX <= pb.Left)      { var h = Cross(local, Edge.Left,  p.YMm); if (h is not null) return h; }
        if (pixelY >= pb.Bottom - 1){ var h = Cross(local, Edge.Down,  p.XMm); if (h is not null) return h; }
        if (pixelY <= pb.Top)       { var h = Cross(local, Edge.Up,    p.XMm); if (h is not null) return h; }
        return null;
    }

    private Handoff? Cross(MonitorInfo local, Edge edge, double along)
    {
        var lb = local.PhysicalBounds;
        var near = edge switch
        {
            Edge.Right => new PhysicalPoint(lb.Right + ProbeMm, along),
            Edge.Left  => new PhysicalPoint(lb.XMm - ProbeMm, along),
            Edge.Down  => new PhysicalPoint(along, lb.Bottom + ProbeMm),
            _          => new PhysicalPoint(along, lb.YMm - ProbeMm),
        };

        // Aligned case: whatever sits right at the seam. A local monitor there owns
        // the transition (Windows moves the cursor onto it) — don't hijack it.
        var hit = _mapper.HitTest(near);
        if (hit is not null)
            return hit.MachineId == _localMachineId ? null : new Handoff(hit, hit.PhysicalBounds.ClampInside(near, EdgeEpsMm));

        // Off-band / fast flick: hand off to the nearest monitor beyond this edge.
        // Local monitors compete too — a local neighbour across a calibration gap
        // must block the seam the same way an aligned one does. Scanning remotes
        // only let a remote up to SeamGapMm off to the side steal a crossing whose
        // true neighbour was the user's own next monitor ("the cursor won't come
        // down — it teleports away instead").
        var best = NearestBeyond(local, edge, along);
        if (best is null || best.MachineId == _localMachineId) return null;

        var rb = best.PhysicalBounds;
        var seed = edge switch
        {
            Edge.Right => new PhysicalPoint(rb.XMm + ProbeMm, along),
            Edge.Left  => new PhysicalPoint(rb.Right - ProbeMm, along),
            Edge.Down  => new PhysicalPoint(along, rb.YMm + ProbeMm),
            _          => new PhysicalPoint(along, rb.Bottom - ProbeMm),
        };
        return new Handoff(best, rb.ClampInside(seed, EdgeEpsMm));
    }

    /// <summary>
    /// Captured-traversal gap bridge: when the virtual cursor leaves the active
    /// monitor into empty plane, find the monitor (ANY machine — the way home is
    /// across gaps too) just beyond the exit edge, within the seam gap.
    /// </summary>
    private MonitorInfo? BridgeAcrossGap(MonitorInfo from, PhysicalPoint p, double dxMm, double dyMm)
    {
        var fb = from.PhysicalBounds;
        // Which edge did the movement push through? Pick by exit direction.
        Edge? edge =
            p.XMm >= fb.Right && dxMm > 0 ? Edge.Right :
            p.XMm <= fb.XMm && dxMm < 0 ? Edge.Left :
            p.YMm >= fb.Bottom && dyMm > 0 ? Edge.Down :
            p.YMm <= fb.YMm && dyMm < 0 ? Edge.Up :
            null;
        if (edge is null) return null;

        var along = edge is Edge.Right or Edge.Left ? p.YMm : p.XMm;
        return NearestBeyond(from, edge.Value, along);
    }

    /// <summary>
    /// The monitor lying just beyond the given edge (within <see cref="SeamGapMm"/>),
    /// closest to the cursor's position along the edge. Lets the cursor cross by
    /// hitting the edge anywhere near the neighbour, not only where it's perfectly aligned.
    /// </summary>
    private MonitorInfo? NearestBeyond(MonitorInfo local, Edge edge, double along)
    {
        var lb = local.PhysicalBounds;
        MonitorInfo? best = null;
        var bestPerp = double.MaxValue;

        foreach (var m in _layout.Monitors)
        {
            if (ReferenceEquals(m, local)) continue;
            var rb = m.PhysicalBounds;

            bool beyond = edge switch
            {
                Edge.Right => rb.XMm >= lb.Right - 1 && rb.XMm <= lb.Right + SeamGapMm,
                Edge.Left  => rb.Right <= lb.XMm + 1 && rb.Right >= lb.XMm - SeamGapMm,
                Edge.Down  => rb.YMm >= lb.Bottom - 1 && rb.YMm <= lb.Bottom + SeamGapMm,
                _          => rb.Bottom <= lb.YMm + 1 && rb.Bottom >= lb.YMm - SeamGapMm,
            };
            if (!beyond) continue;

            // Distance from the cursor's along-edge position to the monitor's span.
            var perp = edge is Edge.Right or Edge.Left
                ? PerpDistance(along, rb.YMm, rb.Bottom)
                : PerpDistance(along, rb.XMm, rb.Right);
            // Off-band tolerance is bounded BOTH ways: a monitor sitting past the
            // edge but far off to the side is not this edge's neighbour. Without
            // this cap, any monitor within the seam gap beyond the edge captured
            // the whole edge — pushing "down" jumped to a machine that sat
            // entirely diagonally (no span overlap at all).
            if (perp > SeamGapMm) continue;
            if (perp < bestPerp) { bestPerp = perp; best = m; }
        }
        return best;
    }

    private static double PerpDistance(double v, double lo, double hi) =>
        v < lo ? lo - v : v > hi ? v - hi : 0;

    /// <summary>
    /// Physical→pixel, clamped into the monitor's addressable rows
    /// ([Left..Right-1] × [Top..Bottom-1]) plus an optional inset. The plain
    /// mapping yields Right/Bottom (one past the last row) for a point on the
    /// rect's inclusive far edge — warping there lands outside the monitor,
    /// which on a multi-monitor receiver put the pointer on the wrong screen.
    /// </summary>
    private (double X, double Y) PixelWithin(MonitorInfo m, PhysicalPoint p, double insetPx)
    {
        var (x, y) = _mapper.PhysicalToPixel(m, p);
        var pb = m.PixelBounds;
        var ix = Math.Min(insetPx, (pb.Width - 1) / 2.0);
        var iy = Math.Min(insetPx, (pb.Height - 1) / 2.0);
        return (
            Math.Clamp(x, pb.Left + ix, pb.Right - 1 - ix),
            Math.Clamp(y, pb.Top + iy, pb.Bottom - 1 - iy));
    }
}
