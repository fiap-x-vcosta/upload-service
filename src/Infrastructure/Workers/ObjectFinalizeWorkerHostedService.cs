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
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscriptionId = hostingOptions.Value.FinalizeSubscriptionId;
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            logger.LogWarning("Hosting:FinalizeSubscriptionId vazio; worker de finalize desabilitado");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await foreach (var message in transport.SubscribeAsync(subscriptionId, stoppingToken))
                {
                    try
                    {
                        await ProcessMessageAsync(message, stoppingToken);
                        await transport.AcknowledgeAsync(subscriptionId, message.Id, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerFinalizeFalhou))
                        {
                            logger.LogError(ex, "Falha ao processar OBJECT_FINALIZE {MessageId}", message.Id);
                        }

                        await transport.NegativeAcknowledgeAsync(subscriptionId, message.Id, stoppingToken);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerFinalizeFalhou))
                {
                    logger.LogError(ex, "Loop de OBJECT_FINALIZE interrompido; nova tentativa em breve");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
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
