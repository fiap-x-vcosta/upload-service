using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Infrastructure.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace UnitTests.Infrastructure;

public sealed class RepositoriesTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task VideoRepository_AddGetList_Cursor()
    {
        await using var db = CreateDb();
        var repo = new VideoRepository(db);
        var uow = new UnitOfWork(db);
        var userId = Guid.NewGuid();
        var a = Video.Criar(userId, "video.mp4", 1024);
        var b = Video.Criar(userId, "video.mp4", 1024);
        await repo.AddAsync(a);
        await repo.AddAsync(b);
        await uow.SaveChangesAsync();

        var loaded = await repo.GetByIdAsync(a.Id);
        Assert.NotNull(loaded);

        var page1 = await repo.ListByOwnerAsync(userId, 1, null, false, null, Array.Empty<StatusVideo>());
        Assert.Single(page1.Items);
        Assert.NotNull(page1.NextCursor);
        Assert.Null(page1.PrevCursor);
        Assert.Equal(2, page1.TotalCount);

        var page2 = await repo.ListByOwnerAsync(
            userId, 1, page1.NextCursor, false, null, Array.Empty<StatusVideo>());
        Assert.Single(page2.Items);
        Assert.Null(page2.NextCursor);
        Assert.NotNull(page2.PrevCursor);
    }

    [Fact]
    public async Task VideoRepository_ListExpiredAguardandoUpload_E_Remove()
    {
        await using var db = CreateDb();
        var repo = new VideoRepository(db);
        var uow = new UnitOfWork(db);
        var expired = Video.Criar(Guid.NewGuid(), "old.mp4", 1024);
        var fresh = Video.Criar(Guid.NewGuid(), "new.mp4", 1024);
        await repo.AddAsync(expired);
        await repo.AddAsync(fresh);
        await uow.SaveChangesAsync();
        db.Entry(expired).Property(v => v.CriadoEm).CurrentValue = DateTime.UtcNow.AddHours(-2);
        await uow.SaveChangesAsync();

        var list = await repo.ListExpiredAguardandoUploadAsync(DateTime.UtcNow.AddMinutes(-30), 50);
        Assert.Single(list);
        Assert.Equal(expired.Id, list[0].Id);

        repo.Remove(list[0]);
        await uow.SaveChangesAsync();
        Assert.Null(await repo.GetByIdAsync(expired.Id));
        Assert.NotNull(await repo.GetByIdAsync(fresh.Id));
        Assert.Equal(StatusVideo.AguardandoUpload, fresh.Status);
    }

    [Fact]
    public async Task OutboxEInbox_Persist()
    {
        await using var db = CreateDb();
        var outbox = new OutboxRepository(db);
        var inbox = new InboxRepository(db);
        var uow = new UnitOfWork(db);

        var message = OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{\"a\":1}");
        await outbox.AddAsync(message);
        await uow.SaveChangesAsync();

        Assert.Single(db.OutboxMessages.Local);

        var eventId = Guid.NewGuid();
        Assert.False(await inbox.ExistsAsync(eventId));
        await inbox.AddAsync(InboxMessage.Create(eventId, DateTimeOffset.UtcNow));
        await uow.SaveChangesAsync();
        Assert.True(await inbox.ExistsAsync(eventId));
    }

    [Fact]
    public async Task UnitOfWork_Transaction_CommitPersiste()
    {
        await using var db = CreateDb();
        var uow = new UnitOfWork(db);
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);

        await using (var tx = await uow.BeginTransactionAsync())
        {
            db.Videos.Add(video);
            await uow.SaveChangesAsync();
            await tx.CommitAsync();
        }

        Assert.Equal(1, await db.Videos.CountAsync());
    }

    [Fact]
    public async Task UnitOfWork_Transaction_SemCommit_DisposeNaoLanca()
    {
        await using var db = CreateDb();
        var uow = new UnitOfWork(db);
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);

        await using (await uow.BeginTransactionAsync())
        {
            db.Videos.Add(video);
            await uow.SaveChangesAsync();
        }

        Assert.Equal(1, await db.Videos.CountAsync());
    }

    [Fact]
    public async Task StubsMedia_Funcionam()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(path, new byte[32]);
            var probe = await new StubMediaInspector().ProbeAsync(path);
            Assert.True(probe.Decodable);
            var jpeg = await new StubThumbGenerator().ExtractJpegAsync(path, 1);
            Assert.NotEmpty(jpeg);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
