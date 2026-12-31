using MediatR;

namespace Application.UseCases.Video.Queries.ObterUsoMensal;

public sealed record ObterUsoMensalQuery(Guid UserId, int Meses) : IRequest<ObterUsoMensalResult>
{
    public const int MesesMaximo = 12;
}

public sealed record ObterUsoMensalResult(Guid UserId, IReadOnlyList<UsoDoMes> Meses);

public sealed record UsoDoMes(DateOnly Mes, long BytesEnviados);
