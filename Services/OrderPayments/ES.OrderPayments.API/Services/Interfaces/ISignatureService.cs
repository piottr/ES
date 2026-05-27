using ES.OrderPayments.API.Dto;

namespace ES.OrderPayments.API.Services.Interfaces;

public interface ISignatureService
{
    bool VerifySignature(PaymentConfirmedWebhookRequest request);
    string GenerateSignature(PaymentConfirmedWebhookRequest request);
}
