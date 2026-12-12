using System.Collections.Concurrent;
using HyRest.Utilities;
using Microsoft.Extensions.Logging;

namespace HyRest.Cache;

/// <summary>Settings for <see cref="OnBaseAppCache"/>.</summary>
public sealed class OnBaseAppCacheOptions
{
    /// <summary>How long an item stays cached after it was last stored or read. Defaults to 15 minutes.</summary>
    public TimeSpan EntryLifetime { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How often expired items are swept out. Defaults to 1 minute.</summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>
/// The in-memory cache for OnBase configuration items. Items expire a fixed time after they were last stored or read.
/// </summary>
/// <remarks>
/// Items are kept as JSON and deserialized on every read, so callers always get their own copy; the library's
/// wrapper objects change their models in place, and must not change a cached one.
/// </remarks>
public sealed class OnBaseAppCache : IOnBaseAppCache, IDisposable
{
    private sealed class Entry(string json, TimeSpan lifetime)
    {
        public string Json { get; } = json;
        private long _expiresAtTicks = DateTime.UtcNow.Add(lifetime).Ticks;
        public bool IsExpired(DateTime now) => now.Ticks >= Interlocked.Read(ref _expiresAtTicks);
        public void Touch(DateTime now, TimeSpan lifetime) => Interlocked.Exchange(ref _expiresAtTicks, now.Add(lifetime).Ticks);
    }

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly ILogger _logger;
    private readonly OnBaseAppCacheOptions _options;
    private readonly Timer _cleanup;

    /// <summary>Creates the cache and starts its cleanup timer.</summary>
    public OnBaseAppCache(ILogger<OnBaseAppCache> logger, OnBaseAppCacheOptions? options = null)
    {
        _logger = logger;
        _options = options ?? new OnBaseAppCacheOptions();
        // A weak reference, so the timer queue does not keep an abandoned cache alive.
        _cleanup = new Timer(static state =>
        {
            if (((WeakReference<OnBaseAppCache>)state!).TryGetTarget(out var cache))
                cache.RemoveExpired();
        }, new WeakReference<OnBaseAppCache>(this), _options.CleanupInterval, _options.CleanupInterval);
    }

    /// <summary>The number of entries, counting an item cached by id and by name twice.</summary>
    public int Count => _entries.Count;

    /// <summary>Removes every expired entry. Runs on a timer; call it directly to sweep now.</summary>
    public void RemoveExpired()
    {
        var now = DateTime.UtcNow;
        int removed = 0;
        foreach (var (key, entry) in _entries)
        {
            if (entry.IsExpired(now) && _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry)))
                removed++;
        }
        if (removed > 0)
            _logger.LogTrace("Removed {Count} expired cache entries", removed);
    }

    /// <inheritdoc />
    public Task SetAsync<T>(T item, CancellationToken ct = default, string? prefix = null)
        where T : class, IOnBaseCacheable
    {
        var json = System.Text.Json.JsonSerializer.Serialize(item, item.GetType(), JsonUtility.ApiOptions);
        foreach (var key in KeysFor(item, prefix))
        {
            _logger.LogTrace("Caching {Key}", key);
            _entries[key] = new Entry(json, _options.EntryLifetime);
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync<T>(T item, CancellationToken ct = default, string? prefix = null)
        where T : class, IOnBaseCacheable
    {
        foreach (var key in KeysFor(item, prefix))
            _entries.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<(bool, T?)> TryGetValueAsync<T>(string id, CancellationToken ct = default, string? prefix = null)
        where T : class, IOnBaseCacheable
    {
        bool found = TryGetValue<T>(id, out var item, prefix);
        return Task.FromResult((found, item));
    }

    /// <inheritdoc />
    public bool TryGetValue<T>(string id, out T? result, string? prefix = null)
        where T : class, IOnBaseCacheable
    {
        result = null;
        var key = CacheKey.Create<T>(id, prefix).ToString();
        if (!_entries.TryGetValue(key, out var entry))
            return false;
        var now = DateTime.UtcNow;
        if (entry.IsExpired(now))
        {
            _entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
            return false;
        }
        entry.Touch(now, _options.EntryLifetime);
        result = System.Text.Json.JsonSerializer.Deserialize<T>(entry.Json, JsonUtility.ApiOptions);
        return result is not null;
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync<T>(string id, CancellationToken ct = default, string? prefix = null)
        where T : class, IOnBaseCacheable
        => Task.FromResult(TryGetValue<T>(id, out _, prefix));

    /// <inheritdoc />
    public async Task<T?> GetOrCreateAsync<T>(string id, Func<CancellationToken, ValueTask<T>> factory, CancellationToken ct = default, string? prefix = null)
        where T : class, IOnBaseCacheable
    {
        if (TryGetValue<T>(id, out var cached, prefix))
            return cached;
        var created = await factory(ct).ConfigureAwait(false);
        if (created is not null)
            await SetAsync(created, ct, prefix).ConfigureAwait(false);
        return created;
    }

    /// <summary>Stops the cleanup timer.</summary>
    public void Dispose() => _cleanup.Dispose();

    private static IEnumerable<string> KeysFor<T>(T item, string? prefix) where T : class, IOnBaseCacheable
    {
        if (!string.IsNullOrEmpty(item.Id))
            yield return CacheKey.Create<T>(item.Id, prefix).ToString();
        if (!string.IsNullOrEmpty(item.Name) && item.Name != item.Id)
            yield return CacheKey.Create<T>(item.Name, prefix).ToString();
    }
}
