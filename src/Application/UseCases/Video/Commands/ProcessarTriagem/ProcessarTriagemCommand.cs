using MediatR;

namespace Application.UseCases.Video.Commands.ProcessarTriagem;

public sealed record ProcessarTriagemCommand(Guid VideoId) : IRequest<bool>;
