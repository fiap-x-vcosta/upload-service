using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.RegistrarObjetoRecebido;

public sealed class RegistrarObjetoRecebidoCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<RegistrarObjetoRecebidoCommandHandler> logger)
    : IRequestHandler<RegistrarObjetoRecebidoCommand, bool>
{
    public async Task<bool> Handle(
        RegistrarObjetoRecebidoCommand request,
        CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        if (!string.Equals(request.Bucket, options.OriginaisBucket, StringComparison.Ordinal))
        {
            return false;
        }

        if (!ObjectKeyOriginalParser.TryParse(request.ObjectName, out var userId, out var videoId))
        {
            return false;
        }

        var video = await videos.GetByIdAsync(videoId, cancellationToken);
        if (video is null || video.UserId != userId)
        {
            return false;
        }

        if (video.Status is not StatusVideo.AguardandoUpload)
        {
            return false;
        }

        if (!string.Equals(video.ObjectKeyOriginal, request.ObjectName, StringComparison.Ordinal))
        {
            return false;
        }

        var exists = await storage.ExistsAsync(
            options.OriginaisBucket,
            video.ObjectKeyOriginal,
            cancellationToken);
        if (!exists)
        {
            return false;
        }

        video.MarcarEmTriagem();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.TriagemIniciada,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Objeto original confirmado; vídeo em triagem");
        }

        return true;
    }
}
