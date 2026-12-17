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
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.CreateSignedWriteUrlAsync(
                It.IsAny<string>(),
                video.ObjectKeyOriginal,
                "video/mp4",
                It.IsAny<long>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/retake");

        var handler = new RetomarUploadCommandHandler(
            videos.Object,
            storage.Object,
            Options.Create(new StorageOptions { SignedWriteUrlMinutes = 15 }),
            NullLogger<RetomarUploadCommandHandler>.Instance);

        var result = await handler.Handle(
            new RetomarUploadCommand(video.UserId, video.Id, "video/mp4"),
            CancellationToken.None);

        Assert.Equal(video.Id, result.VideoId);
        Assert.Equal("https://storage.example/retake", result.UploadUrl);
        Assert.Equal(StatusVideo.AguardandoUpload, video.Status);
    }

    [Fact]
    public async Task Handle_NaoAguardando_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);

        var handler = new RetomarUploadCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Options.Create(new StorageOptions()),
            NullLogger<RetomarUploadCommandHandler>.Instance);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new RetomarUploadCommand(video.UserId, video.Id, null), CancellationToken.None));
    }
}
