using Application.UseCases.Video.Commands.LimparSessoesUploadExpiradas;
using BuildingBlocks.Http.Logging;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;

namespace Infrastructure.Workers;

public sealed class LimpezaAguardandoUploadWorkerHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<LimpezaAguardandoUploadWorkerHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new LimparSessoesUploadExpiradasCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                using (LogEnrichment.Push(eventName: ObservabilityEventNames.SessaoUploadExpirada))
                {
                    logger.LogError(ex, "Falha na limpeza de sessões de upload expiradas");
                }
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
