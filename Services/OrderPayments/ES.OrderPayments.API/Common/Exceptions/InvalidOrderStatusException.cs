namespace ES.OrderPayments.API.Common.Exceptions;

public class InvalidOrderStatusException : BusinessException
{
    public override int StatusCode => 409;

    public InvalidOrderStatusException(string orderId, string status)
        : base($"Zamówienie '{orderId}' ma status '{status}' i nie pozwala na przejście do 'Paid' (oczekiwano 'PendingPayment').") { }
}
