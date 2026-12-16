using Application.Abstractions.Persistence;
using Domain.Enums;
using MediatR;

namespace Application.UseCases.Video.Queries.ListarVideos;

public sealed class ListarVideosQueryHandler(IVideoRepository videos)
    : IRequestHandler<ListarVideosQuery, ListarVideosResult>
{
    public async Task<ListarVideosResult> Handle(ListarVideosQuery request, CancellationToken cancellationToken)
    {
        if (request.Limit is < 1 or > 50)
        {
            throw new ArgumentException("limit inválido.", nameof(request));
        }

        var page = await videos.ListByOwnerAsync(
            request.UserId,
            request.Limit,
            request.Cursor,
            request.Ascending,
            request.NomeNormalizado,
            request.Statuses,
            cancellationToken);

        var mapped = page.Items.Select(v => new VideoListItem(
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

        var totalPages = page.TotalCount == 0
            ? 0
            : (int)Math.Ceiling(page.TotalCount / (double)request.Limit);

        return new ListarVideosResult(
            mapped,
            page.NextCursor,
            page.PrevCursor,
            page.TotalCount,
            totalPages,
            request.Limit);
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
