using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Application.Abstractions.Media;

namespace Infrastructure.Media;

public sealed class FfprobeMediaInspector : IMediaInspector
{
    public async Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var start = new ProcessStartInfo
        {
            FileName = "/usr/bin/ffprobe",
            ArgumentList =
            {
                "-v", "quiet",
                "-print_format", "json",
                "-show_format",
                "-show_streams",
                filePath
            },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Não foi possível iniciar ffprobe.");

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return new MediaProbeResult(false, 0, "Formato de vídeo não suportado.");
        }

        using var doc = JsonDocument.Parse(stdout);
        if (!doc.RootElement.TryGetProperty("streams", out var streams)
            || streams.ValueKind != JsonValueKind.Array
            || !streams.EnumerateArray().Any(s =>
                s.TryGetProperty("codec_type", out var type)
                && type.GetString() == "video"))
        {
            return new MediaProbeResult(false, 0, "Formato de vídeo não suportado.");
        }

        var duration = 0d;
        if (doc.RootElement.TryGetProperty("format", out var format)
            && format.TryGetProperty("duration", out var durationEl)
            && double.TryParse(
                durationEl.GetString(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            duration = parsed;
        }

        return new MediaProbeResult(true, duration, null);
    }
}
