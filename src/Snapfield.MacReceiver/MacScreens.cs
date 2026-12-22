using Snapfield.Core.Persistence;

namespace Snapfield.MacReceiver;

/// <summary>One display as the receiver advertises it to the controller.
/// Position and size are in points, in the global display space.</summary>
public sealed record MacScreen(string Id, string Name, int X, int Y, int W, int H, double MmW, double MmH, bool Builtin);

/// <summary>
/// Display detection through Quartz Display Services.
///
/// Sizes are points, not backing pixels. macOS lays every display out in one
/// continuous point space whatever its scale, and that is the space the mouse
/// lives in; pixels are per-display and do not line up across a Retina and a
/// non-Retina screen. The controller maps by physical millimetres, so a
/// 3024-pixel-wide panel reported as 1512 points still lands at its true size.
/// </summary>
public static class MacScreens
{
    private const int MaxDisplays = 16;
    private const double FallbackPointsPerInch = 110;

    public static List<MacScreen> Detect(string? overrideMm)
    {
        var ids = new uint[MaxDisplays];
        if (CG.CGGetActiveDisplayList(MaxDisplays, ids, out var count) != 0 || count == 0)
            throw new InvalidOperationException("화면을 찾지 못했습니다. 로그인한 데스크톱 세션의 터미널에서 실행하세요.");

        (double W, double H)? manualMm = overrideMm is null ? null : ParseMm(overrideMm);
        var main = CG.CGMainDisplayID();
        var screens = new List<MacScreen>();
        var external = 0;
        for (var i = 0; i < count; i++)
        {
            var id = ids[i];
            var bounds = CG.CGDisplayBounds(id);
            var w = (int)Math.Round(bounds.Size.Width);
            var h = (int)Math.Round(bounds.Size.Height);
            if (w <= 0 || h <= 0) continue;

            var builtin = CG.CGDisplayIsBuiltin(id) != 0;
            var size = CG.CGDisplayScreenSize(id);
            var (mmW, mmH) = (size.Width, size.Height);
            // Projectors, virtual displays and some adapters report no size.
            if (mmW < 10 || mmH < 10) (mmW, mmH) = EstimateMm(w, h);
            // --mm describes the one screen the user is looking at: the main one.
            if (manualMm is { } m && id == main) (mmW, mmH) = m;

            screens.Add(new MacScreen(
                StableId(id, builtin),
                builtin ? "내장 디스플레이" : $"디스플레이 {++external}",
                (int)Math.Round(bounds.Origin.X), (int)Math.Round(bounds.Origin.Y),
                w, h, mmW, mmH, builtin));
        }
        if (screens.Count == 0)
            throw new InvalidOperationException("쓸 수 있는 화면이 없습니다.");
        return Deduplicate(screens);
    }

    /// <summary>The controller remembers a screen's place on the plane by this
    /// ID. Display IDs change between reconnects, so name the panel instead.</summary>
    private static string StableId(uint id, bool builtin) => builtin
        ? "mac-builtin"
        : $"mac-{CG.CGDisplayVendorNumber(id):x}-{CG.CGDisplayModelNumber(id):x}-{CG.CGDisplaySerialNumber(id):x}";

    /// <summary>Two identical monitors can report the same vendor/model/serial.</summary>
    private static List<MacScreen> Deduplicate(List<MacScreen> screens)
    {
        var seen = new Dictionary<string, int>();
        return screens.Select(s =>
        {
            var n = seen[s.Id] = seen.GetValueOrDefault(s.Id) + 1;
            return n == 1 ? s : s with { Id = $"{s.Id}-{n}" };
        }).ToList();
    }

    /// <summary>The point bounding box all controller coordinates live in.</summary>
    public static (double X, double Y, double W, double H) Union(List<MacScreen> screens)
    {
        int l = screens.Min(s => s.X), t = screens.Min(s => s.Y);
        int r = screens.Max(s => s.X + s.W), b = screens.Max(s => s.Y + s.H);
        return (l, t, r - l, b - t);
    }

    public static MonitorState[] AsMonitors(List<MacScreen> screens, string machineId)
    {
        return screens.Select(s =>
        {
            // Physical placement mirrors the on-screen arrangement so a
            // multi-display Mac lands on the controller's plane in the right
            // shape; the user can refine it on the layout canvas afterwards.
            var mmPerPoint = s.MmW / s.W;
            return new MonitorState
            {
                MachineId = machineId,
                DeviceId = s.Id,
                DisplayName = s.Name,
                PixelLeft = s.X,
                PixelTop = s.Y,
                PixelWidth = s.W,
                PixelHeight = s.H,
                PhysicalXMm = s.X * mmPerPoint,
                PhysicalYMm = s.Y * mmPerPoint,
                PhysicalWidthMm = s.MmW,
                PhysicalHeightMm = s.MmH,
                DpiScale = 1.0,
                IsInternal = s.Builtin,
                Kind = s.Builtin ? 2 : 1, // laptop : monitor
            };
        }).ToArray();
    }

    public static (double W, double H) ParseMm(string text)
    {
        var parts = text.Split('x', 'X', ',');
        if (parts.Length != 2
            || !double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w)
            || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h)
            || w <= 0 || h <= 0)
            throw new ArgumentException($"크기 형식이 잘못됐습니다: '{text}' (예: 344x215)");
        return (w, h);
    }

    private static (double, double) EstimateMm(int w, int h) =>
        (w / FallbackPointsPerInch * 25.4, h / FallbackPointsPerInch * 25.4);
}
