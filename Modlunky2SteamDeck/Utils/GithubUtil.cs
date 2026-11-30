using System.Diagnostics;
using System.Text.Json;
using Modlunky2SteamDeck.Models;

namespace Modlunky2SteamDeck.Utils;

public static class GithubUtil
{
    private static readonly HttpClient SharedClient = new()
    {
        BaseAddress = new Uri("https://api.github.com"),
        Timeout = Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders =
        {
            { "User-Agent", "csharp" }
        }
    };

    // The asset is picked by name, because the order of a release's assets is not stable
    public static async Task DownloadLatestRelease(string owner, string repo, string assetName, string savePath)
    {
        var json = await SharedClient.GetStringAsync($"/repos/{owner}/{repo}/releases/latest");
        var release = JsonSerializer.Deserialize(json, ReleaseResponseContext.Default.ReleaseResponse)!;
        var asset = release.assets.FirstOrDefault(a => a.name == assetName)
                    ?? throw new Exception($"The latest {repo} release has no {assetName}.");

        // Download next to the target, so an interrupted download never looks like a finished install
        var partPath = $"{savePath}.part";
        using (var response = await SharedClient.GetAsync(asset.browser_download_url,
                   HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync();
            await using var target = new FileStream(partPath, FileMode.Create);
            await CopyWithProgress(source, target, asset.size);
        }

        var length = new FileInfo(partPath).Length;
        if (length != asset.size)
            throw new Exception($"Download incomplete: got {length} of {asset.size} bytes.");

        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(partPath, (UnixFileMode)Convert.ToInt32("755", 8));
        File.Move(partPath, savePath);
    }

    private static async Task CopyWithProgress(Stream source, Stream target, long total)
    {
        var buffer = new byte[1 << 17];
        var elapsed = Stopwatch.StartNew();
        var nextReport = TimeSpan.FromSeconds(2);
        long done = 0;
        int read;

        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read));
            done += read;
            if (elapsed.Elapsed < nextReport)
                continue;

            nextReport = elapsed.Elapsed + TimeSpan.FromSeconds(2);
            Console.WriteLine($"  {done >> 20}/{total >> 20} MB ({elapsed.Elapsed.TotalSeconds:0}s)");
        }

        Console.WriteLine($"  {done >> 20}/{total >> 20} MB ({elapsed.Elapsed.TotalSeconds:0}s)");
    }
}
