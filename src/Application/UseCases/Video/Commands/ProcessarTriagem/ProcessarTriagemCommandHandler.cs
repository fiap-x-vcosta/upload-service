using Application.Abstractions.Media;
using Application.Abstractions.Messaging;
using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using Domain.Enums;
using Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.ProcessarTriagem;

public sealed class ProcessarTriagemCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IMediaInspector mediaInspector,
    IThumbGenerator thumbGenerator,
    IUploadEventFactory eventFactory,
    IOutboxRepository outbox,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<ProcessarTriagemCommandHandler> logger) : IRequestHandler<ProcessarTriagemCommand, bool>
{
    public async Task<bool> Handle(ProcessarTriagemCommand request, CancellationToken cancellationToken)
    {
        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken);
        if (video is null || video.Status != StatusVideo.EmTriagem)
        {
            return false;
        }

        using (BeginScope(ObservabilityEventNames.TriagemIniciada, video))
        {
            logger.LogInformation("Triagem iniciada");
        }

        var options = storageOptions.Value;
        var tempPath = Path.Combine(Path.GetTempPath(), $"upload-triagem-{video.Id:N}");
        try
        {
            try
            {
                await storage.DownloadToFileAsync(
                    options.OriginaisBucket,
                    video.ObjectKeyOriginal,
                    tempPath,
                    cancellationToken);
            }
            catch (FileNotFoundException)
            {
                await RejectAsync(
                    video,
                    "Arquivo original não encontrado no storage.",
                    cancellationToken);
                return true;
            }

            var fileInfo = new FileInfo(tempPath);
            if (fileInfo.Length > options.MaxUploadBytes)
            {
                await RejectAsync(video, "Arquivo excede o tamanho máximo de 1 GB.", cancellationToken);
                return true;
            }

            if (video.ExcedeTamanhoDeclarado(fileInfo.Length))
            {
                await RejectAsync(video, "Arquivo excede o tamanho declarado no envio.", cancellationToken);
                return true;
            }

            var probe = await mediaInspector.ProbeAsync(tempPath, cancellationToken);
            if (!probe.Decodable)
            {
                await RejectAsync(video, probe.Motivo ?? "Formato de vídeo não suportado.", cancellationToken);
                return true;
            }

            if (probe.DurationSeconds > options.MaxDurationSeconds)
            {
                await RejectAsync(video, "Duração excede o máximo de 20 minutos.", cancellationToken);
                return true;
            }

            if (probe.TotalFrames is null or <= 0)
            {
                await RejectAsync(video, "Não foi possível determinar o total de frames.", cancellationToken);
                return true;
            }

            if (probe.DurationSeconds <= 0)
            {
                await RejectAsync(video, "Não foi possível determinar a duração do vídeo.", cancellationToken);
                return true;
            }

            if (probe.Width is null or <= 0 || probe.Height is null or <= 0)
            {
                await RejectAsync(video, "Não foi possível determinar a resolução do vídeo.", cancellationToken);
                return true;
            }

            try
            {
                var seeks = ThumbSeek.Resolve(probe.DurationSeconds);
                foreach (var (index, seconds) in seeks)
                {
                    var jpeg = await thumbGenerator.ExtractJpegAsync(tempPath, seconds, cancellationToken);
                    await using var thumbStream = new MemoryStream(jpeg);
                    await storage.UploadAsync(
                        options.ThumbsBucket,
                        video.ThumbObjectKey(index),
                        thumbStream,
                        "image/jpeg",
                        cancellationToken);
                }

                var signedUrl = await storage.CreateSignedReadUrlAsync(
                    options.OriginaisBucket,
                    video.ObjectKeyOriginal,
                    TimeSpan.FromDays(options.SignedReadUrlDays),
                    cancellationToken);

                video.MarcarEnfileirado(
                    probe.TotalFrames.Value,
                    probe.DurationSeconds,
                    probe.Width.Value,
                    probe.Height.Value,
                    fileInfo.Length);
                await outbox.AddAsync(eventFactory.TriagemSucesso(video), cancellationToken);
                await outbox.AddAsync(eventFactory.PersistenciaSucesso(video, signedUrl), cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                using (BeginScope(ObservabilityEventNames.TriagemSucesso, video))
                {
                    logger.LogInformation("Triagem concluída com sucesso");
                }

                using (BeginScope(ObservabilityEventNames.PersistenciaSucesso, video))
                {
                    logger.LogInformation("Mídia persistida com sucesso");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                video.MarcarFalhaAoPersistir(ex.Message);
                await outbox.AddAsync(eventFactory.PersistenciaFalha(video, ex.Message), cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                using (BeginScope(ObservabilityEventNames.PersistenciaFalha, video))
                {
                    logger.LogError(ex, "Falha ao persistir mídia após triagem");
                }
            }

            return true;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private async Task RejectAsync(
        Domain.Entities.Video video,
        string motivo,
        CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        await storage.DeleteAsync(options.OriginaisBucket, video.ObjectKeyOriginal, cancellationToken);
        video.RejeitarNaTriagem(motivo);
        await outbox.AddAsync(eventFactory.TriagemFalha(video, motivo), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (BeginScope(ObservabilityEventNames.TriagemRejeitada, video))
        {
            logger.LogWarning("Vídeo rejeitado na triagem");
        }
    }

    private IDisposable BeginScope(string eventName, Domain.Entities.Video video) =>
        DomainLogScope.Begin(logger, eventName, userId: video.UserId, videoId: video.Id);
}
