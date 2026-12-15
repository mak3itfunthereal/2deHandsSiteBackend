using System.Text.Json;

namespace Eindproject.Services;

public class ListingBoostStore : IListingBoostStore
{
    private static readonly int[] DefaultBoostedIds = [1, 5];
    private readonly string _filePath;
    private readonly int[] _defaultIds;
    private readonly object _lock = new();
    private readonly HashSet<int> _boostedIds;

    public ListingBoostStore(IHostEnvironment environment, IConfiguration configuration)
        : this(ResolveFilePath(environment.ContentRootPath, configuration["Media:BoostStorePath"]), DefaultBoostedIds)
    {
    }

    public ListingBoostStore(string filePath, IEnumerable<int>? defaultBoostedIds = null)
    {
        _filePath = Path.GetFullPath(filePath);
        _defaultIds = (defaultBoostedIds ?? DefaultBoostedIds).ToArray();
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        _boostedIds = LoadInitialIds();
    }

    private static string ResolveFilePath(string contentRootPath, string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(contentRootPath, configuredPath);
        }

        return Path.Combine(contentRootPath, "App_Data", "boosted-listings.json");
    }

    private HashSet<int> LoadInitialIds()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var parsed = JsonSerializer.Deserialize<int[]>(json);
                if (parsed is not null)
                {
                    return new HashSet<int>(parsed);
                }
            }
        }
        catch
        {
            // Fall back to default boosted listings if file cannot be parsed
        }

        var defaults = new HashSet<int>(_defaultIds);
        Persist(defaults);
        return defaults;
    }

    private void Persist(HashSet<int> ids)
    {
        try
        {
            var json = JsonSerializer.Serialize(ids.OrderBy(id => id).ToArray());
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Ignore write errors in read-only environments
        }
    }

    public bool IsBoosted(int listingId)
    {
        lock (_lock)
        {
            return _boostedIds.Contains(listingId);
        }
    }

    public void SetBoosted(int listingId, bool boosted)
    {
        lock (_lock)
        {
            var changed = boosted
                ? _boostedIds.Add(listingId)
                : _boostedIds.Remove(listingId);

            if (changed)
            {
                Persist(_boostedIds);
            }
        }
    }

    public IReadOnlyCollection<int> GetBoostedIds()
    {
        lock (_lock)
        {
            return _boostedIds.ToArray();
        }
    }
}
