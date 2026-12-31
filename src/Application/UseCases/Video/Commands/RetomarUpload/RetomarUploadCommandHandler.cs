using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.RetomarUpload;

public sealed class RetomarUploadCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<RetomarUploadCommandHandler> logger)
    : IRequestHandler<RetomarUploadCommand, RetomarUploadResult>
{
    public async Task<RetomarUploadResult> Handle(
        RetomarUploadCommand request,
        CancellationToken cancellationToken)
    {
        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken)
            ?? throw new DomainNotFoundException("Vídeo não encontrado.");

        if (video.UserId != request.UserId)
        {
            throw new DomainNotFoundException("Vídeo não encontrado.");
        }

        video.RetomarSessaoUpload(request.TamanhoBytes);

        var options = storageOptions.Value;
        var contentType = NormalizeContentType(request.ContentType);
        var ttl = TimeSpan.FromMinutes(Math.Max(1, options.SignedWriteUrlMinutes));
        var expiresAt = DateTimeOffset.UtcNow.Add(ttl);

        var uploadUrl = await storage.CreateSignedWriteUrlAsync(
            options.OriginaisBucket,
            video.ObjectKeyOriginal,
            contentType,
            Math.Min(request.TamanhoBytes, options.MaxUploadBytes),
            ttl,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.SessaoUploadRetomada,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("URL de escrita renovada para retomada");
        }

        return new RetomarUploadResult(video.Id, uploadUrl, expiresAt);
    }

    private static string NormalizeContentType(string? contentType)
    {
        var normalized = contentType?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return "application/octet-stream";
        }

        return normalized;
    }
}
