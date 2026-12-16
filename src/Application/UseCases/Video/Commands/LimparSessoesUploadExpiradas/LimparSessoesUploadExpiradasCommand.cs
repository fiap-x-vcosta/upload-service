using MediatR;

namespace Application.UseCases.Video.Commands.LimparSessoesUploadExpiradas;

public sealed record LimparSessoesUploadExpiradasCommand : IRequest<int>;
