namespace Application.Abstractions.Media;

public interface IThumbGenerator
{
    Task<byte[]> ExtractJpegAsync(
        string sourcePath,
        double seekSeconds,
        CancellationToken cancellationToken = default);
}
