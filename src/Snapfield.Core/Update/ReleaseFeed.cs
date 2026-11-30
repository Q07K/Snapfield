using System.Text.Json;

namespace Snapfield.Core.Update;

/// <summary>The Windows exe of one GitHub release, as the updater needs it.</summary>
public sealed record ReleaseInfo(
    Version Version,
    string Tag,
    string ExeName,
    string ExeUrl,
    long ExeSize,
    string Sha256, // lowercase hex
    string PageUrl,
    string Notes = ""); // what changed, as plain lines ("" when the release carries none)

/// <summary>
/// Reads GitHub's "latest release" answer. A release counts only when it is a
/// published, non-prerelease <c>vX.Y.Z</c> tag that carries the exe CI names
/// <c>Snapfield-vX.Y.Z.exe</c>, served from this repo's release downloads, with
/// the SHA-256 digest GitHub records for the upload. Anything else is treated
/// as "no update" — the app runs elevated, so it never installs a file it
/// cannot check against that digest.
/// </summary>
public static class ReleaseFeed
{
    public const string LatestUrl = "https://api.github.com/repos/Q07K/Snapfield/releases/latest";
    public const string ReleasesPage = "https://github.com/Q07K/Snapfield/releases";
    private const string DownloadPrefix = "https://github.com/Q07K/Snapfield/releases/download/";
    private const string DigestPrefix = "sha256:";

    public static ReleaseInfo? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (Flag(root, "draft") || Flag(root, "prerelease")) return null;
            if (Text(root, "tag_name") is not string tag || !TryParseTag(tag, out var version)) return null;
            if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;

            var exeName = $"Snapfield-{tag}.exe";
            foreach (var asset in assets.EnumerateArray())
            {
                if (!string.Equals(Text(asset, "name"), exeName, StringComparison.OrdinalIgnoreCase)) continue;

                var url = Text(asset, "browser_download_url");
                var digest = Text(asset, "digest");
                if (url is null || !url.StartsWith(DownloadPrefix, StringComparison.Ordinal)) return null;
                if (digest is null || !digest.StartsWith(DigestPrefix, StringComparison.OrdinalIgnoreCase)) return null;
                var hash = digest[DigestPrefix.Length..].ToLowerInvariant();
                if (hash.Length != 64 || !hash.All(Uri.IsHexDigit)) return null;
                if (!asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out var bytes) || bytes <= 0) return null;

                var page = Text(root, "html_url");
                if (page is null || !page.StartsWith(ReleasesPage, StringComparison.Ordinal)) page = ReleasesPage;
                return new ReleaseInfo(version, tag, exeName, url, bytes, hash, page, ExtractNotes(Text(root, "body")));
            }
            return null;
        }
        catch (JsonException) { return null; }
    }

    public const string NotesStart = "<!-- notes:start -->";
    public const string NotesEnd = "<!-- notes:end -->";
    private const int MaxNoteLines = 10;
    private const int MaxNoteLineLength = 160;

    /// <summary>
    /// The "what changed" lines CI puts into the release body between the two
    /// markers (from docs/release-notes/vX.Y.Z.md), as plain text for the
    /// update card: list dashes become bullets, Markdown emphasis, code ticks
    /// and link targets go, and the size is capped — the card is small and the
    /// text comes from the network. "" when the body has no such block.
    /// </summary>
    public static string ExtractNotes(string? body)
    {
        if (body is null) return "";
        var start = body.IndexOf(NotesStart, StringComparison.Ordinal);
        if (start < 0) return "";
        start += NotesStart.Length;
        var end = body.IndexOf(NotesEnd, start, StringComparison.Ordinal);
        if (end < 0) return "";

        var lines = new List<string>();
        var more = false;
        foreach (var raw in body[start..end].Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (lines.Count == MaxNoteLines) { more = true; break; }

            var bullet = line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal);
            line = bullet ? line[2..] : line.TrimStart('#');
            line = LinkTarget.Replace(line, "$1").Replace("**", "").Replace("`", "").Trim();
            if (line.Length == 0) continue;
            if (line.Length > MaxNoteLineLength) line = line[..MaxNoteLineLength].TrimEnd() + "…";
            lines.Add(bullet ? "• " + line : line);
        }
        if (more) lines.Add("…");
        return string.Join("\n", lines);
    }

    private static readonly System.Text.RegularExpressions.Regex LinkTarget = new(@"\[([^\]]*)\]\([^)]*\)");

    /// <summary>Exactly <c>vX.Y.Z</c> — the form CI builds release assets from.</summary>
    public static bool TryParseTag(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (tag.Length < 2 || tag[0] != 'v') return false;
        var parts = tag[1..].Split('.');
        if (parts.Length != 3) return false;
        var n = new int[3];
        for (var i = 0; i < 3; i++)
            if (parts[i].Length is 0 or > 6 || !parts[i].All(char.IsAsciiDigit) || !int.TryParse(parts[i], out n[i])) return false;
        version = new Version(n[0], n[1], n[2]);
        return true;
    }

    /// <summary>Compares major.minor.patch only (an assembly version carries a fourth part).</summary>
    public static bool IsNewer(Version candidate, Version current) =>
        Normalize(candidate) > Normalize(current);

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static bool Flag(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.True;
}
