using ES.ShippingQuotes.Api.Common;
using ES.ShippingQuotes.Api.Services;
using ES.ShippingQuotes.Api.Services.Interfaces;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddMemoryCache();

builder.Services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddSingleton<IMetricsService, MetricsService>();

builder.Services.AddTransient<CorrelationIdDelegatingHandler>();

builder.Services.AddHttpClient("PartnerClient", client =>
{
    var baseUrl = builder.Configuration["PartnerSettings:BaseUrl"] ?? "http://localhost:5028";
    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
.AddResilienceHandler("PartnerResilience", pipelineBuilder =>
{
    //  Wyłącznik automatyczny (najbardziej zewnętrzny): Otwiera się po 3 kolejnych awariach trwających 30 sekund
    pipelineBuilder.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
    {
        FailureRatio = 1.0,
        SamplingDuration = TimeSpan.FromSeconds(60),
        MinimumThroughput = 3,
        BreakDuration = TimeSpan.FromSeconds(30),
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<TimeoutRejectedException>()
            .Handle<HttpRequestException>()
            .HandleResult(r => (int)r.StatusCode >= 500)
    });

    // 2 ponowne próby (łącznie 3 próby) w przypadku przekroczenia limitu czasu i błędów 5xx
    pipelineBuilder.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
    {
        MaxRetryAttempts = 2,
        Delay = TimeSpan.FromMilliseconds(100),
        BackoffType = DelayBackoffType.Constant,
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<TimeoutRejectedException>()
            .Handle<HttpRequestException>()
            .HandleResult(r => (int)r.StatusCode >= 500)
    });

    // 1 sekunda limitu czasu na każdą próbę
    pipelineBuilder.AddTimeout(TimeSpan.FromSeconds(1));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
