using ES.OrderPayments.API.Dto;
using ES.OrderPayments.API.Services.Interfaces;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ES.OrderPayments.API.Services;

public class SignatureService : ISignatureService
{
    private readonly string _secret;

    public SignatureService(IConfiguration configuration)
    {
        _secret = configuration["WebhookSettings:Secret"] 
                  ?? throw new InvalidOperationException("WebhookSettings:Secret is not configured.");
    }

    public bool VerifySignature(PaymentConfirmedWebhookRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Signature))
            return false;

        var expectedSignature = GenerateSignature(request);

        var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);
        var actualBytes = Encoding.UTF8.GetBytes(request.Signature.ToLowerInvariant());

        if (expectedBytes.Length != actualBytes.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    public string GenerateSignature(PaymentConfirmedWebhookRequest request)
    {
        var amountStr = request.Amount.ToString("0.00", CultureInfo.InvariantCulture);

        var timestampStr = request.ProviderTimestampUtc
            .ToUniversalTime()
            .ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        var payload = string.Join("|",
            request.PaymentId,
            request.OrderId,
            amountStr,
            request.Currency,
            request.Status,
            timestampStr
        );

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));

        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
