using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.SolicitarCancelamento;

public sealed class SolicitarCancelamentoCommandHandler(
    IVideoRepository videos,
    IUnitOfWork unitOfWork,
    IProcessamentoCancelClient processamentoCancelClient,
    IObjectStorage storage,
    IOptions<StorageOptions> storageOptions,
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

        if (video.Status is StatusVideo.AguardandoUpload)
        {
            await CancelarSessaoAsync(video, cancellationToken);
            return;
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

    private async Task CancelarSessaoAsync(
        Domain.Entities.Video video,
        CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        video.CancelarSessaoAguardandoUpload();
        await storage.DeleteAsync(
            options.OriginaisBucket,
            video.ObjectKeyOriginal,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.SessaoUploadCancelada,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Sessão de upload cancelada");
        }
    }
}
