namespace Application.Abstractions.Media;

public sealed record MediaProbeResult(
    bool Decodable,
    double DurationSeconds,
    int? TotalFrames,
    string? Motivo);

public interface IMediaInspector
{
    Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default);
}
