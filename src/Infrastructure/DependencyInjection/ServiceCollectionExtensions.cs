using Application.Abstractions.Clients;
using Application.Abstractions.Media;
using Application.Abstractions.Messaging;
using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using BuildingBlocks.Events;
using BuildingBlocks.Http.Correlation;
using BuildingBlocks.Messaging;
using Infrastructure.Clients;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Infrastructure.Media;
using Infrastructure.Messaging;
using Infrastructure.Options;
using Infrastructure.Storage;
using Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<MediaOptions>(configuration.GetSection(MediaOptions.SectionName));
        services.Configure<ProcessamentoOptions>(configuration.GetSection(ProcessamentoOptions.SectionName));
        services.Configure<HostingOptions>(configuration.GetSection(HostingOptions.SectionName));

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IInboxRepository, InboxRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IUploadEventFactory, UploadEventFactory>();
        services.AddSingleton(TimeProvider.System);

        var isTesting = string.Equals(
            configuration["ASPNETCORE_ENVIRONMENT"],
            "Testing",
            StringComparison.OrdinalIgnoreCase);

        var useInMemoryStorage = configuration.GetValue("Storage:UseInMemory", false) || isTesting;
        var useStubMedia = configuration.GetValue("Media:UseStub", false) || useInMemoryStorage;

        if (useInMemoryStorage)
        {
            services.AddSingleton<IObjectStorage, InMemoryObjectStorage>();
        }
        else
        {
            services.AddSingleton<IObjectStorage, GcsObjectStorage>();
        }

        if (useStubMedia)
        {
            services.AddSingleton<IMediaInspector, StubMediaInspector>();
            services.AddSingleton<IThumbGenerator, StubThumbGenerator>();
        }
        else
        {
            services.AddSingleton<IMediaInspector, FfprobeMediaInspector>();
            services.AddSingleton<IThumbGenerator, FfmpegThumbGenerator>();
        }

        services.AddHttpClient<IProcessamentoCancelClient, ProcessamentoCancelClient>((_, client) =>
        {
            var options = configuration.GetSection(ProcessamentoOptions.SectionName).Get<ProcessamentoOptions>()
                ?? new ProcessamentoOptions();
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl);
            }
        }).AddCorrelationIdPropagation();

        var assinatura = configuration.GetSection(AssinaturaOptions.SectionName).Get<AssinaturaOptions>()
            ?? new AssinaturaOptions();
        var assinaturaTimeoutSeconds = assinatura.TimeoutSeconds <= 0
            ? AssinaturaOptions.DefaultTimeoutSeconds
            : assinatura.TimeoutSeconds;
        services.AddHttpClient<IAssinaturaClient, AssinaturaClient>(client =>
        {
            if (!string.IsNullOrWhiteSpace(assinatura.BaseUrl))
            {
                client.BaseAddress = new Uri(assinatura.BaseUrl);
            }

            client.Timeout = TimeSpan.FromSeconds(assinaturaTimeoutSeconds);
        }).AddCorrelationIdPropagation();

        var useInMemoryPubSub = configuration.GetValue("PubSub:UseInMemory", false)
            || string.Equals(
                configuration["ASPNETCORE_ENVIRONMENT"],
                "Testing",
                StringComparison.OrdinalIgnoreCase);

        services.AddBuildingBlocksMessaging(options =>
        {
            options.ProjectId = configuration["PubSub:ProjectId"] ?? "fiap-x-vcosta";
        });

        if (useInMemoryPubSub)
        {
            services.RemoveAll<IPubSubTransport>();
            services.AddSingleton<InMemoryPubSubTransport>();
            services.AddSingleton<IPubSubTransport>(sp =>
            {
                var memory = sp.GetRequiredService<InMemoryPubSubTransport>();
                var subscriptionId = configuration["Hosting:ProcessamentoSubscriptionId"]
                    ?? "upload-processamento-video-atualizado";
                memory.BindSubscription(TopicIds.ProcessamentoVideoAtualizado, subscriptionId);
                var finalizeSubscriptionId = configuration["Hosting:FinalizeSubscriptionId"]
                    ?? "upload-originais-object-finalize";
                memory.BindSubscription("upload-originais-object-finalize", finalizeSubscriptionId);
                return memory;
            });
        }

        var runWorkers = configuration.GetValue("Hosting:RunWorkers", true);
        if (runWorkers)
        {
            services.AddHostedService<TriagemWorkerHostedService>();
            services.AddHostedService<OutboxRelayHostedService>();
            services.AddHostedService<ObjectFinalizeWorkerHostedService>();
            services.AddHostedService<LimpezaAguardandoUploadWorkerHostedService>();
            var subscriptionId = configuration["Hosting:ProcessamentoSubscriptionId"]
                ?? "upload-processamento-video-atualizado";
            services.AddEventSubscriptionWorker<ProcessamentoVideoAtualizadoData, ProcessamentoVideoAtualizadoConsumer>(
                subscriptionId);
        }

        return services;
    }
}
