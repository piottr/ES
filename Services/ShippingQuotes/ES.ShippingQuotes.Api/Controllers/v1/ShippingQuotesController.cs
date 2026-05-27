using ES.ShippingQuotes.Api.Dto;
using ES.ShippingQuotes.Api.Services;
using ES.ShippingQuotes.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace ES.ShippingQuotes.Api.Controllers.V1;

[ApiController]
[Route("api/v1/shipping-quotes")]
public class ShippingQuotesController : ControllerBase
{
    private readonly HttpClient _partnerClient;
    private readonly ICacheService _cacheService;
    private readonly IMetricsService _metricsService;
    private readonly ILogger<ShippingQuotesController> _logger;

    public ShippingQuotesController(
        IHttpClientFactory httpClientFactory,
        ICacheService cacheService,
        IMetricsService metricsService,
        ILogger<ShippingQuotesController> logger)
    {
        _partnerClient = httpClientFactory.CreateClient("PartnerClient");
        _cacheService = cacheService;
        _metricsService = metricsService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetShippingQuote(
       [FromQuery] string country,
       [FromQuery] int weightGrams,
       [FromQuery] string service)
    {
        _metricsService.IncrementTotalRequests();

        _logger.LogInformation(
            "Rozpoczęcie wyceny wysyłki: Country={Country}, Weight={Weight}g, Service={Service}",
            country,
            weightGrams,
            service);

        if (string.IsNullOrWhiteSpace(country) ||
            string.IsNullOrWhiteSpace(service) ||
            weightGrams <= 0)
        {
            return BadRequest(CreateProblem(
                400,
                "Bad Request",
                "Niepoprawne parametry zapytania (country, service, weightGrams)."));
        }

        var cacheKey = GetCacheKey(country, weightGrams, service);

        var (cacheSuccess, cachedQuote, isStale) =
            _cacheService.TryGet<ShippingQuoteResponseDto>(cacheKey);

        // cache hit
        if (cacheSuccess && !isStale)
        {
            _metricsService.IncrementCacheHits();

            _logger.LogInformation(
                "Trafienie w cache dla klucza {CacheKey}",
                cacheKey);

            cachedQuote!.Source = "cache";

            return Ok(cachedQuote);
        }

        _metricsService.IncrementCacheMisses();

        try
        {
            var response = await CallPartnerApi(
                country,
                weightGrams,
                service);

            if (response.IsSuccessStatusCode)
            {
                var partnerData =
                    await response.Content.ReadFromJsonAsync<PartnerQuoteResponseDto>();

                if (partnerData != null)
                {
                    var quote = MapResponse(partnerData);

                    _cacheService.Set(
                        cacheKey,
                        quote,
                        TimeSpan.FromMinutes(5));

                    return Ok(quote);
                }
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem =
                    await response.Content.ReadFromJsonAsync<ProblemDetails>();

                return BadRequest(problem);
            }

            _metricsService.IncrementProviderFailures();

            _logger.LogWarning(
                "Partner zwrócił status {StatusCode}",
                response.StatusCode);
        }
        catch (Exception ex)
        {
            _metricsService.IncrementProviderFailures();

            _logger.LogError(
                ex,
                "Błąd podczas wywołania partner API");
        }

        if (cacheSuccess && cachedQuote != null)
        {
            _logger.LogInformation(
                "Zwrócono stale cache dla klucza {CacheKey}",
                cacheKey);

            cachedQuote.Source = "stale-cache";

            return Ok(cachedQuote);
        }

        return StatusCode(503, CreateProblem(
            503,
            "Service Unavailable",
            "Provider jest niedostępny i brak danych w cache."));
    }

    private string GetCacheKey(
        string country,
        int weightGrams,
        string service)
    {
        return $"quote:{country.ToLowerInvariant()}:{weightGrams}:{service.ToLowerInvariant()}";
    }

    private async Task<HttpResponseMessage> CallPartnerApi(
        string country,
        int weightGrams,
        string service)
    {
        var url =
            $"/partner-api/quote?country={Uri.EscapeDataString(country)}" +
            $"&weightGrams={weightGrams}" +
            $"&service={Uri.EscapeDataString(service)}";

        return await _partnerClient.GetAsync(url);
    }

    private ShippingQuoteResponseDto MapResponse(
        PartnerQuoteResponseDto partnerData)
    {
        return new ShippingQuoteResponseDto
        {
            Country = partnerData.Country,
            WeightGrams = partnerData.WeightGrams,
            Service = partnerData.Service,
            GrossAmount = partnerData.GrossAmount,
            Currency = partnerData.Currency,
            Source = "partner"
        };
    }

    private ProblemDetails CreateProblem(
        int status,
        string title,
        string detail)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
    }
}
