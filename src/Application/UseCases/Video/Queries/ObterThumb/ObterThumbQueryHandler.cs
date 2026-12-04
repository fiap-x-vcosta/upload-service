using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.UseCases.Video.Queries.ObterThumb;

public sealed class ObterThumbQueryHandler(
    IVideoRepository videos,
    IObjectStorage storage,
    IOptions<StorageOptions> storageOptions) : IRequestHandler<ObterThumbQuery, ObterThumbResult>
{
    public async Task<ObterThumbResult> Handle(ObterThumbQuery request, CancellationToken cancellationToken)
    {
        if (request.Index is < 0 or >= ThumbTags.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Index), request.Index, "Índice de thumb inválido.");
        }

        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken)
            ?? throw new DomainNotFoundException("Vídeo não encontrado.");

        if (video.UserId != request.UserId)
        {
            throw new DomainNotFoundException("Vídeo não encontrado.");
        }

        var key = video.ThumbObjectKey(request.Index);
        var exists = await storage.ExistsAsync(
            storageOptions.Value.ThumbsBucket,
            key,
            cancellationToken);
        if (!exists)
        {
            throw new DomainNotFoundException("Thumb não disponível.");
        }

        var stream = await storage.OpenReadAsync(
            storageOptions.Value.ThumbsBucket,
            key,
            cancellationToken);
        return new ObterThumbResult(stream, "image/jpeg");
    }
}
