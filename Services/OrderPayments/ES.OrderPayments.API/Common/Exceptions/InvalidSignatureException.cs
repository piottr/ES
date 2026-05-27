namespace ES.OrderPayments.API.Common.Exceptions;

public class InvalidSignatureException : BusinessException
{
    public override int StatusCode => 401;

    public InvalidSignatureException(string message = "Niepoprawna sygnatura webhooka (Signature Verification Failed).") 
        : base(message) { }
}
