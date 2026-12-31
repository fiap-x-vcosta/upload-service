using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Queries.ObterThumb;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class ObterThumbQueryHandlerTests
{
    [Fact]
    public async Task Handle_IndiceInvalido_Lanca()
    {
        var handler = new ObterThumbQueryHandler(
            Mock.Of<IVideoRepository>(),
            Mock.Of<IObjectStorage>(),
            Options.Create(new StorageOptions()));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => handler.Handle(
            new ObterThumbQuery(Guid.NewGuid(), Guid.NewGuid(), 9),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DonoComThumb_RetornaStream()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        storage.Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1, 2]));

        var handler = new ObterThumbQueryHandler(videos.Object, storage.Object, Options.Create(new StorageOptions()));
        var result = await handler.Handle(new ObterThumbQuery(video.UserId, video.Id, 0), CancellationToken.None);
        Assert.Equal("image/jpeg", result.ContentType);
    }

    [Fact]
    public async Task Handle_OutroUsuario_NotFound()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);

        var handler = new ObterThumbQueryHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Options.Create(new StorageOptions()));

        await Assert.ThrowsAsync<DomainNotFoundException>(() => handler.Handle(
            new ObterThumbQuery(Guid.NewGuid(), video.Id, 0),
            CancellationToken.None));
    }
}
