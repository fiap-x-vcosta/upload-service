using Application.Abstractions.Persistence;
using Application.UseCases.Video.Queries.ListarVideos;
using Domain.Entities;
using Domain.Enums;
using Moq;

namespace UnitTests.Application;

public sealed class ListarVideosQueryHandlerTests
{
    [Fact]
    public async Task Handle_Enfileirado_RetornaUrlsDasThumbs()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var repo = new Mock<IVideoRepository>();
        repo.Setup(r => r.ListByOwnerAsync(video.UserId, 20, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Video> { video }, null));

        var handler = new ListarVideosQueryHandler(repo.Object);
        var result = await handler.Handle(new ListarVideosQuery(video.UserId, 20, null), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("video.mp4", result.Items[0].NomeOriginal);
        Assert.Equal(StatusVideo.Enfileirado, result.Items[0].Status);
        Assert.Equal(10, result.Items[0].DurationSeconds);
        Assert.Equal(1280, result.Items[0].Width);
        Assert.Equal(720, result.Items[0].Height);
        Assert.Equal(1024, result.Items[0].SizeBytes);
        Assert.Equal(5, result.Items[0].Thumbs.Count);
        Assert.Equal($"/upload/videos/{video.Id}/thumbs/0", result.Items[0].Thumbs[0]);
        Assert.Equal($"/upload/videos/{video.Id}/thumbs/4", result.Items[0].Thumbs[4]);
    }

    [Fact]
    public async Task Handle_EmTriagem_ThumbsVazio()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        var repo = new Mock<IVideoRepository>();
        repo.Setup(r => r.ListByOwnerAsync(video.UserId, 20, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Video> { video }, null));

        var handler = new ListarVideosQueryHandler(repo.Object);
        var result = await handler.Handle(new ListarVideosQuery(video.UserId, 20, null), CancellationToken.None);

        Assert.Empty(result.Items[0].Thumbs);
    }
}
