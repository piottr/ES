using ES.OrderPayments.API.Dto;
using System.Threading.Tasks;

namespace ES.OrderPayments.API.Services.Interfaces;

public record WebhookProcessingResult(string Message, bool Duplicate = false);

public interface IWebhookProcessingService
{
    Task<WebhookProcessingResult> ProcessPaymentConfirmedAsync(PaymentConfirmedWebhookRequest request);
}
