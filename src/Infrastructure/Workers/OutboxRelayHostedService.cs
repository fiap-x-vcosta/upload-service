using Application.Abstractions.Persistence;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;
using BuildingBlocks.Events;
using BuildingBlocks.Http.Logging;
using BuildingBlocks.Messaging;
using BuildingBlocks.Tracing;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Workers;

public sealed class OutboxRelayHostedService(
    IServiceScopeFactory scopeFactory,
    IPubSubTransport transport,
    IMessageTracePropagator tracePropagator,
    ILogger<OutboxRelayHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerOutboxFalhou))
                {
                    logger.LogError(ex, "Falha ao publicar mensagens pendentes da outbox");
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task PublishBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var unpublished = await outbox.ListUnpublishedAsync(20, cancellationToken);
            foreach (var message in unpublished)
            {
                await PublishAsync(message, unitOfWork, cancellationToken);
            }
        }
        finally
        {
            await transaction.CommitAsync(CancellationToken.None);
        }
    }

    private async Task PublishAsync(
        OutboxMessage message,
        IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [PubSubAttributeNames.EventType] = message.Type
        };

        var envelope = EventJson.Deserialize<UploadVideoAtualizadoData>(message.Payload);
        if (envelope is not null)
        {
            attributes[PubSubAttributeNames.CorrelationId] = envelope.CorrelationId;
            PubSubFilterAttributesCopy(envelope.Data, attributes);
        }

        tracePropagator.Inject(attributes, TopicIds.UploadVideoAtualizado);
        await transport.PublishAsync(
            TopicIds.UploadVideoAtualizado,
            message.Payload,
            attributes,
            cancellationToken);

        message.MarkPublished(DateTimeOffset.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void PubSubFilterAttributesCopy(
        UploadVideoAtualizadoData data,
        IDictionary<string, string> attributes)
    {
        attributes["etapa"] = JsonCamel(data.Etapa);
        attributes["resultado"] = JsonCamel(data.Resultado);
    }

    private static string JsonCamel<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var name = value.ToString();
        return string.IsNullOrEmpty(name)
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];
    }
}
