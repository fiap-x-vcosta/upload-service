using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.LimparSessoesUploadExpiradas;
using Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class LimparSessoesUploadExpiradasCommandHandlerTests
{
    [Fact]
    public async Task Handle_SemExpiradas_RetornaZero()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.ListExpiredAguardandoUploadAsync(
                It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Video>());

        var handler = new LimparSessoesUploadExpiradasCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions { AguardandoUploadTtlMinutes = 30 }),
            NullLogger<LimparSessoesUploadExpiradasCommandHandler>.Instance);

        var removed = await handler.Handle(new LimparSessoesUploadExpiradasCommand(), CancellationToken.None);

        Assert.Equal(0, removed);
    }

    [Fact]
    public async Task Handle_RemoveExpiradasEObjeto()
    {
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.ListExpiredAguardandoUploadAsync(
                It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { video });
        var storage = new Mock<IObjectStorage>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new LimparSessoesUploadExpiradasCommandHandler(
            videos.Object,
            storage.Object,
            uow.Object,
            Options.Create(new StorageOptions()),
            NullLogger<LimparSessoesUploadExpiradasCommandHandler>.Instance);

        var removed = await handler.Handle(new LimparSessoesUploadExpiradasCommand(), CancellationToken.None);

        Assert.Equal(1, removed);
        storage.Verify(s => s.DeleteAsync(
            "fiap-x-upload-originais",
            video.ObjectKeyOriginal,
            It.IsAny<CancellationToken>()), Times.Once);
        videos.Verify(v => v.Remove(video), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
