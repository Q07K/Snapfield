using System.Net;
using System.Security.Cryptography;
using Snapfield.Core.Persistence;
using Snapfield.Core.Update;

namespace Snapfield.Core.Tests;

public class UpdateTests
{
    // GET /repos/Q07K/Snapfield/releases/latest on 2026-11-30, cut down to the
    // fields the updater reads (uploader blocks and the other URLs removed).
    private const string LatestJson = """
        {
          "html_url": "https://github.com/Q07K/Snapfield/releases/tag/v0.17.0",
          "tag_name": "v0.17.0",
          "name": "v0.17.0",
          "draft": false,
          "prerelease": false,
          "assets": [
            {
              "name": "Snapfield-Receiver-v0.17.0-linux-x64",
              "size": 66945762,
              "digest": "sha256:59150c5915c3544d039e4cc6a1c81fb8eeccbceac75c64f0c15ae8ccb08ea6dc",
              "browser_download_url": "https://github.com/Q07K/Snapfield/releases/download/v0.17.0/Snapfield-Receiver-v0.17.0-linux-x64"
            },
            {
              "name": "Snapfield-v0.17.0.apk",
              "size": 659861,
              "digest": "sha256:0878e74110d4b30a1261f7d519704966308b7d02504e4f8eb124ce00630c0f3c",
              "browser_download_url": "https://github.com/Q07K/Snapfield/releases/download/v0.17.0/Snapfield-v0.17.0.apk"
            },
            {
              "name": "Snapfield-v0.17.0.exe",
              "size": 162385658,
              "digest": "sha256:5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0",
              "browser_download_url": "https://github.com/Q07K/Snapfield/releases/download/v0.17.0/Snapfield-v0.17.0.exe"
            }
          ],
          "body": "## Snapfield v0.17.0"
        }
        """;

    [Fact]
    public void Parse_reads_the_exe_of_a_real_release()
    {
        var r = ReleaseFeed.Parse(LatestJson);

        Assert.NotNull(r);
        Assert.Equal(new Version(0, 17, 0), r!.Version);
        Assert.Equal("v0.17.0", r.Tag);
        Assert.Equal("Snapfield-v0.17.0.exe", r.ExeName);
        Assert.Equal("https://github.com/Q07K/Snapfield/releases/download/v0.17.0/Snapfield-v0.17.0.exe", r.ExeUrl);
        Assert.Equal(162385658, r.ExeSize);
        Assert.Equal("5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0", r.Sha256);
        Assert.Equal("https://github.com/Q07K/Snapfield/releases/tag/v0.17.0", r.PageUrl);
    }

    [Fact]
    public void The_exe_name_parse_expects_is_one_autostart_follows()
    {
        // The update lands as Snapfield-vX.Y.Z.exe so the logon task moves to it.
        Assert.True(LogonTask.IsReleaseName(ReleaseFeed.Parse(LatestJson)!.ExeName));
    }

    [Theory]
    [InlineData("\"draft\": false", "\"draft\": true")]
    [InlineData("\"prerelease\": false", "\"prerelease\": true")]
    [InlineData("\"tag_name\": \"v0.17.0\"", "\"tag_name\": \"v0.17.0-diag\"")]
    [InlineData("\"tag_name\": \"v0.17.0\"", "\"tag_name\": \"nightly\"")]
    // no exe for the tag (a release whose exe is still uploading, or named otherwise)
    [InlineData("\"name\": \"Snapfield-v0.17.0.exe\"", "\"name\": \"Snapfield-v0.17.0-diag.exe\"")]
    // never install what can't be checked
    [InlineData("\"digest\": \"sha256:5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0\"", "\"digest\": null")]
    [InlineData("sha256:5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0", "sha256:5151")]
    [InlineData("sha256:5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0", "md5:5151d3b11db605579a3a46e5031e92b3d897d7512e9f458e2bbc766906cdeae0")]
    // only this repo's release downloads
    [InlineData("https://github.com/Q07K/Snapfield/releases/download/v0.17.0/Snapfield-v0.17.0.exe", "https://example.com/Snapfield-v0.17.0.exe")]
    [InlineData("\"size\": 162385658", "\"size\": 0")]
    public void Parse_rejects_a_release_it_cannot_trust(string find, string replace)
    {
        Assert.Contains(find, LatestJson);
        Assert.Null(ReleaseFeed.Parse(LatestJson.Replace(find, replace)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"message":"API rate limit exceeded"}""")]
    public void Parse_returns_null_for_anything_else(string json) => Assert.Null(ReleaseFeed.Parse(json));

    // ── release notes ─────────────────────────────────────────────────────────

    [Fact]
    public void Parse_has_no_notes_for_a_release_without_the_block() =>
        Assert.Equal("", ReleaseFeed.Parse(LatestJson)!.Notes);

    [Fact]
    public void Parse_reads_the_notes_block_from_the_body()
    {
        var body = "## Snapfield v0.17.0\\n\\n### 바뀐 내용\\n<!-- notes:start -->\\n- 첫째\\r\\n- 둘째\\n<!-- notes:end -->\\n\\n**다운로드**: 아래";
        var r = ReleaseFeed.Parse(LatestJson.Replace("## Snapfield v0.17.0", body));

        Assert.Equal("• 첫째\n• 둘째", r!.Notes);
    }

    [Fact]
    public void ExtractNotes_turns_markdown_into_plain_lines()
    {
        var body = """
            intro that is not part of the notes
            <!-- notes:start -->
            ### 업데이트 카드

            - **바뀐 내용**을 카드에 표시
            * `Ctrl` 키와 [문서](https://example.com/a)는 그대로 읽힘
            그냥 문장
            <!-- notes:end -->
            **다운로드**: 이건 아님
            """;

        Assert.Equal("업데이트 카드\n• 바뀐 내용을 카드에 표시\n• Ctrl 키와 문서는 그대로 읽힘\n그냥 문장", ReleaseFeed.ExtractNotes(body));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no markers at all")]
    [InlineData("<!-- notes:start -->\n- never closed")]
    [InlineData("<!-- notes:end -->\n- wrong order\n<!-- notes:start -->")]
    [InlineData("<!-- notes:start -->\n\n   \n<!-- notes:end -->")]
    public void ExtractNotes_is_empty_without_a_complete_block(string? body) =>
        Assert.Equal("", ReleaseFeed.ExtractNotes(body));

    [Fact]
    public void ExtractNotes_caps_what_the_card_has_to_show()
    {
        var many = string.Join("\n", Enumerable.Range(1, 40).Select(i => $"- line {i}"));
        var lines = ReleaseFeed.ExtractNotes($"<!-- notes:start -->\n{many}\n<!-- notes:end -->").Split('\n');
        Assert.Equal(11, lines.Length); // ten lines and the "more" mark
        Assert.Equal("• line 10", lines[9]);
        Assert.Equal("…", lines[10]);

        var longLine = ReleaseFeed.ExtractNotes($"<!-- notes:start -->\n- {new string('가', 500)}\n<!-- notes:end -->");
        Assert.Equal(2 + 160 + 1, longLine.Length); // bullet, the cap, the ellipsis
        Assert.EndsWith("…", longLine);
    }

    [Theory]
    [InlineData("v0.18.0", "0.17.0", true)]
    [InlineData("v0.17.1", "0.17.0", true)]
    [InlineData("v1.0.0", "0.17.9", true)]
    [InlineData("v0.17.10", "0.17.9", true)]   // numeric, not text, order
    [InlineData("v0.17.0", "0.17.0", false)]
    [InlineData("v0.17.0", "0.17.0.0", false)] // the assembly version has four parts
    [InlineData("v0.16.11", "0.17.0", false)]  // never offers a downgrade
    public void IsNewer_compares_three_parts(string tag, string current, bool expected)
    {
        Assert.True(ReleaseFeed.TryParseTag(tag, out var v));
        Assert.Equal(expected, ReleaseFeed.IsNewer(v, Version.Parse(current)));
    }

    [Theory]
    [InlineData("0.17.0")]
    [InlineData("v0.17")]
    [InlineData("v0.17.0.1")]
    [InlineData("v0.17.x")]
    [InlineData("v-1.0.0")]
    [InlineData("v")]
    public void TryParseTag_accepts_only_vX_Y_Z(string tag) => Assert.False(ReleaseFeed.TryParseTag(tag, out _));

    // ── download ──────────────────────────────────────────────────────────────

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    private static readonly byte[] Payload = Enumerable.Range(0, 200_000).Select(i => (byte)(i * 31)).ToArray();

    private static ReleaseInfo ReleaseFor(byte[] content) => new(
        new Version(0, 18, 0), "v0.18.0", "Snapfield-v0.18.0.exe",
        "https://github.com/Q07K/Snapfield/releases/download/v0.18.0/Snapfield-v0.18.0.exe",
        content.Length, Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant(),
        "https://github.com/Q07K/Snapfield/releases/tag/v0.18.0");

    private static HttpClient Serving(byte[] body, out StubHandler handler)
    {
        handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
        return UpdateClient.CreateHttp(new Version(0, 17, 0), handler);
    }

    private static string TempTarget() =>
        Path.Combine(Directory.CreateTempSubdirectory("snapfield-update-test-").FullName, "Snapfield-v0.18.0.exe");

    [Fact]
    public async Task Download_writes_the_file_and_reports_progress()
    {
        var target = TempTarget();
        var steps = new List<double>();
        using var http = Serving(Payload, out var handler);

        await UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target, new Collect(steps));

        Assert.Equal(Payload, await File.ReadAllBytesAsync(target));
        Assert.False(File.Exists(target + ".download"));
        Assert.Equal(1.0, steps[^1]);
        Assert.Equal("https://github.com/Q07K/Snapfield/releases/download/v0.18.0/Snapfield-v0.18.0.exe",
            handler.Requests.Single().RequestUri!.ToString());
        Assert.True(await UpdateClient.MatchesAsync(target, ReleaseFor(Payload)));
    }

    private sealed class Collect(List<double> into) : IProgress<double>
    {
        public void Report(double value) => into.Add(value); // synchronous, unlike Progress<T>
    }

    [Fact]
    public async Task Download_rejects_altered_bytes_and_leaves_nothing_behind()
    {
        var target = TempTarget();
        var altered = (byte[])Payload.Clone();
        altered[1234] ^= 0xFF;
        using var http = Serving(altered, out _);

        await Assert.ThrowsAsync<UpdateVerificationException>(() => UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target));

        Assert.False(File.Exists(target));
        Assert.False(File.Exists(target + ".download"));
    }

    [Theory]
    [InlineData(-1)] // cut short
    [InlineData(+1)] // more than the release says
    public async Task Download_rejects_a_wrong_length(int delta)
    {
        var target = TempTarget();
        var body = delta < 0 ? Payload[..^1] : Payload.Append((byte)0).ToArray();
        using var http = Serving(body, out _);

        await Assert.ThrowsAsync<UpdateVerificationException>(() => UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target));

        Assert.False(File.Exists(target));
        Assert.False(File.Exists(target + ".download"));
    }

    // Delivers some bytes, then fails or goes silent — a dropped or stalled connection.
    private sealed class BrokenStream(byte[] head, bool hang) : Stream
    {
        private int _pos;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (_pos < head.Length)
            {
                var n = Math.Min(buffer.Length, head.Length - _pos);
                head.AsMemory(_pos, n).CopyTo(buffer);
                _pos += n;
                return n;
            }
            if (hang) await Task.Delay(Timeout.Infinite, ct);
            throw new IOException("connection reset");
        }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData(false)] // the connection drops mid-body
    [InlineData(true)]  // the connection goes silent
    public async Task Download_reports_a_lost_connection_as_a_network_failure(bool hang)
    {
        var target = TempTarget();
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StreamContent(new BrokenStream(Payload[..50_000], hang)) });
        using var http = UpdateClient.CreateHttp(new Version(0, 17, 0), handler);
        var before = UpdateClient.StallTimeout;
        UpdateClient.StallTimeout = TimeSpan.FromMilliseconds(300);
        try
        {
            // not IOException (that reads as "can't write here"), and not a hang
            await Assert.ThrowsAsync<HttpRequestException>(() => UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target));
        }
        finally { UpdateClient.StallTimeout = before; }

        Assert.False(File.Exists(target));
        Assert.False(File.Exists(target + ".download"));
    }

    [Fact]
    public async Task Download_passes_on_the_callers_cancellation()
    {
        var target = TempTarget();
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StreamContent(new BrokenStream(Payload[..50_000], hang: true)) });
        using var http = UpdateClient.CreateHttp(new Version(0, 17, 0), handler);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target, ct: cts.Token));

        Assert.False(File.Exists(target + ".download"));
    }

    [Fact]
    public async Task Download_keeps_an_existing_file_when_the_new_one_fails()
    {
        var target = TempTarget();
        await File.WriteAllTextAsync(target, "previous");
        using var http = Serving(Payload[..100], out _);

        await Assert.ThrowsAsync<UpdateVerificationException>(() => UpdateClient.DownloadAsync(http, ReleaseFor(Payload), target));

        Assert.Equal("previous", await File.ReadAllTextAsync(target));
    }

    [Fact]
    public async Task Fetch_sends_a_user_agent_and_parses_the_answer()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(LatestJson) });
        using var http = UpdateClient.CreateHttp(new Version(0, 16, 11, 0), handler);

        var r = await UpdateClient.FetchLatestAsync(http);

        Assert.Equal("v0.17.0", r!.Tag);
        var request = handler.Requests.Single();
        Assert.Equal(ReleaseFeed.LatestUrl, request.RequestUri!.ToString());
        Assert.Equal("Snapfield/0.16.11", request.Headers.UserAgent.ToString()); // GitHub answers 403 without one
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]       // rate limited
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.NotFound)]        // no release yet
    public async Task Fetch_throws_when_github_refuses(HttpStatusCode status)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(status) { Content = new StringContent("{}") });
        using var http = UpdateClient.CreateHttp(new Version(0, 17, 0), handler);

        await Assert.ThrowsAsync<HttpRequestException>(() => UpdateClient.FetchLatestAsync(http));
    }

    [Fact]
    public async Task Matches_is_false_for_a_missing_or_different_file()
    {
        var target = TempTarget();
        Assert.False(await UpdateClient.MatchesAsync(target, ReleaseFor(Payload)));

        var other = (byte[])Payload.Clone();
        other[0] ^= 1;
        await File.WriteAllBytesAsync(target, other);
        Assert.False(await UpdateClient.MatchesAsync(target, ReleaseFor(Payload)));
    }
}
