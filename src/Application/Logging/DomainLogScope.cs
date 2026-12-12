using Microsoft.Extensions.Logging;

namespace Application.Logging;

internal static class DomainLogScope
{
    public static IDisposable Begin(
        ILogger logger,
        string eventName,
        Guid? userId = null,
        Guid? videoId = null,
        double? duracaoSegundos = null,
        double? razaoPorDuracaoVideo = null,
        double? segundosPorMb = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        var state = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["eventName"] = eventName
        };

        if (userId is { } uid)
        {
            state["userId"] = uid;
        }

        if (videoId is { } vid)
        {
            state["videoId"] = vid;
        }

        if (duracaoSegundos is { } duracao)
        {
            state["duracaoSegundos"] = duracao;
        }

        if (razaoPorDuracaoVideo is { } razao)
        {
            state["razaoPorDuracaoVideo"] = razao;
        }

        if (segundosPorMb is { } porMb)
        {
            state["segundosPorMb"] = porMb;
        }

        return logger.BeginScope(state) ?? NullScope.Instance;
    }

    private sealed class NullScope : IDisposable
    {
        public static NullScope Instance { get; } = new();

        public void Dispose()
        {
        }
    }
}
