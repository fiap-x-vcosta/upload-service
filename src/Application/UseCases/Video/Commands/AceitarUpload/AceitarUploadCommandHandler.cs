using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.AceitarUpload;

public sealed class AceitarUploadCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<AceitarUploadCommandHandler> logger) : IRequestHandler<AceitarUploadCommand, AceitarUploadResult>
{
    public async Task<AceitarUploadResult> Handle(AceitarUploadCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.Content);

        var options = storageOptions.Value;
        if (request.ContentLength is > 0 && request.ContentLength > options.MaxUploadBytes)
        {
            throw new ArgumentException("Arquivo excede o tamanho máximo de 1 GB.");
        }

        var video = Domain.Entities.Video.Criar(request.UserId, request.NomeOriginal);
        var contentType = string.IsNullOrWhiteSpace(request.ContentType)
            ? "application/octet-stream"
            : request.ContentType;

        await using var limited = new LimitedReadStream(request.Content, options.MaxUploadBytes);
        await storage.UploadAsync(
            options.OriginaisBucket,
            video.ObjectKeyOriginal,
            limited,
            contentType,
            cancellationToken);

        await videos.AddAsync(video, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.VideoAceito,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Vídeo aceito para triagem");
        }

        return new AceitarUploadResult(video.Id);
    }
}
