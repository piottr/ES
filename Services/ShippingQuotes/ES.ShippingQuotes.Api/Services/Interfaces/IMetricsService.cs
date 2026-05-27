namespace ES.ShippingQuotes.Api.Services.Interfaces;

public interface IMetricsService
{
    long TotalRequests { get; }
    long CacheHits { get; }
    long CacheMisses { get; }
    long ProviderFailures { get; }

    void IncrementTotalRequests();
    void IncrementCacheHits();
    void IncrementCacheMisses();
    void IncrementProviderFailures();
}