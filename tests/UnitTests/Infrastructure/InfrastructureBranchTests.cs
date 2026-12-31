using Domain.Entities;
using Infrastructure.Messaging;
using Infrastructure.Storage;

namespace UnitTests.Infrastructure;

public sealed class InfrastructureBranchTests
{
    [Fact]
    public async Task InMemoryStorage_OpenReadMissing_Lanca()
    {
        var storage = new InMemoryObjectStorage();
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.OpenReadAsync("b", "missing"));
    }

    [Fact]
    public void UploadEventFactory_PersistenciaFalha()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        var factory = new UploadEventFactory();
        var msg = factory.PersistenciaFalha(video, "boom");
        Assert.Contains("boom", msg.Payload, StringComparison.Ordinal);
    }

    [Fact]
    public void OutboxMessage_Validacoes()
    {
        Assert.Throws<ArgumentException>(() =>
            OutboxMessage.Create(Guid.NewGuid(), " ", 1, DateTimeOffset.UtcNow, "{}"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OutboxMessage.Create(Guid.NewGuid(), "t", 0, DateTimeOffset.UtcNow, "{}"));
    }
}
