using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.CriarSessaoUpload;

public sealed class CriarSessaoUploadCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<CriarSessaoUploadCommandHandler> logger)
    : IRequestHandler<CriarSessaoUploadCommand, CriarSessaoUploadResult>
{
    public async Task<CriarSessaoUploadResult> Handle(
        CriarSessaoUploadCommand request,
        CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        var contentType = NormalizeContentType(request.ContentType);
        var video = Domain.Entities.Video.Criar(
            request.UserId,
            request.NomeOriginal,
            request.TamanhoBytes);
        var ttl = TimeSpan.FromMinutes(Math.Max(1, options.SignedWriteUrlMinutes));
        var expiresAt = DateTimeOffset.UtcNow.Add(ttl);

        var uploadUrl = await storage.CreateSignedWriteUrlAsync(
            options.OriginaisBucket,
            video.ObjectKeyOriginal,
            contentType,
            Math.Min(request.TamanhoBytes, options.MaxUploadBytes),
            ttl,
            cancellationToken);

        await videos.AddAsync(video, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        using (DomainLogScope.Begin(
                   logger,
                   ObservabilityEventNames.VideoAceito,
                   userId: video.UserId,
                   videoId: video.Id))
        {
            logger.LogInformation("Sessão de upload criada");
        }

        return new CriarSessaoUploadResult(video.Id, uploadUrl, expiresAt);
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
