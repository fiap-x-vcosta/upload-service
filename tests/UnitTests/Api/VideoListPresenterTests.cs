using Api.Presenters;
using Application.UseCases.Video.Queries.ListarVideos;
using Domain.Enums;

namespace UnitTests.Api;

public sealed class VideoListPresenterTests
{
    [Fact]
    public void Present_MapeiaCampos()
    {
        var presenter = new VideoListPresenter();
        var result = presenter.Present(new ListarVideosResult(
            [
                new VideoListItem(
                    Guid.NewGuid(),
                    StatusVideo.Enfileirado,
                    null,
                    DateTime.UtcNow,
                    [new ThumbListItem("1s", true)])
            ],
            "cursor"));

        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.NotEqual(Guid.Empty, item.VideoId);
        Assert.Equal("Enfileirado", item.Status);
        Assert.Null(item.Motivo);
        Assert.True(item.CriadoEm <= DateTime.UtcNow);
        Assert.Equal("cursor", result.NextCursor);
        Assert.Equal("1s", item.Thumbs[0].Tag);
        Assert.True(item.Thumbs[0].Available);
    }
}
