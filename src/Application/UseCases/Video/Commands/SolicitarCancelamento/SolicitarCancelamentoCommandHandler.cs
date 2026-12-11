using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.Logging;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.UseCases.Video.Commands.SolicitarCancelamento;

public sealed class SolicitarCancelamentoCommandHandler(
    IVideoRepository videos,
    IUnitOfWork unitOfWork,
    IProcessamentoCancelClient processamentoCancelClient,
    ILogger<SolicitarCancelamentoCommandHandler> logger)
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

        await using var tx = await unitOfWork.BeginTransactionAsync(cancellationToken);
        video.SolicitarCancelamento();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await processamentoCancelClient.SolicitarCancelamentoAsync(
            video.Id,
            video.UserId,
            cancellationToken);
        await tx.CommitAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.CancelamentoSolicitado,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Cancelamento solicitado");
        }
    }
}
