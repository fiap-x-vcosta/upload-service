using System.Net;
using Domain.Exceptions;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace UnitTests.Infrastructure;

public sealed class ProcessamentoCancelClientTests
{
    private static IConfiguration EmptyConfig() =>
        new ConfigurationBuilder().AddInMemoryCollection().Build();

    [Fact]
    public async Task SemBaseUrl_NaoLanca()
    {
        var client = new ProcessamentoCancelClient(
            new HttpClient(),
            Options.Create(new ProcessamentoOptions()),
            EmptyConfig(),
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
            EmptyConfig(),
            NullLogger<ProcessamentoCancelClient>.Instance);

        await client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.False(handler.HasServiceKey);
    }

    [Fact]
    public async Task ComServiceKey_EnviaHeader()
    {
        var handler = new StubHandler();
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ServiceAuth:Key"] = "test-key"
            })
            .Build();
        var client = new ProcessamentoCancelClient(
            http,
            Options.Create(new ProcessamentoOptions
            {
                BaseUrl = "http://localhost",
                CancelPath = "/cancel/{videoId}"
            }),
            config,
            NullLogger<ProcessamentoCancelClient>.Instance);

        await client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid());
        Assert.True(handler.HasServiceKey);
        Assert.Equal("test-key", handler.ServiceKey);
    }

    [Fact]
    public async Task Conflict_LancaBusinessRule()
    {
        var handler = new StubHandler(HttpStatusCode.Conflict);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var client = new ProcessamentoCancelClient(
            http,
            Options.Create(new ProcessamentoOptions
            {
                BaseUrl = "http://localhost",
                CancelPath = "/cancel/{videoId}"
            }),
            EmptyConfig(),
            NullLogger<ProcessamentoCancelClient>.Instance);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task NotFound_LancaDomainNotFound()
    {
        var handler = new StubHandler(HttpStatusCode.NotFound);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var client = new ProcessamentoCancelClient(
            http,
            Options.Create(new ProcessamentoOptions
            {
                BaseUrl = "http://localhost",
                CancelPath = "/cancel/{videoId}"
            }),
            EmptyConfig(),
            NullLogger<ProcessamentoCancelClient>.Instance);

        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task OutroStatus_LancaInvalidOperation()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var client = new ProcessamentoCancelClient(
            http,
            Options.Create(new ProcessamentoOptions
            {
                BaseUrl = "http://localhost",
                CancelPath = "/cancel/{videoId}"
            }),
            EmptyConfig(),
            NullLogger<ProcessamentoCancelClient>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.SolicitarCancelamentoAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    private sealed class StubHandler(HttpStatusCode statusCode = HttpStatusCode.Accepted) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }

        public bool HasServiceKey { get; private set; }

        public string? ServiceKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            HasServiceKey = request.Headers.TryGetValues("X-Service-Key", out var values);
            ServiceKey = values?.FirstOrDefault();
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent("{}")
            });
        }
    }
}
