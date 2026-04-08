using AetherExplorer.Core.Interfaces;
using System.Net.Http;
using System.Text.Json;

namespace AetherExplorer.Infrastructure;

public sealed class UpdateService : IUpdateService
{
    private readonly HttpClient _http = new();
    private const string DefaultReleasesApi = "https://api.github.com/repos/yourname/AetherExplorer/releases/latest";

    public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, DefaultReleasesApi);
            req.Headers.UserAgent.ParseAdd("AetherExplorer-Updater");
            using var res = await _http.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
                return null;

            var json = await res.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var version = root.TryGetProperty("tag_name", out var tag) ? tag.GetString() : null;
            var notes = root.TryGetProperty("body", out var body) ? body.GetString() : "Release update";
            if (string.IsNullOrWhiteSpace(version))
                return null;

            string? assetUrl = null;
            long size = 0;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString() ?? string.Empty;
                    if (name.Contains("linux", StringComparison.OrdinalIgnoreCase) ||
                        name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase))
                    {
                        assetUrl = asset.GetProperty("browser_download_url").GetString();
                        size = asset.GetProperty("size").GetInt64();
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(assetUrl))
                return null;

            return new UpdateInfo(version, notes ?? string.Empty, size, assetUrl);
        }
        catch
        {
            return null;
        }
    }

    public async Task DownloadAndApplyAsync(UpdateInfo info, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"AetherExplorer-{info.Version}.bin");
        using var res = await _http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        res.EnsureSuccessStatusCode();
        await using var src = await res.Content.ReadAsStreamAsync(ct);
        await using var dst = File.Create(tempPath);

        var total = res.Content.Headers.ContentLength ?? info.SizeBytes;
        var buffer = new byte[81_920];
        long written = 0;
        int read;
        while ((read = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
        {
            await dst.WriteAsync(buffer.AsMemory(0, read), ct);
            written += read;
            if (total > 0)
                progress?.Report((double)written / total * 100d);
        }
        progress?.Report(100d);
    }
}