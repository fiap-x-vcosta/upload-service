namespace Domain.Exceptions;

public sealed class AssinaturaUnavailableException : DomainException
{
    public const string Mensagem =
        "Não foi possível consultar os limites do plano. Tente novamente em instantes.";

    public AssinaturaUnavailableException()
        : base(Mensagem)
    {
    }
}
