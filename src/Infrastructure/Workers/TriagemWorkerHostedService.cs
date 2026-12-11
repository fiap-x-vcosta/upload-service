using Application.Abstractions.Persistence;
using Application.Logging;
using ObservabilityEventNames = Application.Logging.ObservabilityEventNames;
using Application.UseCases.Video.Commands.ProcessarTriagem;
using BuildingBlocks.Http.Logging;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Workers;

public sealed class TriagemWorkerHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<TriagemWorkerHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var claimed = await ClaimAndProcessAsync(stoppingToken);
                if (!claimed)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                using (LogEnrichment.Push(eventName: ObservabilityEventNames.WorkerTriagemFalhou))
                {
                    logger.LogError(ex, "Falha ao processar triagem de vídeo");
                }
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> ClaimAndProcessAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var videos = scope.ServiceProvider.GetRequiredService<IVideoRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var video = await videos.ClaimNextEmTriagemAsync(cancellationToken);
        if (video is null)
        {
            return false;
        }

        await mediator.Send(new ProcessarTriagemCommand(video.Id), cancellationToken);
        return true;
    }
}
