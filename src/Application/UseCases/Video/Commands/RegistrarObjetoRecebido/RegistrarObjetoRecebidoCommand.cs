using MediatR;

namespace Application.UseCases.Video.Commands.RegistrarObjetoRecebido;

public sealed record RegistrarObjetoRecebidoCommand(
    string Bucket,
    string ObjectName) : IRequest<bool>;
