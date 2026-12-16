using Domain.Entities;
using Domain.Enums;
using Domain.Listing;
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
        var older = Video.Criar(userId, "video.mp4");
        var newer = Video.Criar(userId, "video.mp4");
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
        var match = Video.Criar(userId, "Meu Vídeo Final.mp4");
        match.MarcarEmTriagem();
        match.MarcarEnfileirado(30, 1, 1, 1, 1);
        var other = Video.Criar(userId, "outro.mov");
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

    private static void SetCriadoEm(Video video, DateTime value)
    {
        typeof(Video).GetProperty(nameof(Video.CriadoEm))!
            .GetSetMethod(nonPublic: true)!
            .Invoke(video, [value]);
    }
}
