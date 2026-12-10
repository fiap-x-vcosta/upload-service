using Api.Presenters;
using Application.UseCases.Video.Queries.ObterVideo;
using Domain.Enums;

namespace UnitTests.Api;

public sealed class VideoSystemPresenterTests
{
    [Fact]
    public void Present_MapeiaCampos()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var criadoEm = DateTime.UtcNow;
        var presenter = new VideoSystemPresenter();

        var result = presenter.Present(new ObterVideoResult(
            videoId,
            userId,
            "ferias.mp4",
            StatusVideo.Falha,
            "motivo",
            12.5,
            1920,
            1080,
            2048,
            criadoEm));

        Assert.Equal(videoId, result.VideoId);
        Assert.Equal(userId, result.UserId);
        Assert.Equal("ferias.mp4", result.NomeOriginal);
        Assert.Equal("Falha", result.Status);
        Assert.Equal("motivo", result.MotivoFalha);
        Assert.Equal(12.5, result.DurationSeconds);
        Assert.Equal(1920, result.Width);
        Assert.Equal(1080, result.Height);
        Assert.Equal(2048, result.SizeBytes);
        Assert.Equal(criadoEm, result.CriadoEm);
    }
}
