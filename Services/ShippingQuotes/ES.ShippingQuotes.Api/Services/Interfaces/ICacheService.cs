namespace ES.ShippingQuotes.Api.Services.Interfaces;

public interface ICacheService
{
    void Set<T>(string key, T value, TimeSpan ttl);
    (bool success, T? value, bool isStale) TryGet<T>(string key);
    void Invalidate(string key);
    void InvalidateAll();
}
