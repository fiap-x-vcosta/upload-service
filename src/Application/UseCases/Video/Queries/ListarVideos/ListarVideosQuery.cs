using Domain.Enums;
using MediatR;

namespace Application.UseCases.Video.Queries.ListarVideos;

public sealed record ListarVideosQuery(Guid UserId, int Limit, string? Cursor) : IRequest<ListarVideosResult>;

public sealed record ListarVideosResult(IReadOnlyList<VideoListItem> Items, string? NextCursor);

public sealed record VideoListItem(
    Guid VideoId,
    StatusVideo Status,
    string? MotivoFalha,
    DateTime CriadoEm,
    IReadOnlyList<ThumbListItem> Thumbs);

public sealed record ThumbListItem(string Tag, bool Available);
