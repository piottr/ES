using ES.OrderPayments.API.Database;
using ES.OrderPayments.API.Dto;
using ES.OrderPayments.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ES.OrderPayments.API.Controllers;

[ApiController]
[Route("api/v1/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IWebhookProcessingService _webhookProcessingService;
    private readonly ISignatureService _signatureService;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        IWebhookProcessingService webhookProcessingService,
        ISignatureService signatureService,
        ILogger<WebhooksController> logger)
    {
        _webhookProcessingService = webhookProcessingService;
        _signatureService = signatureService;
        _logger = logger;
    }


    [HttpPost("payment-confirmed")]
    [EnableRateLimiting("WebhookPolicy")]
    public async Task<IActionResult> PaymentConfirmed([FromBody] PaymentConfirmedWebhookRequest request)
    {
        _logger.LogInformation("Webhook płatności {PaymentId} dla zamówienia {OrderId}.", request.PaymentId, request.OrderId);

        var result = await _webhookProcessingService.ProcessPaymentConfirmedAsync(request);
        
        //return StatusCode(StatusCodes.Status202Accepted, result);
        return Ok(result);
    }

    [HttpGet("generate-test-signatures")]
    public IActionResult GenerateTestSignatures()
    {
        var requests = new[]
        {
            new PaymentConfirmedWebhookRequest
            {
                PaymentId = "pay_2001",
                OrderId = "ord_1001",
                Amount = 199.99m,
                Currency = "PLN",
                Status = "Succeeded",
                ProviderTimestampUtc = DateTimeOffset.Parse("2026-05-24T12:00:00.000Z")
            },
            new PaymentConfirmedWebhookRequest
            {
                PaymentId = "pay_2002",
                OrderId = "ord_1002",
                Amount = 49.90m,
                Currency = "PLN",
                Status = "Succeeded",
                ProviderTimestampUtc = DateTimeOffset.Parse("2026-05-24T12:00:00.000Z")
            },
            new PaymentConfirmedWebhookRequest
            {
                PaymentId = "pay_2003",
                OrderId = "ord_1003",
                Amount = 10.00m,
                Currency = "PLN",
                Status = "Succeeded",
                ProviderTimestampUtc = DateTimeOffset.Parse("2026-05-24T12:00:00.000Z")
            }
        };

        var results = requests.Select(req => new
        {
            req.OrderId,
            req.PaymentId,
            req.Amount,
            req.Currency,
            req.Status,
            ProviderTimestampUtc = req.ProviderTimestampUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
            Signature = _signatureService.GenerateSignature(req)
        });

        return Ok(results);
    }
}
