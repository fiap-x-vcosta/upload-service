using MediatR;

namespace Application.UseCases.Video.Commands.SolicitarCancelamento;

public sealed record SolicitarCancelamentoCommand(Guid UserId, Guid VideoId) : IRequest;
