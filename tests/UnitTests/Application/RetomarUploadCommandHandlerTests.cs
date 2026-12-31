using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.RetomarUpload;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class RetomarUploadCommandHandlerTests
{
    [Fact]
    public async Task Handle_AguardandoUpload_DevolveNovaUrl()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.CreateSignedWriteUrlAsync(
                It.IsAny<string>(),
                video.ObjectKeyOriginal,
                "video/mp4",
                4096,
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/retake");

        var uow = new Mock<IUnitOfWork>();
        uow.ComTransacao();
        var handler = new RetomarUploadCommandHandler(
            videos.Object,
            storage.Object,
            uow.Object,
            CotaUploadFactory.Criar(videos.Object),
            Options.Create(new StorageOptions { SignedWriteUrlMinutes = 15 }),
            NullLogger<RetomarUploadCommandHandler>.Instance);

        var result = await handler.Handle(
            new RetomarUploadCommand(video.UserId, video.Id, "video/mp4", 4096),
            CancellationToken.None);

        Assert.Equal(video.Id, result.VideoId);
        Assert.Equal("https://storage.example/retake", result.UploadUrl);
        Assert.Equal(StatusVideo.AguardandoUpload, video.Status);
        Assert.Equal(4096, video.TamanhoDeclaradoBytes);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NaoAguardando_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);

        var handler = new RetomarUploadCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            CotaUploadFactory.Criar(videos.Object),
            Options.Create(new StorageOptions()),
            NullLogger<RetomarUploadCommandHandler>.Instance);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new RetomarUploadCommand(video.UserId, video.Id, null, 4096), CancellationToken.None));
    }
}
