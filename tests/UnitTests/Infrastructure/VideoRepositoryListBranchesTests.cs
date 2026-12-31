using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Infrastructure;

public sealed class VideoRepositoryListBranchesTests
{
    [Fact]
    public async Task List_ComCursorValido_Filtra()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        var older = Video.Criar(userId, "video.mp4", 1024);
        var newer = Video.Criar(userId, "video.mp4", 1024);
        SetCriadoEm(older, DateTime.UtcNow.AddMinutes(-10));
        SetCriadoEm(newer, DateTime.UtcNow);
        await repo.AddAsync(older);
        await repo.AddAsync(newer);
        await db.SaveChangesAsync();

        var cursor = ListagemCursor.Encode(newer.CriadoEm, newer.Id, towardNext: true, ascending: false);

        var page = await repo.ListByOwnerAsync(userId, 10, cursor, false, null, Array.Empty<StatusVideo>());
        Assert.Single(page.Items);
        Assert.Equal(older.Id, page.Items[0].Id);
        Assert.Null(page.NextCursor);
        Assert.NotNull(page.PrevCursor);
    }

    [Fact]
    public async Task List_FiltroNomeEStatus_Aplica()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        var match = Video.Criar(userId, "Meu Vídeo Final.mp4", 1024);
        match.MarcarEmTriagem();
        match.MarcarEnfileirado(30, 1, 1, 1, 1);
        var other = Video.Criar(userId, "outro.mov", 1024);
        await repo.AddAsync(match);
        await repo.AddAsync(other);
        await db.SaveChangesAsync();

        var page = await repo.ListByOwnerAsync(
            userId,
            10,
            null,
            false,
            "meuvídeofinal",
            [StatusVideo.Enfileirado]);

        Assert.Single(page.Items);
        Assert.Equal(match.Id, page.Items[0].Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_PrevCursor_ComPaginaAnteriorExtra()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        var items = Enumerable.Range(0, 5)
            .Select(i =>
            {
                var video = Video.Criar(userId, $"v{i}.mp4", 1024);
                SetCriadoEm(video, DateTime.UtcNow.AddMinutes(-i));
                return video;
            })
            .ToArray();
        foreach (var video in items)
        {
            await repo.AddAsync(video);
        }

        await db.SaveChangesAsync();

        var first = await repo.ListByOwnerAsync(userId, 2, null, false, null, Array.Empty<StatusVideo>());
        Assert.Equal(2, first.Items.Count);
        Assert.NotNull(first.NextCursor);

        var second = await repo.ListByOwnerAsync(
            userId, 2, first.NextCursor, false, null, Array.Empty<StatusVideo>());
        Assert.Equal(2, second.Items.Count);
        Assert.NotNull(second.PrevCursor);

        var back = await repo.ListByOwnerAsync(
            userId, 2, second.PrevCursor, false, null, Array.Empty<StatusVideo>());
        Assert.Equal(2, back.Items.Count);
        Assert.Equal(first.Items[0].Id, back.Items[0].Id);
        Assert.NotNull(back.NextCursor);
    }

    [Fact]
    public async Task List_Ascending_OrdeneCrescente()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        var older = Video.Criar(userId, "old.mp4", 1024);
        var newer = Video.Criar(userId, "new.mp4", 1024);
        SetCriadoEm(older, DateTime.UtcNow.AddHours(-1));
        SetCriadoEm(newer, DateTime.UtcNow);
        await repo.AddAsync(older);
        await repo.AddAsync(newer);
        await db.SaveChangesAsync();

        var page = await repo.ListByOwnerAsync(userId, 10, null, ascending: true, null, Array.Empty<StatusVideo>());
        Assert.Equal(older.Id, page.Items[0].Id);
        Assert.Equal(newer.Id, page.Items[1].Id);
    }

    [Fact]
    public async Task List_CursorComSortDiferente_Lanca()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        var video = Video.Criar(userId, "video.mp4", 1024);
        await repo.AddAsync(video);
        await db.SaveChangesAsync();

        var cursor = ListagemCursor.Encode(video.CriadoEm, video.Id, towardNext: true, ascending: false);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            repo.ListByOwnerAsync(userId, 10, cursor, ascending: true, null, Array.Empty<StatusVideo>()));
    }

    [Fact]
    public void AppDbContext_NormalizeNomeFiltro_NaoSuportadoEmCliente()
    {
        Assert.Throws<NotSupportedException>(() => AppDbContext.NormalizeNomeFiltro("x"));
    }

    private static void SetCriadoEm(Video video, DateTime value)
    {
        typeof(Video).GetProperty(nameof(Video.CriadoEm))!
            .GetSetMethod(nonPublic: true)!
            .Invoke(video, [value]);
    }
}
