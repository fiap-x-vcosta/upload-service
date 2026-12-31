using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.Clients;
using BuildingBlocks.Http.Auth;
using BuildingBlocks.Http.Logging;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;

namespace Infrastructure.Clients;

public sealed class AssinaturaClient(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<AssinaturaClient> logger) : IAssinaturaClient
{
    public async Task<LimitesPlano> ObterLimitesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/system/assinatura/limites/{userId:D}");
            var serviceKey = configuration["ServiceAuth:Key"];
            if (!string.IsNullOrWhiteSpace(serviceKey))
            {
                request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, serviceKey);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var limites = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

            return new LimitesPlano(
                limites.GetProperty("maxUploadMbMes").GetInt32(),
                limites.GetProperty("maxVideoMb").GetInt32());
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            using (LogEnrichment.Push(
                       userId: userId,
                       eventName: ObservabilityEventNames.LimitesPlanoIndisponiveis))
            {
                logger.LogWarning(ex, "Consulta de limites do plano falhou");
            }

            throw new AssinaturaUnavailableException();
        }
    }
}
