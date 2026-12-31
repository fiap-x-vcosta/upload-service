using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.RegistrarObjetoRecebido;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class RegistrarObjetoRecebidoCommandHandlerTests
{
    [Fact]
    public async Task Handle_AguardandoUpload_PromoveEmTriagem()
    {
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), video.ObjectKeyOriginal, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var uow = new Mock<IUnitOfWork>();

        var handler = new RegistrarObjetoRecebidoCommandHandler(
            videos.Object,
            storage.Object,
            uow.Object,
            Options.Create(new StorageOptions()),
            NullLogger<RegistrarObjetoRecebidoCommandHandler>.Instance);

        var ok = await handler.Handle(
            new RegistrarObjetoRecebidoCommand("fiap-x-upload-originais", video.ObjectKeyOriginal),
            CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(StatusVideo.EmTriagem, video.Status);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_JaEmTriagem_NoOp()
    {
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 1024);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);

        var handler = new RegistrarObjetoRecebidoCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<RegistrarObjetoRecebidoCommandHandler>.Instance);

        var ok = await handler.Handle(
            new RegistrarObjetoRecebidoCommand("fiap-x-upload-originais", video.ObjectKeyOriginal),
            CancellationToken.None);

        Assert.False(ok);
        Assert.Equal(StatusVideo.EmTriagem, video.Status);
    }

    [Fact]
    public async Task Handle_BucketErrado_RetornaFalse()
    {
        var handler = new RegistrarObjetoRecebidoCommandHandler(
            Mock.Of<IVideoRepository>(),
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<RegistrarObjetoRecebidoCommandHandler>.Instance);

        var ok = await handler.Handle(
            new RegistrarObjetoRecebidoCommand("outro-bucket", "a/b/original"),
            CancellationToken.None);

        Assert.False(ok);
    }

    [Fact]
    public async Task Handle_ObjetoAusenteNoStorage_RetornaFalse()
    {
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.ExistsAsync(It.IsAny<string>(), video.ObjectKeyOriginal, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new RegistrarObjetoRecebidoCommandHandler(
            videos.Object,
            storage.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<RegistrarObjetoRecebidoCommandHandler>.Instance);

        var ok = await handler.Handle(
            new RegistrarObjetoRecebidoCommand("fiap-x-upload-originais", video.ObjectKeyOriginal),
            CancellationToken.None);

        Assert.False(ok);
        Assert.Equal(StatusVideo.AguardandoUpload, video.Status);
    }

    [Theory]
    [InlineData("user/video/original")]
    [InlineData("")]
    [InlineData("a/b/c/original")]
    public void ObjectKeyOriginalParser_Invalido_RetornaFalse(string objectName)
    {
        Assert.False(ObjectKeyOriginalParser.TryParse(objectName, out _, out _));
    }

    [Fact]
    public void ObjectKeyOriginalParser_Valido_RetornaIds()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var ok = ObjectKeyOriginalParser.TryParse($"{userId}/{videoId}/original", out var parsedUser, out var parsedVideo);

        Assert.True(ok);
        Assert.Equal(userId, parsedUser);
        Assert.Equal(videoId, parsedVideo);
    }
}
