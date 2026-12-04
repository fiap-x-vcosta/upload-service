using System.Diagnostics;
using System.Globalization;
using Application.Abstractions.Media;

namespace Infrastructure.Media;

public sealed class FfmpegThumbGenerator : IThumbGenerator
{
    public async Task<byte[]> ExtractJpegAsync(
        string sourcePath,
        double seekSeconds,
        CancellationToken cancellationToken = default)
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"thumb-{Guid.NewGuid():N}.jpg");
        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "/usr/bin/ffmpeg",
                ArgumentList =
                {
                    "-y",
                    "-ss", seekSeconds.ToString("0.###", CultureInfo.InvariantCulture),
                    "-i", sourcePath,
                    "-frames:v", "1",
                    "-q:v", "2",
                    outputPath
                },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            using var process = Process.Start(start)
                ?? throw new InvalidOperationException("Não foi possível iniciar ffmpeg.");

            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0 || !File.Exists(outputPath))
            {
                throw new InvalidOperationException("Falha ao extrair thumb com ffmpeg.");
            }

            return await File.ReadAllBytesAsync(outputPath, cancellationToken);
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }
}
