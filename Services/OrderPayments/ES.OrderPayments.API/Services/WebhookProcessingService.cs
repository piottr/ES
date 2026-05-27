using ES.OrderPayments.API.Database;
using ES.OrderPayments.API.Dto;
using ES.OrderPayments.API.Common.Exceptions;
using ES.OrderPayments.API.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ES.OrderPayments.API.Services;

public class WebhookProcessingService : IWebhookProcessingService
{
    private readonly OrderPaymentsDbContext _context;
    private readonly ISignatureService _signatureService;
    private readonly IValidator<PaymentConfirmedWebhookRequest> _validator;
    private readonly ILogger<WebhookProcessingService> _logger;

    public WebhookProcessingService(
        OrderPaymentsDbContext context,
        ISignatureService signatureService,
        IValidator<PaymentConfirmedWebhookRequest> validator,
        ILogger<WebhookProcessingService> logger)
    {
        _context = context;
        _signatureService = signatureService;
        _validator = validator;
        _logger = logger;
    }

    public async Task<WebhookProcessingResult> ProcessPaymentConfirmedAsync(
        PaymentConfirmedWebhookRequest request)
    {
        await ValidateRequestAsync(request);

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var alreadyProcessed = await _context.ProcessedPayments
                .AsNoTracking()
                .AnyAsync(x => x.PaymentId == request.PaymentId);

            if (alreadyProcessed)
            {
                _logger.LogInformation("Płatność {PaymentId} była już przetowrzona.", request.PaymentId);
                return new WebhookProcessingResult("Płatność została już przetworzona.", Duplicate: true);
            }

            var order = await GetOrderAsync(request.OrderId);
            ValidateBusinessRules(order, request);
            await ProcessPaymentAsync(order, request);

            await transaction.CommitAsync();


            _logger.LogInformation("Płatność {PaymentId} dla zamówienia {OrderId} przetworzona.", request.PaymentId, request.OrderId);
            return new WebhookProcessingResult("Potwierdzenie płatności zostało pomyślnie przetworzone.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
     
    private async Task ValidateRequestAsync(PaymentConfirmedWebhookRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Błąd walidacji dla {PaymentId}: {Errors}",
                request.PaymentId, string.Join(", ", validationResult.Errors.Select(x => x.ErrorMessage)));
            throw new ValidationException(validationResult.Errors);
        }

        if (!_signatureService.VerifySignature(request))
        {
            _logger.LogWarning("Niepoprawna sygnatura dla płatności {PaymentId}.", request.PaymentId);
            throw new InvalidSignatureException();
        }
    }

    private async Task<Order> GetOrderAsync(string orderId)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId);

        if (order is null)
        {
            _logger.LogWarning("Zamówienie {OrderId} nie istnieje.", orderId);
            throw new OrderNotFoundException(orderId);
        }

        return order;
    }

    private void ValidateBusinessRules(Order order, PaymentConfirmedWebhookRequest request)
    {
        // 
        if (!string.Equals(request.Status, "Succeeded", StringComparison.OrdinalIgnoreCase))
            throw new InvalidPaymentStatusException(request.Status);

        if (order.Amount != request.Amount ||
            !string.Equals(order.Currency, request.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new PaymentAmountMismatchException(
                $"Oczekiwano: {order.Amount} {order.Currency}, otrzymano: {request.Amount} {request.Currency}.");
        }

        if (!string.Equals(order.Status, "PendingPayment", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOrderStatusException(order.OrderId, order.Status);
    }


    private async Task ProcessPaymentAsync(Order order, PaymentConfirmedWebhookRequest request)
    {
        order.Status = "Paid";

        _context.ProcessedPayments.Add(new ProcessedPayment
        {
            PaymentId = request.PaymentId,
            OrderId = request.OrderId,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = request.Status,
            ProviderTimestampUtc = request.ProviderTimestampUtc,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        });

        var paymentEvent = new
        {
            EventId = Guid.NewGuid(),
            request.PaymentId,
            request.OrderId,
            request.Amount,
            request.Currency,
            request.Status,
            request.ProviderTimestampUtc,
            TimestampUtc = DateTimeOffset.UtcNow
        };

        _context.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = "OrderPaid",
            Content = JsonSerializer.Serialize(paymentEvent),
            OccurredOnUtc = DateTimeOffset.UtcNow,
            ProcessedOnUtc = null
        });

        await _context.SaveChangesAsync();
    }
}
