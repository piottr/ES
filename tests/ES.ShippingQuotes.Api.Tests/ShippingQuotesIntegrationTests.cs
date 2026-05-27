using ES.ShippingQuotes.Api.Common;
using ES.ShippingQuotes.Api.Dto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ES.ShippingQuotes.Api.Tests;

public class ShippingQuotesIntegrationTests : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Test");

                builder.ConfigureServices(services =>
                {
                    services.AddTransient<CorrelationIdDelegatingHandler>();
                    services.AddHttpClient("PartnerClient", client =>
                    {
                        client.BaseAddress = new Uri("http://localhost:5028");
                    })
                    .AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
                    .ConfigurePrimaryHttpMessageHandler(sp =>
                    {
                        return _factory.Server.CreateHandler();
                    });
                });
            });

        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Given_CacheIsEmpty_When_RequestingShippingQuote_Then_CacheMissAndReturnsDataFromPartner()
    {
        var country = "PL";
        var weightGrams = 1500;
        var service = "standard";

        var response = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<ShippingQuoteResponseDto>();
        
        Assert.NotNull(quote);
        Assert.Equal("partner", quote.Source);
        Assert.Equal("PL", quote.Country);
        Assert.Equal(1500, quote.WeightGrams);
        Assert.Equal("standard", quote.Service);
        Assert.Equal("PLN", quote.Currency);
        Assert.Equal(15.50m, quote.GrossAmount);

        var metricsResponse = await _client.GetAsync("/internal/metrics");
        var metrics = await metricsResponse.Content.ReadFromJsonAsync<MetricsDto>();
        Assert.NotNull(metrics);
        Assert.Equal(1, metrics.TotalRequests);
        Assert.Equal(0, metrics.CacheHits);
        Assert.Equal(1, metrics.CacheMisses);
    }

    [Fact]
    public async Task Given_CacheHasFreshEntry_When_RequestingIdenticalShippingQuote_Then_CacheHitAndReturnsCachedData()
    {
        var country = "PL";
        var weightGrams = 1500;
        var service = "standard";

        var response1 = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);

        var response2 = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");

        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
        var quote = await response2.Content.ReadFromJsonAsync<ShippingQuoteResponseDto>();
        
        Assert.NotNull(quote);
        Assert.Equal("cache", quote.Source);

        var metricsResponse = await _client.GetAsync("/internal/metrics");
        var metrics = await metricsResponse.Content.ReadFromJsonAsync<MetricsDto>();
        Assert.NotNull(metrics);
        Assert.Equal(2, metrics.TotalRequests);
        Assert.Equal(1, metrics.CacheHits);
        Assert.Equal(1, metrics.CacheMisses);
    }

    [Fact]
    public async Task Given_PartnerApiTimesOut_When_RequestingShippingQuote_Then_PollyRetriesAndThrowsException()
    {
        var country = "TIMEOUT";
        var weightGrams = 2000;
        var service = "express";

        var response = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        var metricsResponse = await _client.GetAsync("/internal/metrics");
        var metrics = await metricsResponse.Content.ReadFromJsonAsync<MetricsDto>();
        Assert.NotNull(metrics);
        Assert.Equal(1, metrics.TotalRequests);
        Assert.Equal(0, metrics.CacheHits);
        Assert.Equal(1, metrics.CacheMisses);
        Assert.Equal(1, metrics.ProviderFailures);
    }

    [Fact]
    public async Task Given_CacheHasFreshEntry_When_CacheIsInvalidated_Then_NextRequestIsCacheMissAndQueriesPartner()
    {
        var country = "PL";
        var weightGrams = 1500;
        var service = "standard";

        var response1 = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);

        var invalidateResponse = await _client.PostAsync("/api/v1/cache/invalidate", null);
        Assert.Equal(HttpStatusCode.OK, invalidateResponse.StatusCode);

        var response2 = await _client.GetAsync($"/api/v1/shipping-quotes?country={country}&weightGrams={weightGrams}&service={service}");

        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
        var quote = await response2.Content.ReadFromJsonAsync<ShippingQuoteResponseDto>();
        
        Assert.NotNull(quote);
        Assert.Equal("partner", quote.Source);
    }
      
    private class MetricsDto
    {
        public long TotalRequests { get; set; }
        public long CacheHits { get; set; }
        public long CacheMisses { get; set; }
        public long ProviderFailures { get; set; }
    }
}
