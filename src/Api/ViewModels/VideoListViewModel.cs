namespace Api.ViewModels;

public sealed class VideoListViewModel
{
    public required IReadOnlyList<VideoListItemViewModel> Items { get; init; }

    public string? NextCursor { get; init; }
}

public sealed class VideoListItemViewModel
{
    public Guid VideoId { get; init; }

    public required string Status { get; init; }

    public string? Motivo { get; init; }

    public DateTime CriadoEm { get; init; }

    public required IReadOnlyList<ThumbViewModel> Thumbs { get; init; }
}

public sealed class ThumbViewModel
{
    public required string Tag { get; init; }

    public bool Available { get; init; }
}
