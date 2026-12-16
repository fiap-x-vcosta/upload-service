using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Logging;
using Application.Options;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Commands.LimparSessoesUploadExpiradas;

public sealed class LimparSessoesUploadExpiradasCommandHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IUnitOfWork unitOfWork,
    IOptions<StorageOptions> storageOptions,
    ILogger<LimparSessoesUploadExpiradasCommandHandler> logger)
    : IRequestHandler<LimparSessoesUploadExpiradasCommand, int>
{
    public async Task<int> Handle(
        LimparSessoesUploadExpiradasCommand request,
        CancellationToken cancellationToken)
    {
        var options = storageOptions.Value;
        var ttlMinutes = Math.Max(1, options.AguardandoUploadTtlMinutes);
        var cutoff = DateTime.UtcNow.AddMinutes(-ttlMinutes);
        var expired = await videos.ListExpiredAguardandoUploadAsync(cutoff, 100, cancellationToken);
        if (expired.Count == 0)
        {
            return 0;
        }

        foreach (var video in expired)
        {
            await storage.DeleteAsync(
                options.OriginaisBucket,
                video.ObjectKeyOriginal,
                cancellationToken);
            videos.Remove(video);

            using (DomainLogScope.Begin(
                       logger,
                       ObservabilityEventNames.SessaoUploadExpirada,
                       userId: video.UserId,
                       videoId: video.Id))
            {
                logger.LogInformation("Sessão de upload expirada removida");
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }
}
