using Application.UseCases.Video.Commands.RegistrarObjetoRecebido;
using BuildingBlocks.Http.Logging;
using BuildingBlocks.Messaging;
using Infrastructure.Messaging;
using Infrastructure.Options;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;

namespace Infrastructure.Workers;

public sealed class ObjectFinalizeWorkerHostedService(
    IPubSubTransport transport,
    IServiceScopeFactory scopeFactory,
    IOptions<HostingOptions> hostingOptions,
    ILogger<ObjectFinalizeWorkerHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscriptionId = hostingOptions.Value.FinalizeSubscriptionId;
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            logger.LogWarning("Hosting:FinalizeSubscriptionId vazio; worker de finalize desabilitado");
            return;
        }

        await PubSubConsumeLoop.RunAsync(
            transport,
            subscriptionId,
            async (message, ct) =>
            {
                try
                {
                    await ProcessMessageAsync(message, ct);
                    await transport.AcknowledgeAsync(subscriptionId, message.Id, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerFinalizeFalhou))
                    {
                        logger.LogError(ex, "Falha ao processar OBJECT_FINALIZE {MessageId}", message.Id);
                    }

                    await transport.NegativeAcknowledgeAsync(subscriptionId, message.Id, ct);
                }
            },
            onLoopFaulted: ex =>
            {
                using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerFinalizeFalhou))
                {
                    logger.LogError(ex, "Loop de OBJECT_FINALIZE interrompido; nova tentativa em breve");
                }
            },
            RetryDelay,
            stoppingToken);
    }

    private async Task ProcessMessageAsync(PubSubMessage message, CancellationToken cancellationToken)
    {
        if (!GcsObjectFinalizeNotification.TryParse(message.Data, out var notification)
            || notification is null)
        {
            logger.LogWarning("Mensagem de finalize ignorada: payload inválido");
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(
            new RegistrarObjetoRecebidoCommand(notification.Bucket!, notification.Name!),
            cancellationToken);
    }
}
