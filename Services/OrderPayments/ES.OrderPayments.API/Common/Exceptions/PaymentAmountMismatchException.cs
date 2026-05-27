using System;

namespace ES.OrderPayments.API.Common.Exceptions;

public class PaymentAmountMismatchException : BusinessException
{
    public override int StatusCode => 409;

    public PaymentAmountMismatchException(string detail)
        : base(detail) { }
}
