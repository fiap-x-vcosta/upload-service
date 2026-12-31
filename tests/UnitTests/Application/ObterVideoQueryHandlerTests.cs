using Application.Abstractions.Persistence;
using Application.UseCases.Video.Queries.ObterVideo;
using Domain.Entities;
using Domain.Enums;
using Moq;

namespace UnitTests.Application;

public sealed class ObterVideoQueryHandlerTests
{
    [Fact]
    public async Task Handle_VideoExistente_RetornaDados()
    {
        var video = Video.Criar(Guid.NewGuid(), "ferias.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var repo = new Mock<IVideoRepository>();
        repo.Setup(r => r.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var handler = new ObterVideoQueryHandler(repo.Object);

        var result = await handler.Handle(new ObterVideoQuery(video.Id), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(video.Id, result.VideoId);
        Assert.Equal(video.UserId, result.UserId);
        Assert.Equal("ferias.mp4", result.NomeOriginal);
        Assert.Equal(StatusVideo.Enfileirado, result.Status);
        Assert.Null(result.MotivoFalha);
        Assert.Equal(10, result.DurationSeconds);
        Assert.Equal(1280, result.Width);
        Assert.Equal(720, result.Height);
        Assert.Equal(1024, result.SizeBytes);
        Assert.Equal(video.CriadoEm, result.CriadoEm);
    }

    [Fact]
    public async Task Handle_VideoInexistente_RetornaNulo()
    {
        var repo = new Mock<IVideoRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Video?)null);
        var handler = new ObterVideoQueryHandler(repo.Object);

        var result = await handler.Handle(new ObterVideoQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(result);
    }
}
