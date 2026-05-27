namespace ES.ShippingQuotes.Api.Dto;

public class MetricsResponseDto
{
    public long TotalRequests { get; set; }

    public long CacheHits { get; set; }

    public long CacheMisses { get; set; }

    public long ProviderFailures { get; set; }
}
