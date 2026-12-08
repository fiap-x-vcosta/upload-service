namespace Application.Abstractions.Media;

public sealed record MediaProbeResult(
    bool Decodable,
    double DurationSeconds,
    int? TotalFrames,
    int? Width,
    int? Height,
    string? Motivo);

public interface IMediaInspector
{
    Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default);
}
