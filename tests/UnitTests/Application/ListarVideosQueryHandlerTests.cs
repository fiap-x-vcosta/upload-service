using Application.Abstractions.Persistence;
using Application.UseCases.Video.Queries.ListarVideos;
using Domain.Entities;
using Domain.Enums;
using Moq;

namespace UnitTests.Application;

public sealed class ListarVideosQueryHandlerTests
{
    [Fact]
    public async Task Handle_MapeiaThumbsDisponiveis()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado();
        var repo = new Mock<IVideoRepository>();
        repo.Setup(r => r.ListByOwnerAsync(video.UserId, 20, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Video> { video }, (string?)null));

        var handler = new ListarVideosQueryHandler(repo.Object);
        var result = await handler.Handle(new ListarVideosQuery(video.UserId, 20, null), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(StatusVideo.Enfileirado, result.Items[0].Status);
        Assert.Equal(5, result.Items[0].Thumbs.Count);
        Assert.All(result.Items[0].Thumbs, t => Assert.True(t.Available));
    }
}
