using System.Net;
using System.Text;
using Domain.Exceptions;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Infrastructure;

public sealed class AssinaturaClientTests
{
    private const string Limites =
        """{"userId":"6f1c2f0e-0000-4000-8000-000000000001","plano":"minimo","maxUploadMbMes":2048,"maxVideoMb":500}""";

    [Theory]
    [InlineData("service-key")]
    [InlineData(null)]
    public async Task ObterLimites_Sucesso(string? serviceKey)
    {
        var userId = Guid.NewGuid();
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, Limites));

        var limites = await CriarClient(handler, serviceKey).ObterLimitesAsync(userId);

        Assert.Equal(2048, limites.MaxUploadMbMes);
        Assert.Equal(500, limites.MaxVideoMb);
        Assert.Equal($"/system/assinatura/limites/{userId:D}", handler.Path);
        Assert.Equal(serviceKey, handler.ServiceKey);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "{}")]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    [InlineData(HttpStatusCode.OK, """{"maxUploadMbMes":2048}""")]
    public async Task ObterLimites_RespostaInutilizavel_Lanca(HttpStatusCode statusCode, string body)
    {
        var client = CriarClient(new StubHandler(_ => Json(statusCode, body)));

        await Assert.ThrowsAsync<AssinaturaUnavailableException>(() => client.ObterLimitesAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ObterLimites_FalhaDeTransporteOuTimeout_Lanca()
    {
        var rede = CriarClient(new StubHandler(_ => throw new HttpRequestException("down")));
        var timeout = CriarClient(new StubHandler(_ => throw new TaskCanceledException("timeout")));

        await Assert.ThrowsAsync<AssinaturaUnavailableException>(() => rede.ObterLimitesAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<AssinaturaUnavailableException>(() => timeout.ObterLimitesAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ObterLimites_CanceladoPeloCaller_Propaga()
    {
        var client = CriarClient(new StubHandler(_ => Json(HttpStatusCode.OK, Limites)));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.ObterLimitesAsync(Guid.NewGuid(), cts.Token));
    }

    private static AssinaturaClient CriarClient(StubHandler handler, string? serviceKey = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = serviceKey })
            .Build();
        return new AssinaturaClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://assinatura.test") },
            configuration,
            NullLogger<AssinaturaClient>.Instance);
    }

    private static HttpResponseMessage Json(HttpStatusCode statusCode, string body) =>
        new(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public string? Path { get; private set; }

        public string? ServiceKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Path = request.RequestUri?.PathAndQuery;
            ServiceKey = request.Headers.TryGetValues("X-Service-Key", out var values)
                ? values.Single()
                : null;
            return Task.FromResult(responder(request));
        }
    }
}
