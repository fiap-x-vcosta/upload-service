using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.AplicarProcessamentoAtualizado;

public sealed class AplicarProcessamentoAtualizadoCommandHandler(
    IVideoRepository videos,
    IInboxRepository inbox,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<AplicarProcessamentoAtualizadoCommandHandler> logger)
    : IRequestHandler<AplicarProcessamentoAtualizadoCommand>
{
    public async Task Handle(AplicarProcessamentoAtualizadoCommand request, CancellationToken cancellationToken)
    {
        if (await inbox.ExistsAsync(request.EventId, cancellationToken))
        {
            return;
        }

        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken);
        if (video is null || video.UserId != request.UserId)
        {
            await inbox.AddAsync(InboxMessage.Create(request.EventId, DateTimeOffset.UtcNow), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        var status = request.Status.Trim().ToLowerInvariant();
        switch (status)
        {
            case "iniciado":
                video.MarcarProcessando();
                break;
            case "sucesso":
                video.MarcarSucesso();
                await storage.DeleteAsync(
                    storageOptions.Value.OriginaisBucket,
                    video.ObjectKeyOriginal,
                    cancellationToken);
                break;
            case "falha":
                video.MarcarFalha(string.IsNullOrWhiteSpace(request.Motivo) ? "Falha no processamento." : request.Motivo);
                await DeleteOriginalAndThumbsAsync(video, cancellationToken);
                break;
            case "cancelado":
                video.MarcarCancelado();
                await DeleteOriginalAndThumbsAsync(video, cancellationToken);
                break;
            default:
                throw new ArgumentException($"Status de processamento inválido: {request.Status}");
        }

        await inbox.AddAsync(InboxMessage.Create(request.EventId, DateTimeOffset.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.StatusProjetado,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Status do vídeo projetado: {Status}", status);
        }

        if (status == "sucesso")
        {
            var duracaoSegundos = Math.Round((DateTime.UtcNow - video.CriadoEm).TotalSeconds, 3);
            using (DomainLogScope.Begin(
                       logger,
                       ObservabilityEventNames.VideoConcluido,
                       userId: video.UserId,
                       videoId: video.Id,
                       duracaoSegundos: duracaoSegundos))
            {
                logger.LogInformation("Vídeo concluído em {DuracaoSegundos}s", duracaoSegundos);
            }
        }
    }

    private async Task DeleteOriginalAndThumbsAsync(Domain.Entities.Video video, CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        await storage.DeleteAsync(options.OriginaisBucket, video.ObjectKeyOriginal, cancellationToken);
        for (var i = 0; i < ThumbTags.Count; i++)
        {
            await storage.DeleteAsync(options.ThumbsBucket, video.ThumbObjectKey(i), cancellationToken);
        }
    }
}
