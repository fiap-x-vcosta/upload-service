using Domain.Enums;
using MediatR;

namespace Application.UseCases.Video.Queries.ObterVideo;

public sealed record ObterVideoQuery(Guid VideoId) : IRequest<ObterVideoResult?>;

public sealed record ObterVideoResult(
    Guid VideoId,
    Guid UserId,
    string NomeOriginal,
    StatusVideo Status,
    string? MotivoFalha,
    double? DurationSeconds,
    int? Width,
    int? Height,
    long? SizeBytes,
    DateTime CriadoEm);
