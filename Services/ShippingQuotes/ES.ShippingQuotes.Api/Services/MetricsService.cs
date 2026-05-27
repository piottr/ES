using ES.ShippingQuotes.Api.Services.Interfaces;

namespace ES.ShippingQuotes.Api.Services;


public class MetricsService : IMetricsService
{ 
    private long _totalRequests;
    private long _cacheHits;
    private long _cacheMisses;
    private long _providerFailures;

    public long TotalRequests => Volatile.Read(ref _totalRequests);
    public long CacheHits => Volatile.Read(ref _cacheHits);
    public long CacheMisses => Volatile.Read(ref _cacheMisses);
    public long ProviderFailures => Volatile.Read(ref _providerFailures);
    
    public void IncrementTotalRequests() => Interlocked.Increment(ref _totalRequests);
    public void IncrementCacheHits() => Interlocked.Increment(ref _cacheHits);
    public void IncrementCacheMisses() => Interlocked.Increment(ref _cacheMisses);
    public void IncrementProviderFailures() => Interlocked.Increment(ref _providerFailures);
}
