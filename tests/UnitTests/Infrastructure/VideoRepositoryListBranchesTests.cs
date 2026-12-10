using System.Reflection;
using Domain.Entities;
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

        var encode = typeof(VideoRepository).GetMethod("Encode", BindingFlags.NonPublic | BindingFlags.Static)!;
        var cursor = (string)encode.Invoke(null, [newer.CriadoEm, newer.Id])!;

        var (items, next) = await repo.ListByOwnerAsync(userId, 10, cursor);
        Assert.Single(items);
        Assert.Equal(older.Id, items[0].Id);
        Assert.Null(next);
    }

    private static void SetCriadoEm(Video video, DateTime value)
    {
        typeof(Video).GetProperty(nameof(Video.CriadoEm))!
            .GetSetMethod(nonPublic: true)!
            .Invoke(video, [value]);
    }
}

