using Application.UseCases.Video.Queries.ListarVideos;
using Api.ViewModels;

namespace Api.Presenters;

public sealed class VideoListPresenter
{
    public VideoListViewModel Present(ListarVideosResult result) =>
        new()
        {
            Items = result.Items.Select(i => new VideoListItemViewModel
            {
                VideoId = i.VideoId,
                NomeOriginal = i.NomeOriginal,
                Status = i.Status.ToString(),
                Motivo = i.MotivoFalha,
                CriadoEm = i.CriadoEm,
                DurationSeconds = i.DurationSeconds,
                Width = i.Width,
                Height = i.Height,
                SizeBytes = i.SizeBytes,
                Thumbs = i.Thumbs
            }).ToArray(),
            NextCursor = result.NextCursor,
            PrevCursor = result.PrevCursor,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            Limit = result.Limit
        };
}
