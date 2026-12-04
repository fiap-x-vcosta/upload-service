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
            v.Status,
            v.MotivoFalha,
            v.CriadoEm,
            ThumbTags.All.Select(tag => new ThumbListItem(tag, v.ThumbsDisponiveis)).ToArray())).ToArray();

        return new ListarVideosResult(mapped, nextCursor);
    }
}
