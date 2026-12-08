using Application.Abstractions.Media;

namespace Infrastructure.Media;

public sealed class StubMediaInspector : IMediaInspector
{
    public Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var length = new FileInfo(filePath).Length;
        if (length < 16)
        {
            return Task.FromResult(new MediaProbeResult(false, 0, null, null, null, "Formato de vídeo não suportado."));
        }

        return Task.FromResult(new MediaProbeResult(true, 10, 300, 1280, 720, null));
    }
}
