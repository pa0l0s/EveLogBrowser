// src/EveLogBrowser/Services/DroneDatabase.cs
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace EveLogBrowser.Services;

public sealed class DroneDatabase
{
    private static readonly string CachePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "EveLogBrowser", "drone_names.json");

    private volatile HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

    public bool IsDrone(string attackerName)
    {
        if (_names.Contains(attackerName)) return true;
        return attackerName.Contains("drone", StringComparison.OrdinalIgnoreCase);
    }

    public void LoadInBackground() =>
        Task.Run(LoadAsync).ContinueWith(_ => { });

    private async Task LoadAsync()
    {
        try
        {
            if (File.Exists(CachePath) &&
                File.GetLastWriteTimeUtc(CachePath) > DateTime.UtcNow.AddDays(-7))
            {
                var cached = JsonSerializer.Deserialize<string[]>(
                    await File.ReadAllTextAsync(CachePath));
                if (cached?.Length > 0)
                {
                    _names = new HashSet<string>(cached, StringComparer.OrdinalIgnoreCase);
                    return;
                }
            }
            await FetchFromEsiAsync();
        }
        catch { /* fall back to keyword detection */ }
    }

    private async Task FetchFromEsiAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.Add("User-Agent", "EveLogBrowser/1.0");

        // Category 18 = Drone
        var catJson = await http.GetStringAsync(
            "https://esi.evetech.net/latest/universe/categories/18/?datasource=tranquility");
        using var catDoc = JsonDocument.Parse(catJson);
        var groupIds = catDoc.RootElement.GetProperty("groups")
            .EnumerateArray().Select(e => e.GetInt32()).ToArray();

        // Fetch type IDs from every group in parallel
        var typeIds = new ConcurrentBag<int>();
        await Parallel.ForEachAsync(groupIds, async (gid, ct) =>
        {
            var gJson = await http.GetStringAsync(
                $"https://esi.evetech.net/latest/universe/groups/{gid}/?datasource=tranquility", ct);
            using var gDoc = JsonDocument.Parse(gJson);
            if (gDoc.RootElement.TryGetProperty("types", out var typesEl))
                foreach (var t in typesEl.EnumerateArray())
                    typeIds.Add(t.GetInt32());
        });

        // Fetch type names — up to 20 concurrent requests
        var names = new ConcurrentBag<string>();
        await Parallel.ForEachAsync(
            typeIds.Distinct(),
            new ParallelOptions { MaxDegreeOfParallelism = 20 },
            async (tid, ct) =>
            {
                var tJson = await http.GetStringAsync(
                    $"https://esi.evetech.net/latest/universe/types/{tid}/?datasource=tranquility", ct);
                using var tDoc = JsonDocument.Parse(tJson);
                if (tDoc.RootElement.TryGetProperty("name", out var nameEl) &&
                    nameEl.GetString() is string name)
                    names.Add(name);
            });

        _names = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(Path.GetDirectoryName(CachePath)!);
        await File.WriteAllTextAsync(CachePath, JsonSerializer.Serialize(names.ToArray()));
    }
}
