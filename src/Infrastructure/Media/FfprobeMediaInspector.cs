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
            return new MediaProbeResult(false, 0, null, null, null, "Formato de vídeo não suportado.");
        }

        using var doc = JsonDocument.Parse(stdout);
        if (!doc.RootElement.TryGetProperty("streams", out var streams)
            || streams.ValueKind != JsonValueKind.Array)
        {
            return new MediaProbeResult(false, 0, null, null, null, "Formato de vídeo não suportado.");
        }

        JsonElement? videoStream = null;
        foreach (var stream in streams.EnumerateArray())
        {
            if (stream.TryGetProperty("codec_type", out var type)
                && type.GetString() == "video")
            {
                videoStream = stream;
                break;
            }
        }

        if (videoStream is null)
        {
            return new MediaProbeResult(false, 0, null, null, null, "Formato de vídeo não suportado.");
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

        var totalFrames = ResolveTotalFrames(videoStream.Value, duration);
        var width = ReadPositiveInt(videoStream.Value, "width");
        var height = ReadPositiveInt(videoStream.Value, "height");
        return new MediaProbeResult(true, duration, totalFrames, width, height, null);
    }

    private static int? ReadPositiveInt(JsonElement stream, string propertyName)
    {
        if (!stream.TryGetProperty(propertyName, out var el))
        {
            return null;
        }

        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var n) && n > 0)
        {
            return n;
        }

        if (el.ValueKind == JsonValueKind.String
            && int.TryParse(el.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            && parsed > 0)
        {
            return parsed;
        }

        return null;
    }

    private static int? ResolveTotalFrames(JsonElement videoStream, double durationSeconds)
    {
        if (videoStream.TryGetProperty("nb_frames", out var nbFramesEl))
        {
            var raw = nbFramesEl.GetString();
            if (!string.IsNullOrWhiteSpace(raw)
                && !string.Equals(raw, "N/A", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nb)
                && nb > 0)
            {
                return nb;
            }
        }

        var rate = ParseFrameRate(videoStream, "avg_frame_rate")
            ?? ParseFrameRate(videoStream, "r_frame_rate");
        if (rate is > 0 && durationSeconds > 0)
        {
            var estimated = (int)Math.Round(durationSeconds * rate.Value, MidpointRounding.AwayFromZero);
            return estimated > 0 ? estimated : null;
        }

        return null;
    }

    private static double? ParseFrameRate(JsonElement stream, string propertyName)
    {
        if (!stream.TryGetProperty(propertyName, out var rateEl))
        {
            return null;
        }

        var raw = rateEl.GetString();
        if (string.IsNullOrWhiteSpace(raw) || raw == "0/0")
        {
            return null;
        }

        var parts = raw.Split('/', 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2
            && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var num)
            && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var den)
            && den != 0)
        {
            return num / den;
        }

        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var flat) && flat > 0)
        {
            return flat;
        }

        return null;
    }
}
