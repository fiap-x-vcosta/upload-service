using Application.Abstractions.Persistence;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;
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

    public async Task<VideoListPageResult> ListByOwnerAsync(
        Guid userId,
        int limit,
        string? cursor,
        bool ascending,
        string? nomeNormalizado,
        IReadOnlyList<StatusVideo> statuses,
        CancellationToken cancellationToken = default)
    {
        var filtered = db.Videos.AsNoTracking().Where(v => v.UserId == userId);

        if (statuses.Count > 0)
        {
            filtered = filtered.Where(v => statuses.Contains(v.Status));
        }

        if (!string.IsNullOrEmpty(nomeNormalizado))
        {
            filtered = ApplyNomeFilter(filtered, nomeNormalizado);
        }

        var totalCount = await filtered.CountAsync(cancellationToken);

        var query = filtered;
        var fetchTowardNext = true;
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            if (!ListagemCursor.TryDecode(cursor, out var criadoEm, out var id, out fetchTowardNext, out var cursorAscending)
                || cursorAscending != ascending)
            {
                throw new ArgumentException("Cursor inválido.", nameof(cursor));
            }

            query = ApplyCursor(query, criadoEm, id, fetchTowardNext, ascending);
        }

        var take = limit + 1;
        List<Video> rows;
        if (fetchTowardNext)
        {
            rows = await Order(query, ascending).Take(take).ToListAsync(cancellationToken);
        }
        else
        {
            rows = await Order(query, !ascending).Take(take).ToListAsync(cancellationToken);
            rows.Reverse();
        }

        var hasExtra = rows.Count > limit;
        if (hasExtra)
        {
            if (fetchTowardNext)
            {
                rows = rows.Take(limit).ToList();
            }
            else
            {
                rows = rows.Skip(rows.Count - limit).ToList();
            }
        }

        string? nextCursor = null;
        string? prevCursor = null;
        if (rows.Count > 0)
        {
            var first = rows[0];
            var last = rows[^1];
            var hasNext = fetchTowardNext ? hasExtra : true;
            var hasPrev = fetchTowardNext
                ? !string.IsNullOrWhiteSpace(cursor)
                : hasExtra;

            if (hasNext)
            {
                nextCursor = ListagemCursor.Encode(last.CriadoEm, last.Id, towardNext: true, ascending);
            }

            if (hasPrev)
            {
                prevCursor = ListagemCursor.Encode(first.CriadoEm, first.Id, towardNext: false, ascending);
            }
        }

        return new VideoListPageResult(rows, nextCursor, prevCursor, totalCount);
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

    public async Task BloquearUsoDoUsuarioAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsNpgsql())
        {
            return;
        }

        var chave = $"upload-uso:{userId:D}";
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({chave}, 0))",
            cancellationToken);
    }

    public Task<long> SomarUsoDoMesAsync(
        Guid userId,
        DateTime inicioDoMesUtc,
        Guid ignorarVideoId,
        CancellationToken cancellationToken = default)
    {
        var fim = inicioDoMesUtc.AddMonths(1);
        return VideosQueContamNoUso(userId)
            .Where(v => v.CriadoEm >= inicioDoMesUtc && v.CriadoEm < fim && v.Id != ignorarVideoId)
            .SumAsync(v => v.SizeBytes ?? v.TamanhoDeclaradoBytes ?? 0, cancellationToken);
    }

    public async Task<IReadOnlyList<UsoMensal>> ListarUsoMensalAsync(
        Guid userId,
        DateTime desdeUtc,
        CancellationToken cancellationToken = default) =>
        await VideosQueContamNoUso(userId)
            .Where(v => v.CriadoEm >= desdeUtc)
            .GroupBy(v => new { v.CriadoEm.Year, v.CriadoEm.Month })
            .Select(g => new UsoMensal(
                g.Key.Year,
                g.Key.Month,
                g.Sum(v => v.SizeBytes ?? v.TamanhoDeclaradoBytes ?? 0)))
            .ToListAsync(cancellationToken);

    private IQueryable<Video> VideosQueContamNoUso(Guid userId) =>
        db.Videos.AsNoTracking().Where(v =>
            v.UserId == userId
            && v.Status != StatusVideo.Falha
            && v.Status != StatusVideo.FalhaAoPersistir
            && (v.Status != StatusVideo.Cancelado || v.SizeBytes != null));

    private IQueryable<Video> ApplyNomeFilter(IQueryable<Video> query, string nomeNormalizado)
    {
        if (db.Database.IsNpgsql())
        {
            return query.Where(v =>
                AppDbContext.NormalizeNomeFiltro(v.NomeOriginal).Contains(nomeNormalizado));
        }

        var matchedIds = query
            .AsEnumerable()
            .Where(v =>
                (NomeParaFiltro.Normalizar(v.NomeOriginal) ?? string.Empty)
                    .Contains(nomeNormalizado, StringComparison.Ordinal))
            .Select(v => v.Id)
            .ToHashSet();

        return query.Where(v => matchedIds.Contains(v.Id));
    }

    private static IQueryable<Video> ApplyCursor(
        IQueryable<Video> query,
        DateTime criadoEm,
        Guid id,
        bool towardNext,
        bool ascending)
    {
        if (towardNext == ascending)
        {
            return query.Where(v =>
                v.CriadoEm > criadoEm
                || (v.CriadoEm == criadoEm && v.Id.CompareTo(id) > 0));
        }

        return query.Where(v =>
            v.CriadoEm < criadoEm
            || (v.CriadoEm == criadoEm && v.Id.CompareTo(id) < 0));
    }

    private static IOrderedQueryable<Video> Order(IQueryable<Video> query, bool ascending) =>
        ascending
            ? query.OrderBy(v => v.CriadoEm).ThenBy(v => v.Id)
            : query.OrderByDescending(v => v.CriadoEm).ThenByDescending(v => v.Id);
}
