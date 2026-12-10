using Api.ViewModels;
using Application.UseCases.Video.Queries.ObterVideo;

namespace Api.Presenters;

public sealed class VideoSystemPresenter
{
    public VideoSystemViewModel Present(ObterVideoResult result) =>
        new()
        {
            VideoId = result.VideoId,
            UserId = result.UserId,
            NomeOriginal = result.NomeOriginal,
            Status = result.Status.ToString(),
            MotivoFalha = result.MotivoFalha,
            DurationSeconds = result.DurationSeconds,
            Width = result.Width,
            Height = result.Height,
            SizeBytes = result.SizeBytes,
            CriadoEm = result.CriadoEm
        };
}
