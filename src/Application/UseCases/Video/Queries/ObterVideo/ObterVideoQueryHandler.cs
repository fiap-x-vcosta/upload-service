using Application.Abstractions.Persistence;
using MediatR;

namespace Application.UseCases.Video.Queries.ObterVideo;

public sealed class ObterVideoQueryHandler(IVideoRepository videos)
    : IRequestHandler<ObterVideoQuery, ObterVideoResult?>
{
    public async Task<ObterVideoResult?> Handle(ObterVideoQuery request, CancellationToken cancellationToken)
    {
        var video = await videos.GetByIdAsync(request.VideoId, cancellationToken);
        if (video is null)
        {
            return null;
        }

        return new ObterVideoResult(
            video.Id,
            video.UserId,
            video.NomeOriginal,
            video.Status,
            video.MotivoFalha,
            video.DurationSeconds,
            video.Width,
            video.Height,
            video.SizeBytes,
            video.CriadoEm);
    }
}
