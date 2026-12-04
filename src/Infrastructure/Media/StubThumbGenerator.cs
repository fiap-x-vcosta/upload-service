using Application.Abstractions.Media;

namespace Infrastructure.Media;

public sealed class StubThumbGenerator : IThumbGenerator
{
    private static readonly byte[] MinimalJpeg =
    [
        0xFF, 0xD8, 0xFF, 0xD9
    ];

    public Task<byte[]> ExtractJpegAsync(
        string sourcePath,
        double seekSeconds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(MinimalJpeg);
}
