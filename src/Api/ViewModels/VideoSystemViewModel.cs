namespace Api.ViewModels;

public sealed record VideoSystemViewModel
{
    public Guid VideoId { get; init; }

    public Guid UserId { get; init; }

    public required string NomeOriginal { get; init; }

    public required string Status { get; init; }

    public string? MotivoFalha { get; init; }

    public double? DurationSeconds { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public long? SizeBytes { get; init; }

    public DateTime CriadoEm { get; init; }
}
