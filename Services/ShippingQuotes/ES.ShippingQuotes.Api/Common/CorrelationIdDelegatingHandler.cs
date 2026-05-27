using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ES.ShippingQuotes.Api.Common;

public class CorrelationIdDelegatingHandler : DelegatingHandler
{
    private readonly ICorrelationIdAccessor _correlationIdAccessor;

    public CorrelationIdDelegatingHandler(ICorrelationIdAccessor correlationIdAccessor)
    {
        _correlationIdAccessor = correlationIdAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(_correlationIdAccessor.CorrelationId))
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-ID", _correlationIdAccessor.CorrelationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
