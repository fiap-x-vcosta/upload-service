using Application.Abstractions.Persistence;
using Domain.Enums;
using MediatR;

namespace Application.UseCases.Video.Queries.ListarVideos;

public sealed class ListarVideosQueryHandler(IVideoRepository videos)
    : IRequestHandler<ListarVideosQuery, ListarVideosResult>
{
    public async Task<ListarVideosResult> Handle(ListarVideosQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit is < 1 or > 100 ? 20 : request.Limit;
        var (items, nextCursor) = await videos.ListByOwnerAsync(
            request.UserId,
            limit,
            request.Cursor,
            cancellationToken);

        var mapped = items.Select(v => new VideoListItem(
            v.Id,
            v.NomeOriginal,
            v.Status,
            v.MotivoFalha,
            v.CriadoEm,
            v.DurationSeconds,
            v.Width,
            v.Height,
            v.SizeBytes,
            ThumbUrls(v.Id, v.Status))).ToArray();

        return new ListarVideosResult(mapped, nextCursor);
    }

    private static string[] ThumbUrls(Guid videoId, StatusVideo status)
    {
        if (status is not (
            StatusVideo.Enfileirado
            or StatusVideo.ExtraindoFrames
            or StatusVideo.CriandoZip
            or StatusVideo.CancelamentoSolicitado
            or StatusVideo.Sucesso))
        {
            return [];
        }

        return Enumerable.Range(0, ThumbTags.Count)
            .Select(i => $"/upload/videos/{videoId}/thumbs/{i}")
            .ToArray();
    }
}
