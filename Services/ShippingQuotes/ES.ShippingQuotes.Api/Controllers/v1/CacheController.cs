using ES.ShippingQuotes.Api.Services;
using ES.ShippingQuotes.Api.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ES.ShippingQuotes.Api.Services.Interfaces;

namespace ES.ShippingQuotes.Api.Controllers.v1;

[ApiController]
[Route("api/v1/cache")]
public class CacheController : ControllerBase
{
    private readonly ICacheService _cacheService;

    public CacheController(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    [HttpPost("invalidate")] 
    public IActionResult Invalidate(
        [FromQuery] string? key, 
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InvalidateRequestDto? body = null)
    {
        var targetKey = key ?? body?.Key;

        if (string.IsNullOrEmpty(targetKey))
        {
            _cacheService.InvalidateAll();
            return Ok(new { message = "Pomyślnie wyczyszczono całą pamięć podręczną." });
        }

        _cacheService.Invalidate(targetKey);
        return Ok(new { message = $"Pomyślnie usunięto wpis '{targetKey}' z pamięci podręcznej." });
    }

    // InvalidateRequest moved to DTO namespace
}
