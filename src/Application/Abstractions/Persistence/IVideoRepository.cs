using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IVideoRepository
{
    Task AddAsync(Video video, CancellationToken cancellationToken = default);

    Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Video> Items, string? NextCursor)> ListByOwnerAsync(
        Guid userId,
        int limit,
        string? cursor,
        CancellationToken cancellationToken = default);

    Task<Video?> ClaimNextEmTriagemAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Video>> ListExpiredAguardandoUploadAsync(
        DateTime cutoffUtc,
        int limit,
        CancellationToken cancellationToken = default);

    void Remove(Video video);
}
