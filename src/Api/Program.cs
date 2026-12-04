using Api.Extensions;
using BuildingBlocks.Http.Logging;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    if (builder.Environment.IsDevelopment())
    {
        TryLoadLocalJwtPublicKey(builder);
    }

    builder.Host.UseSerilog(DatadogLogging.Configure);
    builder.Services.AddApiServices(builder.Configuration);
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.CustomSchemaIds(type => type.FullName?.Replace("+", ".", StringComparison.Ordinal) ?? type.Name);
    });

    var app = builder.Build();
    app.UseApiConfiguration();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    app.MapGet("/upload/health", async (AppDbContext appDbContext) =>
    {
        var isDbOk = await appDbContext.Database.CanConnectAsync();
        return isDbOk ? Results.Text("OK") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    });

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Aplicação encerrada inesperadamente");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

static void TryLoadLocalJwtPublicKey(WebApplicationBuilder webApplicationBuilder)
{
    var publicKeyPath = Path.GetFullPath(
        Path.Combine(webApplicationBuilder.Environment.ContentRootPath, "..", "..", ".local", "jwt", "public.pem"));
    if (!File.Exists(publicKeyPath))
    {
        var authPublic = Path.GetFullPath(
            Path.Combine(
                webApplicationBuilder.Environment.ContentRootPath,
                "..",
                "..",
                "..",
                "autenticacao-service",
                ".local",
                "jwt",
                "public.pem"));
        if (!File.Exists(authPublic))
        {
            return;
        }

        publicKeyPath = authPublic;
    }

    var publicPem = File.ReadAllText(publicKeyPath);
    webApplicationBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Jwt:Schemes:Usuario:PublicKeyPem"] = publicPem
    });
}

public partial class Program;
