using System;

namespace ES.OrderPayments.API.Common.Exceptions;

public class OrderNotFoundException : BusinessException
{
    public override int StatusCode => 404;

    public OrderNotFoundException(string orderId)
        : base($"Zamówienie o ID '{orderId}' nie istnieje.") { }
}
