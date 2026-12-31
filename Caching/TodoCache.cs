using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace TodoApi.Caching;

/// <summary>Caches todo reads in memory. Every write must call <see cref="Clear"/>.</summary>
public class TodoCache(IMemoryCache cache)
{
    // Only limits staleness when something other than this process changes the database.
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private CancellationTokenSource _generation = new();

    /// <summary>Returns the cached value, or loads and caches it. Null results are not cached.</summary>
    public async Task<T?> GetOrLoadAsync<T>(object key, Func<Task<T?>> load) where T : class
    {
        if (cache.TryGetValue(key, out T? cached))
            return cached;

        // Taken before loading, so a value read before a concurrent write is already expired when stored.
        var generation = Volatile.Read(ref _generation).Token;
        var value = await load();

        if (value is not null)
        {
            cache.Set(key, value, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = Lifetime }
                .AddExpirationToken(new CancellationChangeToken(generation)));
        }

        return value;
    }

    /// <summary>Drops every cached item and list, because one write can affect any filtered list.</summary>
    public void Clear() => Interlocked.Exchange(ref _generation, new CancellationTokenSource()).Cancel();
}
