namespace ES.OrderPayments.API.Common.Exceptions;

public class InvalidPaymentStatusException : BusinessException
{
    public override int StatusCode => 400;

    public InvalidPaymentStatusException(string status)
        : base($"Status płatności '{status}' nie jest obsługiwany.")
    {
    }
}
