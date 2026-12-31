using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Infrastructure.Media;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Infrastructure;

public sealed class VideoRepositoryCursorTests
{
    [Fact]
    public async Task List_ComCursorInvalido_LancaArgumentException()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
        var repo = new VideoRepository(db);
        var userId = Guid.NewGuid();
        await repo.AddAsync(Video.Criar(userId, "video.mp4", 1024));
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            repo.ListByOwnerAsync(userId, 10, "%%%", false, null, Array.Empty<StatusVideo>()));
    }

    [Fact]
    public async Task StubMedia_ArquivoPequeno_NaoDecodifica()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(path, [1]);
            var probe = await new StubMediaInspector().ProbeAsync(path);
            Assert.False(probe.Decodable);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
