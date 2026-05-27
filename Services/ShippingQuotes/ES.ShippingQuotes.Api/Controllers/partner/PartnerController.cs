using ES.ShippingQuotes.Api.Dto;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace ES.ShippingQuotes.Api.Controllers.Partner;

[ApiController]
[Route("partner-api")]
public class PartnerController : ControllerBase
{
    private const int MaxWeightGrams = 30000;
    private const string Currency = "PLN";

    [HttpGet("quote")]
    public async Task<IActionResult> GetQuote(
        [FromQuery] string country,
        [FromQuery] int weightGrams,
        [FromQuery] string service)
    {
        var validationResult = await ValidateRequestAsync(country, weightGrams);

        if (validationResult != null)
        {
            return validationResult;
        }

        var grossAmount = CalculatePrice(country, weightGrams, service);

        var response = new QuoteResponseDto
        {
            Country = country,
            WeightGrams = weightGrams,
            Service = service,
            GrossAmount = grossAmount,
            Currency = Currency
        };

        return Ok(response);
    }

    private async Task<IActionResult?> ValidateRequestAsync(
        string country,
        int weightGrams)
    {
        if (IsFailScenario(country))
        {
            return ServiceUnavailable(
                "Partner API returned an intentional 503 FAIL scenario.");
        }

        if (IsTimeoutScenario(country))
        {
            await SimulateTimeoutAsync();
        }

        if (weightGrams > MaxWeightGrams)
        {
            return BadRequestProblem(
                $"Package weight exceeds partner limit of {MaxWeightGrams / 1000}kg.");
        }

        if (weightGrams <= 0)
        {
            return BadRequestProblem(
                "Weight must be greater than 0.");
        }

        return null;
    }

    private static bool IsFailScenario(string country) =>
        string.Equals(country, "FAIL", StringComparison.OrdinalIgnoreCase);

    private static bool IsTimeoutScenario(string country) =>
        string.Equals(country, "TIMEOUT", StringComparison.OrdinalIgnoreCase);

    private static async Task SimulateTimeoutAsync()
    {
        await Task.Delay(3000);
    }

    private static decimal CalculatePrice(
        string country,
        int weightGrams,
        string service)
    {
        var pricePerStep = IsExpress(service)
            ? 3.50m
            : 2.50m;

        var basePrice = IsExpress(service)
            ? 15.00m
            : 8.00m;

        var weightSteps = (decimal)Math.Ceiling(weightGrams / 500.0);

        var amount = basePrice + (weightSteps * pricePerStep);

        if (!IsPoland(country))
        {
            amount += 8.00m;
        }

        return amount;
    }

    private static bool IsExpress(string service) =>
        string.Equals(service, "express", StringComparison.OrdinalIgnoreCase);

    private static bool IsPoland(string country) =>
        string.Equals(country, "PL", StringComparison.OrdinalIgnoreCase);

    private BadRequestObjectResult BadRequestProblem(string detail)
    {
        return BadRequest(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Bad Request",
            Detail = detail
        });
    }

    private ObjectResult ServiceUnavailable(string detail)
    {
        return StatusCode(StatusCodes.Status503ServiceUnavailable,
            new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Service Unavailable",
                Detail = detail
            });
    }
}
