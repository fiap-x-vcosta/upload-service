using MediatR;

namespace Application.UseCases.Video.Commands.AplicarProcessamentoAtualizado;

public sealed record AplicarProcessamentoAtualizadoCommand(
    Guid EventId,
    Guid VideoId,
    Guid UserId,
    string Status,
    string? Motivo) : IRequest;
