using ES.ShippingQuotes.Api.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace ES.ShippingQuotes.Api.Services;


public class CacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private CancellationTokenSource _resetTokenSource = new();

    public CacheService(IMemoryCache memoryCache) 
    {
        _memoryCache = memoryCache;
    }

    private class CacheWrapper<T>
    {
        public T Value { get; set; } = default!;
        public DateTimeOffset ExpirationUtc { get; set; }
    }

    public void Set<T>(string key, T value, TimeSpan ttl)
    {
        var wrapper = new CacheWrapper<T>
        {
            Value = value,
            ExpirationUtc = DateTimeOffset.UtcNow.Add(ttl)
        };

        var options = new MemoryCacheEntryOptions()
            .AddExpirationToken(new CancellationChangeToken(_resetTokenSource.Token))
            .SetAbsoluteExpiration(TimeSpan.FromHours(24));

        _memoryCache.Set(key, wrapper, options);
    }

    public (bool success, T? value, bool isStale) TryGet<T>(string key)
    {
        if (_memoryCache.TryGetValue(key, out var cachedValue) && cachedValue is CacheWrapper<T> wrapper)
        {
            var isStale = DateTimeOffset.UtcNow >= wrapper.ExpirationUtc;
            return (true, wrapper.Value, isStale);
        }

        return (false, default, false);
    }

    public void Invalidate(string key)
    {
        _memoryCache.Remove(key);
    }

    public void InvalidateAll()
    {
        var oldTokenSource = Interlocked.Exchange(ref _resetTokenSource, new CancellationTokenSource());
        oldTokenSource.Cancel();
        oldTokenSource.Dispose();
    }
}
