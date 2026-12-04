using System.Net.Http.Json;
using Application.Abstractions.Clients;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Clients;

public sealed class ProcessamentoOptions
{
    public const string SectionName = "Processamento";

    public string BaseUrl { get; set; } = string.Empty;

    public string CancelPath { get; set; } = "/system/processamento/videos/{videoId}/cancelamentos";
}

public sealed class ProcessamentoCancelClient(
    HttpClient httpClient,
    IOptions<ProcessamentoOptions> options,
    ILogger<ProcessamentoCancelClient> logger) : IProcessamentoCancelClient
{
    public async Task SolicitarCancelamentoAsync(
        Guid videoId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = options.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            logger.LogWarning("Processamento:BaseUrl vazio; cancelamento HTTP ignorado para {VideoId}", videoId);
            return;
        }

        var path = options.Value.CancelPath.Replace("{videoId}", videoId.ToString("D"), StringComparison.Ordinal);
        using var response = await httpClient.PostAsJsonAsync(
            path,
            new { videoId, userId },
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
