using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Snapfield.Core.Update;

/// <summary>The downloaded file is not the release's exe (wrong size or hash).</summary>
public sealed class UpdateVerificationException(string message) : Exception(message);

/// <summary>Asks GitHub for the latest release and downloads its exe, verified.</summary>
public static class UpdateClient
{
    /// <summary>How long a download may receive nothing before it is given up.</summary>
    public static TimeSpan StallTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>A client GitHub's API accepts (it answers 403 without a User-Agent).</summary>
    public static HttpClient CreateHttp(Version appVersion, HttpMessageHandler? handler = null)
    {
        var http = handler is null ? new HttpClient() : new HttpClient(handler);
        http.Timeout = Timeout.InfiniteTimeSpan; // the exe is ~160 MB; callers cancel instead
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Snapfield", appVersion.ToString(3)));
        return http;
    }

    /// <summary>
    /// The latest release, or null when it has no usable exe. Throws
    /// <see cref="HttpRequestException"/> when GitHub can't be reached or
    /// refuses (offline, rate limit) — the caller decides how loud that is.
    /// </summary>
    public static async Task<ReleaseInfo?> FetchLatestAsync(HttpClient http, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleaseFeed.LatestUrl);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return ReleaseFeed.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
    }

    /// <summary>
    /// Downloads the release exe to <paramref name="targetPath"/>. Bytes go to
    /// a ".download" file beside it and are hashed as they arrive; the file
    /// takes its real name only once size and SHA-256 match the release, so a
    /// half-written or altered download never sits under a runnable name.
    /// <paramref name="progress"/> gets 0..1.
    /// </summary>
    public static async Task DownloadAsync(HttpClient http, ReleaseInfo release, string targetPath,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var temp = targetPath + ".download";
        // The client has no overall timeout (the file is large), so a connection
        // that goes silent is cut here: the timer restarts with every chunk.
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long total = 0;
            stall.CancelAfter(StallTimeout);
            using (var response = await http.GetAsync(release.ExeUrl, HttpCompletionOption.ResponseHeadersRead, stall.Token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                await using var source = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
                await using var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);
                var buffer = new byte[1 << 16];
                while (true)
                {
                    int read;
                    stall.CancelAfter(StallTimeout);
                    // A connection lost mid-body surfaces as IOException from the
                    // stream — report it as the network failure it is, not as a
                    // problem writing the file.
                    try { read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false); }
                    catch (IOException e) { throw new HttpRequestException("The connection was lost during the download.", e); }
                    if (read == 0) break;

                    total += read;
                    if (total > release.ExeSize)
                        throw new UpdateVerificationException("The download is larger than the release file.");
                    hash.AppendData(buffer, 0, read);
                    await file.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    progress?.Report((double)total / release.ExeSize);
                }
            }

            if (total != release.ExeSize)
                throw new UpdateVerificationException("The download is incomplete.");
            if (!string.Equals(Convert.ToHexString(hash.GetHashAndReset()), release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new UpdateVerificationException("The download does not match the release's SHA-256.");

            File.Move(temp, targetPath, overwrite: true);
        }
        catch (OperationCanceledException e) when (!ct.IsCancellationRequested)
        {
            try { File.Delete(temp); } catch { /* best-effort */ }
            throw new HttpRequestException("The download stalled.", e);
        }
        catch
        {
            try { File.Delete(temp); } catch { /* best-effort */ }
            throw;
        }
    }

    /// <summary>Whether the file at <paramref name="path"/> already is the release's exe.</summary>
    public static async Task<bool> MatchesAsync(string path, ReleaseInfo release, CancellationToken ct = default)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != release.ExeSize) return false;
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, useAsync: true);
            var digest = await SHA256.HashDataAsync(file, ct).ConfigureAwait(false);
            return string.Equals(Convert.ToHexString(digest), release.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}
