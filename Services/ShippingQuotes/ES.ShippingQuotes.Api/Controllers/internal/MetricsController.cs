using ES.ShippingQuotes.Api.Services;
using ES.ShippingQuotes.Api.Dto;
using Microsoft.AspNetCore.Mvc;
using ES.ShippingQuotes.Api.Services.Interfaces;

namespace ES.ShippingQuotes.Api.Controllers.v1;

[ApiController]
[Route("internal/metrics")]
public class MetricsController : ControllerBase
{
    private readonly IMetricsService _metricsService;

    public MetricsController(IMetricsService metricsService)
    {
        _metricsService = metricsService;
    }

    [HttpGet]
    public IActionResult GetMetrics()
    { 
        var dto = new MetricsResponseDto
        {
            TotalRequests = _metricsService.TotalRequests,
            CacheHits = _metricsService.CacheHits,
            CacheMisses = _metricsService.CacheMisses,
            ProviderFailures = _metricsService.ProviderFailures
        };

        return Ok(dto);
    }
}
