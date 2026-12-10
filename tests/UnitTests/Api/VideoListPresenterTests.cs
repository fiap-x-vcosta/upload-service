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
                    "sample.mp4",
                    StatusVideo.Enfileirado,
                    null,
                    DateTime.UtcNow,
                    12.5,
                    1920,
                    1080,
                    2048,
                    [$"/upload/videos/{videoId}/thumbs/0"])
            ],
            "cursor"));

        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.Equal(videoId, item.VideoId);
        Assert.Equal("sample.mp4", item.NomeOriginal);
        Assert.Equal("Enfileirado", item.Status);
        Assert.Null(item.Motivo);
        Assert.Equal(12.5, item.DurationSeconds);
        Assert.Equal(1920, item.Width);
        Assert.Equal(1080, item.Height);
        Assert.Equal(2048, item.SizeBytes);
        Assert.True(item.CriadoEm <= DateTime.UtcNow);
        Assert.Equal("cursor", result.NextCursor);
        Assert.Equal($"/upload/videos/{videoId}/thumbs/0", item.Thumbs[0]);
    }
}
