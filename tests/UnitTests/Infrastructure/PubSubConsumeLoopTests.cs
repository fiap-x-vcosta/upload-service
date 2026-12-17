using System.Runtime.CompilerServices;
using BuildingBlocks.Messaging;
using Infrastructure.Messaging;

namespace UnitTests.Infrastructure;

public sealed class PubSubConsumeLoopTests
{
    [Fact]
    public async Task RunAsync_ProcessesMessagesAndStopsWhenSubscribeCompletes()
    {
        var transport = new ScriptedTransport();
        transport.Enqueue("sub", new PubSubMessage { Id = "1", Data = "a" });
        transport.Enqueue("sub", new PubSubMessage { Id = "2", Data = "b" });
        transport.CompleteAfterDrain("sub");

        var seen = new List<string>();
        await PubSubConsumeLoop.RunAsync(
            transport,
            "sub",
            (message, _) =>
            {
                seen.Add(message.Id);
                return Task.CompletedTask;
            },
            onLoopFaulted: null,
            retryDelay: TimeSpan.FromMilliseconds(10),
            stoppingToken: CancellationToken.None);

        Assert.Equal(["1", "2"], seen);
        Assert.Equal(1, transport.SubscribeAttempts);
    }

    [Fact]
    public async Task RunAsync_RetriesAfterTransientSubscribeFailure()
    {
        var transport = new ScriptedTransport(failuresBeforeSuccess: 1);
        transport.Enqueue("sub", new PubSubMessage { Id = "ok", Data = "x" });
        transport.CompleteAfterDrain("sub");

        var faults = new Counter();
        var seen = new List<string>();
        await PubSubConsumeLoop.RunAsync(
            transport,
            "sub",
            (message, _) =>
            {
                seen.Add(message.Id);
                return Task.CompletedTask;
            },
            onLoopFaulted: _ => Interlocked.Increment(ref faults.Value),
            retryDelay: TimeSpan.FromMilliseconds(10),
            stoppingToken: CancellationToken.None);

        Assert.Equal(1, faults.Value);
        Assert.True(transport.SubscribeAttempts >= 2);
        Assert.Equal(["ok"], seen);
    }

    [Fact]
    public async Task RunAsync_StopsDuringRetryDelayWhenCancelled()
    {
        var transport = new ScriptedTransport(failuresBeforeSuccess: int.MaxValue);
        using var cts = new CancellationTokenSource();
        var faults = new Counter();

        var run = PubSubConsumeLoop.RunAsync(
            transport,
            "sub",
            (_, _) => Task.CompletedTask,
            onLoopFaulted: _ => Interlocked.Increment(ref faults.Value),
            retryDelay: TimeSpan.FromSeconds(30),
            stoppingToken: cts.Token);

        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
        while (DateTime.UtcNow < deadline && Volatile.Read(ref faults.Value) < 1)
        {
            await Task.Delay(20);
        }

        Assert.True(Volatile.Read(ref faults.Value) >= 1);
        await cts.CancelAsync();
        await run;
        Assert.True(transport.SubscribeAttempts >= 1);
    }

    private sealed class Counter
    {
        public int Value;
    }

    private sealed class ScriptedTransport : IPubSubTransport
    {
        private readonly int _initialFailures;
        private int _failuresRemaining;
        private readonly Dictionary<string, Queue<PubSubMessage>> _queues = new(StringComparer.Ordinal);
        private readonly HashSet<string> _completeAfterDrain = new(StringComparer.Ordinal);

        public ScriptedTransport(int failuresBeforeSuccess = 0)
        {
            _initialFailures = failuresBeforeSuccess;
            _failuresRemaining = failuresBeforeSuccess;
        }

        public int SubscribeAttempts { get; private set; }

        public void Enqueue(string subscriptionId, PubSubMessage message)
        {
            if (!_queues.TryGetValue(subscriptionId, out var queue))
            {
                queue = new Queue<PubSubMessage>();
                _queues[subscriptionId] = queue;
            }

            queue.Enqueue(message);
        }

        public void CompleteAfterDrain(string subscriptionId) => _completeAfterDrain.Add(subscriptionId);

        public Task PublishAsync(
            string topicId,
            string data,
            IReadOnlyDictionary<string, string> attributes,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public async IAsyncEnumerable<PubSubMessage> SubscribeAsync(
            string subscriptionId,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            SubscribeAttempts++;
            if (_failuresRemaining > 0)
            {
                _failuresRemaining--;
                throw new InvalidOperationException("transient subscribe failure");
            }

            if (_queues.TryGetValue(subscriptionId, out var queue))
            {
                while (queue.Count > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return queue.Dequeue();
                }
            }

            if (_completeAfterDrain.Contains(subscriptionId) || _initialFailures == int.MaxValue)
            {
                yield break;
            }

            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(50, cancellationToken);
            }
        }

        public Task AcknowledgeAsync(
            string subscriptionId,
            string messageId,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task NegativeAcknowledgeAsync(
            string subscriptionId,
            string messageId,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
