using ES.OrderPayments.API.Database;
using ES.OrderPayments.API.Dto;
using ES.OrderPayments.API.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ES.OrderPayments.API.Tests;

public class WebhookPaymentIntegrationTests : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private SqliteConnection _connection = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Test");

                builder.ConfigureAppConfiguration(config =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["WebhookSettings:Secret"] = "sandbox_secret_123"
                    });
                });

                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<OrderPaymentsDbContext>));

                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddDbContext<OrderPaymentsDbContext>(options =>
                    {
                        options.UseSqlite(_connection);
                    }); 

                    var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<OrderPaymentsDbContext>();
                    db.Database.EnsureCreated();
                });
            });

        _client = _factory.CreateClient(); 
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
    }

    [Fact]
    public async Task Given_PendingOrderAndValidWebhookRequest_When_ProcessingPayment_Then_OrderIsProcessedSuccessfully()
    {
        var signedRequest = new PaymentConfirmedWebhookRequest
        {
            PaymentId = "pay_123",
            OrderId = "ord_1001",
            Amount = 199.99m,
            Currency = "PLN",
            Status = "Succeeded",
            ProviderTimestampUtc = DateTime.Parse("2026-05-05T10:15:00Z"),
            Signature = "fe6dc3c4dfefe4d00e3a7502fe2f24d2fe4730c2fb324f6a27b0f349b461bd15"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", signedRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<WebhookProcessingResult>();

        Assert.NotNull(content);
        Assert.False(content.Duplicate);
        Assert.Equal("Potwierdzenie płatności zostało pomyślnie przetworzone.", content.Message);

        await using var db = await CreateDbContextAsync();
        var order = await db.Orders.FindAsync(signedRequest.OrderId);
        Assert.NotNull(order);
        Assert.Equal("Paid", order.Status);

        var processedPayment = await db.ProcessedPayments.FindAsync("pay_123");
        Assert.NotNull(processedPayment);
        Assert.Equal(signedRequest.OrderId, processedPayment.OrderId);
        Assert.Equal(signedRequest.Amount, processedPayment.Amount);

        var outboxMessage = await db.OutboxMessages.FirstOrDefaultAsync();
        Assert.NotNull(outboxMessage);
        Assert.Equal("OrderPaid", outboxMessage.Type);
        Assert.Null(outboxMessage.ProcessedOnUtc);
    }

    [Fact]
    public async Task Given_OrderAndValidWebhookRequest_When_ProcessingSamePayment_Then_OrderIsMarkedAsDuplicate()
    {
        var signedRequest = new PaymentConfirmedWebhookRequest
        {
            PaymentId = "pay_123",
            OrderId = "ord_1001",
            Amount = 199.99m,
            Currency = "PLN",
            Status = "Succeeded",
            ProviderTimestampUtc = DateTime.Parse("2026-05-05T10:15:00Z"),
            Signature = "fe6dc3c4dfefe4d00e3a7502fe2f24d2fe4730c2fb324f6a27b0f349b461bd15"
        };

        var firstResponse = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", signedRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", signedRequest);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var content = await secondResponse.Content.ReadFromJsonAsync<WebhookProcessingResult>();

        Assert.NotNull(content);
        Assert.True(content.Duplicate);
        Assert.Equal("Płatność została już przetworzona.", content.Message);

        await using var db = await CreateDbContextAsync();
        var outboxCount = await db.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);

        var processedCount = await db.ProcessedPayments.CountAsync();
        Assert.Equal(1, processedCount);
    }

    [Fact]
    public async Task Given_ValidRequestWithInvalidSignature_When_ProcessingWebhook_Then_ReturnsUnauthorized()
    {
        var request = new PaymentConfirmedWebhookRequest
        {
            PaymentId = "pay_invalid_sig",
            OrderId = "ord_1001",
            Amount = 199.99m,
            Currency = "PLN",
            Status = "Succeeded",
            ProviderTimestampUtc = DateTimeOffset.UtcNow,
            Signature = "invalid_signature_hex_code_123"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
        Assert.Equal("Unauthorized", problem.Title);
        Assert.Contains("Signature Verification Failed", problem.Detail);

        await using var db = await CreateDbContextAsync();
        var order = await db.Orders.FindAsync("ord_1001");
        Assert.NotNull(order);
        Assert.Equal("PendingPayment", order.Status);
    }

    [Fact]
    public async Task Given_OrderWithDifferentAmount_When_ProcessingWebhook_Then_ReturnsConflict()
    {
        var signedRequest = new PaymentConfirmedWebhookRequest
        {
            PaymentId = "pay_999",
            OrderId = "ord_1002",
            Amount = 99.99m,
            Currency = "PLN",
            Status = "Succeeded",
            ProviderTimestampUtc = DateTime.Parse("2026-05-05T10:20:00Z"),
            Signature = "088bdd2f360e9c408938bd56734eaedbbe8627f01a22287efee547dd44a3605b"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", signedRequest);
         
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.Equal("Conflict", problem.Title);
    }

    [Fact]
    public async Task Given_OrderAlreadyPaid_When_ProcessingWebhook_Then_ReturnsConflict()
    {
        var signedRequest = CreateSignedRequest(
            paymentId: "pay_already_paid",
            orderId: "ord_1003",
            amount: 10.00m,
            currency: "PLN",
            status: "Succeeded",
            timestamp: DateTimeOffset.UtcNow
        );

        var response = await _client.PostAsJsonAsync("/api/v1/webhooks/payment-confirmed", signedRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.Equal("Conflict", problem.Title);
        Assert.Contains("nie pozwala na przejście do 'Paid'", problem.Detail);
    }

    private async Task<OrderPaymentsDbContext> CreateDbContextAsync()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<OrderPaymentsDbContext>();
    }

    private PaymentConfirmedWebhookRequest CreateSignedRequest(
        string paymentId,
        string orderId,
        decimal amount,
        string currency,
        string status,
        DateTimeOffset timestamp)
    {
        var temp = new PaymentConfirmedWebhookRequest
        {
            PaymentId = paymentId,
            OrderId = orderId,
            Amount = amount,
            Currency = currency,
            Status = status,
            ProviderTimestampUtc = timestamp,
            Signature = ""
        };

        using var scope = _factory.Services.CreateScope();
        var signatureService = scope.ServiceProvider.GetRequiredService<ISignatureService>();
        var signature = signatureService.GenerateSignature(temp);

        return new PaymentConfirmedWebhookRequest
        {
            PaymentId = paymentId,
            OrderId = orderId,
            Amount = amount,
            Currency = currency,
            Status = status,
            ProviderTimestampUtc = timestamp,
            Signature = signature
        };
    }
}
