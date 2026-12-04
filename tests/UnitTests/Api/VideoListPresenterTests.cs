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
        Assert.Equal("Enfileirado", result.Items[0].Status);
        Assert.Equal("cursor", result.NextCursor);
        Assert.True(result.Items[0].Thumbs[0].Available);
    }
}
