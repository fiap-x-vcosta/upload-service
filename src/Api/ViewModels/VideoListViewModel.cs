namespace Api.ViewModels;

public sealed record VideoListViewModel
{
    public required IReadOnlyList<VideoListItemViewModel> Items { get; init; }

    public string? NextCursor { get; init; }

    public string? PrevCursor { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    public int Limit { get; init; }
}

public sealed record VideoListItemViewModel
{
    public Guid VideoId { get; init; }

    public required string NomeOriginal { get; init; }

    public required string Status { get; init; }

    public string? Motivo { get; init; }

    public DateTime CriadoEm { get; init; }

    public double? DurationSeconds { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public long? SizeBytes { get; init; }

    public required IReadOnlyList<string> Thumbs { get; init; }
}
