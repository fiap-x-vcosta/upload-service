namespace Domain.Exceptions;

public sealed class LimitePlanoExcedidoException : DomainException
{
    public LimitePlanoExcedidoException(string message)
        : base(message)
    {
    }
}
