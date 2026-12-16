using System.Text;
using Application.Abstractions.Persistence;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database.Repositories;

public sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public Task AddAsync(Video video, CancellationToken cancellationToken = default)
    {
        db.Videos.Add(video);
        return Task.CompletedTask;
    }

    public Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Videos.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Video> Items, string? NextCursor)> ListByOwnerAsync(
        Guid userId,
        int limit,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = db.Videos.AsNoTracking().Where(v => v.UserId == userId);

        if (!string.IsNullOrWhiteSpace(cursor) && TryDecode(cursor, out var criadoEm, out var id))
        {
            query = query.Where(v =>
                v.CriadoEm < criadoEm
                || (v.CriadoEm == criadoEm && v.Id.CompareTo(id) < 0));
        }

        var take = limit + 1;
        var rows = await query
            .OrderByDescending(v => v.CriadoEm)
            .ThenByDescending(v => v.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        string? next = null;
        if (rows.Count > limit)
        {
            rows = rows.Take(limit).ToList();
            var last = rows[^1];
            next = Encode(last.CriadoEm, last.Id);
        }

        return (rows, next);
    }

    public async Task<Video?> ClaimNextEmTriagemAsync(CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var video = await db.Videos
            .FromSqlRaw(
                """
                SELECT * FROM videos
                WHERE "Status" = {0}
                ORDER BY "CriadoEm"
                FOR UPDATE SKIP LOCKED
                LIMIT 1
                """,
                (short)StatusVideo.EmTriagem)
            .FirstOrDefaultAsync(cancellationToken);

        if (video is null)
        {
            await tx.CommitAsync(cancellationToken);
            return null;
        }

        await tx.CommitAsync(cancellationToken);
        return video;
    }

    public async Task<IReadOnlyList<Video>> ListExpiredAguardandoUploadAsync(
        DateTime cutoffUtc,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var take = limit < 1 ? 50 : limit;
        return await db.Videos
            .Where(v => v.Status == StatusVideo.AguardandoUpload && v.CriadoEm < cutoffUtc)
            .OrderBy(v => v.CriadoEm)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Remove(Video video) => db.Videos.Remove(video);

    private static string Encode(DateTime criadoEm, Guid id)
    {
        var payload = $"{criadoEm.Ticks:D}|{id:N}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static bool TryDecode(string cursor, out DateTime criadoEm, out Guid id)
    {
        criadoEm = default;
        id = default;
        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }

            var raw = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            var parts = raw.Split('|');
            if (parts.Length != 2)
            {
                return false;
            }

            criadoEm = new DateTime(long.Parse(parts[0]), DateTimeKind.Utc);
            id = Guid.Parse(parts[1]);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
