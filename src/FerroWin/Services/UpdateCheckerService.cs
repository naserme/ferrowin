using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using FerroWin.Catalog;
using FerroWin.Models;

namespace FerroWin.Services;

public sealed record ToolUpdateInfo(
    string ToolId,
    string? CurrentVersion,
    string? LatestVersion,
    bool HasUpdate,
    string? Error);

public sealed class UpdateCheckerService
{
    private readonly HttpClient _httpClient;
    private readonly LogService _log;

    public UpdateCheckerService(LogService log, HttpClient? httpClient = null)
    {
        _log = log;
        _httpClient = httpClient ?? CreateDefaultHttpClient();
    }

    private static HttpClient CreateDefaultHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("FerroWin", "1.1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
        if (!string.IsNullOrWhiteSpace(token))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        }

        return client;
    }

    public async Task<ToolUpdateInfo> CheckSingleAsync(
        ToolDefinition tool,
        string? currentVersion,
        CancellationToken ct = default)
    {
        try
        {
            using var resp = await _httpClient.GetAsync(tool.ApiLatestReleaseUrl, ct);
            if (resp.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                return new ToolUpdateInfo(tool.Id, currentVersion, null, false, "GitHub API rate limit reached.");
            }

            if (!resp.IsSuccessStatusCode)
            {
                return new ToolUpdateInfo(tool.Id, currentVersion, null, false, $"HTTP {(int)resp.StatusCode}");
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var latestTag = doc.RootElement.TryGetProperty("tag_name", out var tagProp)
                ? tagProp.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(latestTag))
            {
                return new ToolUpdateInfo(tool.Id, currentVersion, null, false, "No tag_name found.");
            }

            var hasUpdate = VersionComparer.IsNewerVersion(currentVersion, latestTag);
            return new ToolUpdateInfo(tool.Id, currentVersion, latestTag, hasUpdate, null);
        }
        catch (Exception ex)
        {
            return new ToolUpdateInfo(tool.Id, currentVersion, null, false, ex.Message);
        }
    }

    public async Task<IReadOnlyList<ToolUpdateInfo>> CheckAllAsync(
        string installRoot,
        string? bundledToolsRoot = null,
        IProgress<(int Done, int Total)>? progress = null,
        CancellationToken ct = default)
    {
        var tools = ToolCatalog.All;
        var results = new ToolUpdateInfo[tools.Count];
        var done = 0;

        using var sem = new SemaphoreSlim(4, 4);
        var tasks = tools.Select(async (tool, index) =>
        {
            await sem.WaitAsync(ct);
            try
            {
                var currentVer = InstallerService.ReadInstalledVersion(tool, installRoot, bundledToolsRoot);
                var info = await CheckSingleAsync(tool, currentVer, ct);
                results[index] = info;

                if (info.HasUpdate)
                {
                    _log.Info(tool.Name, $"Update available: {currentVer ?? "none"} -> {info.LatestVersion}");
                }
            }
            finally
            {
                var currentDone = Interlocked.Increment(ref done);
                progress?.Report((currentDone, tools.Count));
                sem.Release();
            }
        });

        await Task.WhenAll(tasks);

        var updateCount = results.Count(r => r.HasUpdate);
        var errorCount = results.Count(r => !string.IsNullOrEmpty(r.Error));
        _log.Success("Updates", $"Checked {tools.Count} tools: {updateCount} update(s) available, {errorCount} error(s).");
        return results;
    }
}
