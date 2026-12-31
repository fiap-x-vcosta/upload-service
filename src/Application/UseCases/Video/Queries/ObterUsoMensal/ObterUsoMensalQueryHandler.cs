using Application.Abstractions.Persistence;
using Domain.Services;
using MediatR;

namespace Application.UseCases.Video.Queries.ObterUsoMensal;

public sealed class ObterUsoMensalQueryHandler(IVideoRepository videos, TimeProvider timeProvider)
    : IRequestHandler<ObterUsoMensalQuery, ObterUsoMensalResult>
{
    public async Task<ObterUsoMensalResult> Handle(
        ObterUsoMensalQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Meses is < 1 or > ObterUsoMensalQuery.MesesMaximo)
        {
            throw new ArgumentException(
                $"meses deve estar entre 1 e {ObterUsoMensalQuery.MesesMaximo}.",
                nameof(request));
        }

        var mesAtual = MesCalendario.InicioUtc(timeProvider.GetUtcNow().UtcDateTime);
        var usos = await videos.ListarUsoMensalAsync(
            request.UserId,
            mesAtual.AddMonths(1 - request.Meses),
            cancellationToken);
        var bytesPorMes = usos.ToDictionary(u => new DateOnly(u.Ano, u.Mes, 1), u => u.Bytes);

        var meses = Enumerable.Range(0, request.Meses)
            .Select(i => DateOnly.FromDateTime(mesAtual.AddMonths(-i)))
            .Select(mes => new UsoDoMes(mes, bytesPorMes.GetValueOrDefault(mes)))
            .ToList();

        return new ObterUsoMensalResult(request.UserId, meses);
    }
}
