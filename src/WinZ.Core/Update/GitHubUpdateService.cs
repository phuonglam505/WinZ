using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using WinZ.Core.Engine;

namespace WinZ.Core.Update;

public sealed record ReleaseUpdateInfo(
    Version LatestVersion,
    string TagName,
    string ReleaseNotes,
    string? DownloadUrl,
    string ReleasePageUrl,
    bool IsUpdateAvailable);

public static class GitHubUpdateService
{
    private const string LatestReleaseApi = "https://api.github.com/repos/phuonglam505/WinZ/releases/latest";

    public static Version GetCurrentVersion()
    {
        var v = Assembly.GetEntryAssembly()?.GetName().Version;
        return v != null ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : new Version(2, 1, 0);
    }

    public static async Task<ReleaseUpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WinZ-Updater", GetCurrentVersion().ToString()));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        using var resp = await http.GetAsync(LatestReleaseApi, ct);
        if (!resp.IsSuccessStatusCode) return null;

        string json = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
        string notes = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() ?? "" : "";
        string htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() ?? "https://github.com/phuonglam505/WinZ/releases/latest" : "https://github.com/phuonglam505/WinZ/releases/latest";

        string? downloadUrl = null;
        if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assetsEl.EnumerateArray())
            {
                string name = asset.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "" : "";
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    downloadUrl = asset.TryGetProperty("browser_download_url", out var dEl) ? dEl.GetString() : null;
                    break;
                }
            }
        }

        string cleanVer = tag.TrimStart('v', 'V');
        if (!Version.TryParse(cleanVer, out var latestVer))
            return null;

        var current = GetCurrentVersion();
        bool available = latestVer > current;
        return new ReleaseUpdateInfo(latestVer, tag, notes, downloadUrl, htmlUrl, available);
    }

    public static async Task<OperationResult> DownloadAndLaunchInstallerAsync(
        string downloadUrl,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        string tempSetup = Path.Combine(Path.GetTempPath(), $"WinZ-Setup-Update-{Guid.NewGuid():N}.exe");
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WinZ-Updater", GetCurrentVersion().ToString()));

        using var resp = await http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        long totalBytes = resp.Content.Headers.ContentLength ?? 0;
        await using var netStream = await resp.Content.ReadAsStreamAsync(ct);
        await using (var fs = new FileStream(tempSetup, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
        {
            var buffer = new byte[81920];
            long downloaded = 0;
            var sw = Stopwatch.StartNew();
            int read;
            while ((read = await netStream.ReadAsync(buffer, ct)) > 0)
            {
                await fs.WriteAsync(buffer.AsMemory(0, read), ct);
                downloaded += read;

                int pct = totalBytes > 0 ? (int)Math.Clamp(downloaded * 100 / totalBytes, 0, 100) : 0;
                double mbps = sw.Elapsed.TotalSeconds > 0.2 ? (downloaded / 1_048_576.0) / sw.Elapsed.TotalSeconds : 0;
                TimeSpan? eta = (totalBytes > 0 && mbps > 0.01 && downloaded < totalBytes)
                    ? TimeSpan.FromSeconds(((totalBytes - downloaded) / 1_048_576.0) / mbps)
                    : null;

                progress?.Report(new TransferProgress(
                    pct,
                    $"Đang tải bản cập nhật ({SevenZipService.FormatSize(downloaded)} / {SevenZipService.FormatSize(totalBytes)})...",
                    mbps,
                    eta));
            }
        }

        progress?.Report(new TransferProgress(100, "Đang khởi chạy trình cài đặt cập nhật...", 0, TimeSpan.Zero));
        Process.Start(new ProcessStartInfo(tempSetup) { UseShellExecute = true });
        return new OperationResult(true, 0, tempSetup, "");
    }
}
