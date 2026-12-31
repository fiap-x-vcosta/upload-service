using Domain.Entities;
using Domain.Enums;

namespace Application.Abstractions.Persistence;

public interface IVideoRepository
{
    Task AddAsync(Video video, CancellationToken cancellationToken = default);

    Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<VideoListPageResult> ListByOwnerAsync(
        Guid userId,
        int limit,
        string? cursor,
        bool ascending,
        string? nomeNormalizado,
        IReadOnlyList<StatusVideo> statuses,
        CancellationToken cancellationToken = default);

    Task<Video?> ClaimNextEmTriagemAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Video>> ListExpiredAguardandoUploadAsync(
        DateTime cutoffUtc,
        int limit,
        CancellationToken cancellationToken = default);

    void Remove(Video video);

    Task BloquearUsoDoUsuarioAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<long> SomarUsoDoMesAsync(
        Guid userId,
        DateTime inicioDoMesUtc,
        Guid ignorarVideoId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsoMensal>> ListarUsoMensalAsync(
        Guid userId,
        DateTime desdeUtc,
        CancellationToken cancellationToken = default);
}

public sealed record UsoMensal(int Ano, int Mes, long Bytes);

public sealed record VideoListPageResult(
    IReadOnlyList<Video> Items,
    string? NextCursor,
    string? PrevCursor,
    int TotalCount);
