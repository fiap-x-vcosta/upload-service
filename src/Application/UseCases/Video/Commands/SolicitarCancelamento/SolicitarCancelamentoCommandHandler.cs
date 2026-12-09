using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Domain.Exceptions;
using MediatR;

namespace Application.UseCases.Video.Commands.SolicitarCancelamento;

public sealed class SolicitarCancelamentoCommandHandler(
    IVideoRepository videos,
    IUnitOfWork unitOfWork,
    IProcessamentoCancelClient processamentoCancelClient)
    : IRequestHandler<SolicitarCancelamentoCommand>
{
    public async Task Handle(SolicitarCancelamentoCommand request, CancellationToken cancellationToken)
    {
        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken)
            ?? throw new DomainNotFoundException("Vídeo não encontrado.");

        if (video.UserId != request.UserId)
        {
            throw new DomainNotFoundException("Vídeo não encontrado.");
        }

        await processamentoCancelClient.SolicitarCancelamentoAsync(
            video.Id,
            video.UserId,
            cancellationToken);

        video.SolicitarCancelamento();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
