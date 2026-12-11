using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.AceitarUpload;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Application;

public sealed class AceitarUploadCommandHandlerTests
{
    [Fact]
    public async Task Handle_PersisteVideoEFazUpload()
    {
        var videos = new Mock<IVideoRepository>();
        var storage = new Mock<IObjectStorage>();
        var uow = new Mock<IUnitOfWork>();
        Video? added = null;
        videos.Setup(v => v.AddAsync(It.IsAny<Video>(), It.IsAny<CancellationToken>()))
            .Callback<Video, CancellationToken>((video, _) => added = video)
            .Returns(Task.CompletedTask);

        var handler = new AceitarUploadCommandHandler(
            videos.Object,
            storage.Object,
            uow.Object,
            Options.Create(new StorageOptions()),
            NullLogger<AceitarUploadCommandHandler>.Instance);

        await using var content = new MemoryStream([1, 2, 3, 4]);
        var result = await handler.Handle(
            new AceitarUploadCommand(Guid.NewGuid(), "sample.mp4", content, "video/mp4", 4),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result.VideoId);
        Assert.NotNull(added);
        Assert.Equal("sample.mp4", added.NomeOriginal);
        storage.Verify(s => s.UploadAsync(
            "fiap-x-upload-originais",
            It.IsAny<string>(),
            It.IsAny<Stream>(),
            "video/mp4",
            It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ArquivoMaiorQueLimite_Lanca()
    {
        var handler = new AceitarUploadCommandHandler(
            Mock.Of<IVideoRepository>(),
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions { MaxUploadBytes = 10 }),
            NullLogger<AceitarUploadCommandHandler>.Instance);

        await using var content = new MemoryStream(new byte[11]);
        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(
            new AceitarUploadCommand(Guid.NewGuid(), "sample.mp4", content, "video/mp4", 11),
            CancellationToken.None));
    }
}
