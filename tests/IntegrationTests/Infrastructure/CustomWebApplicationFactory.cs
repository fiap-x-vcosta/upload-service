using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace IntegrationTests.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres;

    public CustomWebApplicationFactory()
    {
        EnsureDockerHost();
        _postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("upload_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        var connectionString = _postgres.GetConnectionString() + ";Maximum Pool Size=15";
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", connectionString);
        Environment.SetEnvironmentVariable("Jwt__DefaultScheme", "Usuario");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Issuer", "autenticacao-service");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Audience", "fiap-x");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__RequireHttpsMetadata", "false");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__PublicKeyPem", TestJwt.PublicKeyPem);
        Environment.SetEnvironmentVariable("ServiceAuth__Key", "integration-service-auth-key");
        Environment.SetEnvironmentVariable("Storage__UseInMemory", "true");
        Environment.SetEnvironmentVariable("PubSub__UseInMemory", "true");
        Environment.SetEnvironmentVariable("Hosting__RunWorkers", "false");
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    private static void EnsureDockerHost()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOCKER_HOST")))
        {
            return;
        }

        if (File.Exists("/var/run/docker.sock"))
        {
            Environment.SetEnvironmentVariable("DOCKER_HOST", "unix:///var/run/docker.sock");
        }
    }
}

[CollectionDefinition(nameof(IntegrationFixture))]
public sealed class IntegrationFixture : ICollectionFixture<CustomWebApplicationFactory>;
