using System.Text.Json;

namespace Eindproject.Services;

/// <summary>
/// Thread-safe file-backed store for auction countdown deadlines and user proxy max-bid ceilings.
/// Keeps external SQL Server schema unchanged while surviving server restarts cleanly.
/// </summary>
public class AuctionStore : IAuctionStore
{
    private sealed class PersistedAuctionState
    {
        public Dictionary<int, DateTime> AuctionEndTimes { get; set; } = new();
        public Dictionary<int, List<ProxyBidEntry>> ProxyBids { get; set; } = new();
    }

    private readonly string _filePath;
    private readonly object _lock = new();
    private readonly PersistedAuctionState _state;

    public AuctionStore(IHostEnvironment environment, IConfiguration configuration)
        : this(ResolveFilePath(environment.ContentRootPath, configuration["Media:AuctionStorePath"]))
    {
    }

    public AuctionStore(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        _state = LoadInitialState();
    }

    private static string ResolveFilePath(string contentRootPath, string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(contentRootPath, configuredPath);
        }

        return Path.Combine(contentRootPath, "App_Data", "auction-state.json");
    }

    private PersistedAuctionState LoadInitialState()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var parsed = JsonSerializer.Deserialize<PersistedAuctionState>(json);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
        }
        catch
        {
            // Fall back to empty state if file is unreadable or malformed
        }

        return new PersistedAuctionState();
    }

    private void PersistLocked()
    {
        try
        {
            var json = JsonSerializer.Serialize(_state);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Ignore write errors in read-only environments
        }
    }

    public DateTime? GetAuctionEndAt(int listingId)
    {
        lock (_lock)
        {
            return _state.AuctionEndTimes.TryGetValue(listingId, out var dt)
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : null;
        }
    }

    public void SetAuctionEndAt(int listingId, DateTime? endAtUtc)
    {
        lock (_lock)
        {
            if (endAtUtc.HasValue)
            {
                _state.AuctionEndTimes[listingId] = endAtUtc.Value.ToUniversalTime();
            }
            else
            {
                _state.AuctionEndTimes.Remove(listingId);
            }

            PersistLocked();
        }
    }

    public bool IsExpired(int listingId, DateTime? utcNow = null)
    {
        var endAt = GetAuctionEndAt(listingId);
        return endAt.HasValue && endAt.Value <= (utcNow ?? DateTime.UtcNow);
    }

    public IReadOnlyList<int> GetExpiredListingIds(DateTime utcNow)
    {
        lock (_lock)
        {
            return _state.AuctionEndTimes
                .Where(kv => DateTime.SpecifyKind(kv.Value, DateTimeKind.Utc) <= utcNow)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    public void RemoveAuction(int listingId)
    {
        lock (_lock)
        {
            var changed = _state.AuctionEndTimes.Remove(listingId) | _state.ProxyBids.Remove(listingId);
            if (changed)
            {
                PersistLocked();
            }
        }
    }

    public ProxyBidEntry? GetTopProxyExcept(int listingId, int excludedBidderId)
    {
        lock (_lock)
        {
            if (!_state.ProxyBids.TryGetValue(listingId, out var entries) || entries.Count == 0)
            {
                return null;
            }

            return entries
                .Where(e => e.BidderId != excludedBidderId && e.MaxAmount > 0)
                .OrderByDescending(e => e.MaxAmount)
                .ThenBy(e => e.CreatedAtUtc)
                .FirstOrDefault();
        }
    }

    public void SetProxyMaxBid(int listingId, int bidderId, decimal maxAmount, DateTime createdAtUtc)
    {
        if (maxAmount <= 0)
        {
            return;
        }

        lock (_lock)
        {
            if (!_state.ProxyBids.TryGetValue(listingId, out var entries))
            {
                entries = new List<ProxyBidEntry>();
                _state.ProxyBids[listingId] = entries;
            }

            entries.RemoveAll(e => e.BidderId == bidderId);
            entries.Add(new ProxyBidEntry(bidderId, maxAmount, createdAtUtc));
            PersistLocked();
        }
    }
}
