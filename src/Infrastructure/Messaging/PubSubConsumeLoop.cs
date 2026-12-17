using BuildingBlocks.Messaging;

namespace Infrastructure.Messaging;

public static class PubSubConsumeLoop
{
    public static async Task RunAsync(
        IPubSubTransport transport,
        string subscriptionId,
        Func<PubSubMessage, CancellationToken, Task> onMessage,
        Action<Exception>? onLoopFaulted,
        TimeSpan retryDelay,
        CancellationToken stoppingToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriptionId);
        ArgumentNullException.ThrowIfNull(onMessage);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await foreach (var message in transport.SubscribeAsync(subscriptionId, stoppingToken))
                {
                    await onMessage(message, stoppingToken);
                }

                break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                onLoopFaulted?.Invoke(ex);
                try
                {
                    await Task.Delay(retryDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
