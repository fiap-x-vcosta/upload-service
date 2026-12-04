using Api.Presenters;
using Application.UseCases.Video.Queries.ListarVideos;
using Domain.Enums;

namespace UnitTests.Api;

public sealed class VideoListPresenterTests
{
    [Fact]
    public void Present_MapeiaCampos()
    {
        var videoId = Guid.NewGuid();
        var presenter = new VideoListPresenter();
        var result = presenter.Present(new ListarVideosResult(
            [
                new VideoListItem(
                    videoId,
                    StatusVideo.Enfileirado,
                    null,
                    DateTime.UtcNow,
                    [$"/upload/videos/{videoId}/thumbs/0"])
            ],
            "cursor"));

        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.Equal(videoId, item.VideoId);
        Assert.Equal("Enfileirado", item.Status);
        Assert.Null(item.Motivo);
        Assert.True(item.CriadoEm <= DateTime.UtcNow);
        Assert.Equal("cursor", result.NextCursor);
        Assert.Equal($"/upload/videos/{videoId}/thumbs/0", item.Thumbs[0]);
    }
}
