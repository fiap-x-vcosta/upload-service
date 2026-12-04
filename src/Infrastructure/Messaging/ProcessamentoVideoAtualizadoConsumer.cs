using Application.UseCases.Video.Commands.AplicarProcessamentoAtualizado;
using BuildingBlocks.Events;
using BuildingBlocks.Messaging;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public sealed class ProcessamentoVideoAtualizadoConsumer(IServiceScopeFactory scopeFactory)
    : IIntegrationEventConsumer<ProcessamentoVideoAtualizadoData>
{
    public string EventType => EventTypes.ProcessamentoVideoAtualizado;

    public async Task HandleAsync(
        EventEnvelope<ProcessamentoVideoAtualizadoData> envelope,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var status = envelope.Data.Status.ToString();
        await mediator.Send(
            new AplicarProcessamentoAtualizadoCommand(
                envelope.EventId,
                envelope.Data.VideoId,
                envelope.Data.UserId,
                status,
                envelope.Data.Motivo),
            cancellationToken);
    }
}
