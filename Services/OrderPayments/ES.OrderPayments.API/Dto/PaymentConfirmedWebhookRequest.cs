using FluentValidation;
using ES.OrderPayments.API.Services;
using ES.OrderPayments.API.Database;
using Microsoft.EntityFrameworkCore;

namespace ES.OrderPayments.API.Dto;

public sealed class PaymentConfirmedWebhookRequest
{
    public string PaymentId { get; init; } = null!;

    public string OrderId { get; init; } = null!;

    public decimal Amount { get; init; }

    public string Currency { get; init; } = null!;

    public string Status { get; init; } = null!;

    public DateTimeOffset ProviderTimestampUtc { get; init; }

    public string Signature { get; init; } = null!;
}

public class PaymentConfirmedWebhookValidator
    : AbstractValidator<PaymentConfirmedWebhookRequest>
{
    public PaymentConfirmedWebhookValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();

        RuleFor(x => x.OrderId).NotEmpty();

        RuleFor(x => x.Amount)
            .GreaterThan(0);

        RuleFor(x => x.Currency)
            .Length(3);

        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => string.Equals(status, "Succeeded", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Status płatności nie jest obsługiwany. Dozwolony status to 'Succeeded'.");

        RuleFor(x => x.Signature)
            .NotEmpty();
    }
}