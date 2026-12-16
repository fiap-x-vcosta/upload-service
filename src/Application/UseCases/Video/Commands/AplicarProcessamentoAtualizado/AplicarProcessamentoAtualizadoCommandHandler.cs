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
        if (StatusJaAplicado(video.Status, status))
        {
            await inbox.AddAsync(InboxMessage.Create(request.EventId, DateTimeOffset.UtcNow), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogDebug("Evento de processamento duplicado ignorado: {Status}", status);
            return;
        }

        switch (status)
        {
            case "iniciado":
                video.MarcarExtraindoFrames();
                break;
            case "criandozip":
                video.MarcarCriandoZip();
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
                       duracaoSegundos: duracaoSegundos,
                       razaoPorDuracaoVideo: RazaoPorDuracaoVideo(duracaoSegundos, video.DurationSeconds),
                       segundosPorMb: SegundosPorMb(duracaoSegundos, video.SizeBytes)))
            {
                logger.LogInformation("Vídeo concluído em {DuracaoSegundos}s", duracaoSegundos);
            }
        }
    }

    private static double? RazaoPorDuracaoVideo(double duracaoSegundos, double? duracaoVideoSegundos) =>
        duracaoVideoSegundos is > 0
            ? Math.Round(duracaoSegundos / duracaoVideoSegundos.Value, 4)
            : null;

    private static double? SegundosPorMb(double duracaoSegundos, long? tamanhoBytes) =>
        tamanhoBytes is > 0
            ? Math.Round(duracaoSegundos / (tamanhoBytes.Value / 1_048_576d), 4)
            : null;

    private static bool StatusJaAplicado(StatusVideo atual, string status) =>
        status switch
        {
            "iniciado" => atual is StatusVideo.ExtraindoFrames
                or StatusVideo.CriandoZip
                or StatusVideo.Sucesso
                or StatusVideo.Falha
                or StatusVideo.Cancelado,
            "criandozip" => atual is StatusVideo.CriandoZip
                or StatusVideo.Sucesso
                or StatusVideo.Falha
                or StatusVideo.Cancelado,
            "sucesso" => atual is StatusVideo.Sucesso,
            "falha" => atual is StatusVideo.Falha,
            "cancelado" => atual is StatusVideo.Cancelado,
            _ => false
        };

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
