using System.Net;
using Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace UnitTests.Infrastructure;

public sealed class ProcessamentoCancelClientTests
{
    [Fact]
    public async Task SemBaseUrl_NaoLanca()
    {
        var client = new ProcessamentoCancelClient(
            new HttpClient(),
            Options.Create(new ProcessamentoOptions()),
            NullLogger<ProcessamentoCancelClient>.Instance);

        var exception = await Record.ExceptionAsync(() =>
            client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid()));
        Assert.Null(exception);
    }

    [Fact]
    public async Task ComBaseUrl_Posta()
    {
        var handler = new StubHandler();
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var client = new ProcessamentoCancelClient(
            http,
            Options.Create(new ProcessamentoOptions
            {
                BaseUrl = "http://localhost",
                CancelPath = "/cancel/{videoId}"
            }),
            NullLogger<ProcessamentoCancelClient>.Instance);

        await client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(HttpMethod.Post, handler.Method);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted));
        }
    }
}
