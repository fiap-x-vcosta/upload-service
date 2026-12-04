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
        var index = IndexOfTag(request.Tag);
        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken)
            ?? throw new DomainNotFoundException("Vídeo não encontrado.");

        if (video.UserId != request.UserId)
        {
            throw new DomainNotFoundException("Vídeo não encontrado.");
        }

        if (!video.ThumbsDisponiveis)
        {
            throw new DomainNotFoundException("Thumb não disponível.");
        }

        var key = video.ThumbObjectKey(index);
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

    private static int IndexOfTag(string tag)
    {
        for (var i = 0; i < ThumbTags.Count; i++)
        {
            if (string.Equals(ThumbTags.All[i], tag, StringComparison.Ordinal))
            {
                return i;
            }
        }

        throw new ArgumentException("Tag de thumb inválida.", nameof(tag));
    }
}
