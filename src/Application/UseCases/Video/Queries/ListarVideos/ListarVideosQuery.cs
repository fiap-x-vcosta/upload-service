using Domain.Enums;
using MediatR;

namespace Application.UseCases.Video.Queries.ListarVideos;

public sealed record ListarVideosQuery(
    Guid UserId,
    int Limit,
    string? Cursor,
    bool Ascending,
    string? NomeNormalizado,
    IReadOnlyList<StatusVideo> Statuses) : IRequest<ListarVideosResult>;

public sealed record ListarVideosResult(
    IReadOnlyList<VideoListItem> Items,
    string? NextCursor,
    string? PrevCursor,
    int TotalCount,
    int TotalPages,
    int Limit);

public sealed record VideoListItem(
    Guid VideoId,
    string NomeOriginal,
    StatusVideo Status,
    string? MotivoFalha,
    DateTime CriadoEm,
    double? DurationSeconds,
    int? Width,
    int? Height,
    long? SizeBytes,
    IReadOnlyList<string> Thumbs);
