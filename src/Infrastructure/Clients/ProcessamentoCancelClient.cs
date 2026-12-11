using System.Net;
using System.Net.Http.Json;
using Application.Abstractions.Clients;
using Application.Logging;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;
using BuildingBlocks.Http.Auth;
using BuildingBlocks.Http.Logging;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Clients;

public sealed class ProcessamentoOptions
{
    public const string SectionName = "Processamento";

    public string BaseUrl { get; set; } = string.Empty;

    public string CancelPath { get; set; } = "/system/processamento/videos/{videoId}/cancelamento";
}

public sealed class ProcessamentoCancelClient(
    HttpClient httpClient,
    IOptions<ProcessamentoOptions> options,
    IConfiguration configuration,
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
            logger.LogWarning("Processamento:BaseUrl vazio; cancelamento HTTP ignorado");
            return;
        }

        var path = options.Value.CancelPath.Replace("{videoId}", videoId.ToString("D"), StringComparison.Ordinal);
        using var request = CreateCancelRequest(path, videoId, userId, configuration["ServiceAuth:Key"]);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        using (LogEnrichment.Push(
                   userId: userId,
                   videoId: videoId,
                   eventName: ObservabilityEventNames.CancelamentoProcessamentoIndisponivel))
        {
            logger.LogWarning(
                "Cancelamento no processamento falhou com status {StatusCode}",
                (int)response.StatusCode);
        }

        throw response.StatusCode switch
        {
            HttpStatusCode.NotFound => new DomainNotFoundException(
                "Processamento não encontrado para cancelamento."),
            HttpStatusCode.Conflict => new BusinessRuleException(
                "Cancelamento recusado pelo processamento (estado incompatível)."),
            _ => new InvalidOperationException(
                $"Processamento cancel HTTP {(int)response.StatusCode}")
        };
    }

    private static HttpRequestMessage CreateCancelRequest(
        string path,
        Guid videoId,
        Guid userId,
        string? serviceKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        try
        {
            request.Content = JsonContent.Create(new { videoId, userId });
            if (!string.IsNullOrWhiteSpace(serviceKey))
            {
                request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, serviceKey);
            }

            return request;
        }
        catch
        {
            request.Dispose();
            throw;
        }
    }
}
