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
                Status = i.Status.ToString(),
                Motivo = i.MotivoFalha,
                CriadoEm = i.CriadoEm,
                Thumbs = i.Thumbs.Select(t => new ThumbViewModel
                {
                    Tag = t.Tag,
                    Available = t.Available
                }).ToArray()
            }).ToArray(),
            NextCursor = result.NextCursor
        };
}
