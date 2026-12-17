using System.Runtime.CompilerServices;
using Application.UseCases.Video.Commands.RegistrarObjetoRecebido;
using BuildingBlocks.Messaging;
using Infrastructure.Options;
using Infrastructure.Workers;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Infrastructure;

public sealed class ObjectFinalizeWorkerHostedServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSubscriptionIdBlank_DoesNotSubscribe()
    {
        var transport = new ScriptedFinalizeTransport();
        var worker = CreateWorker(
            transport,
            Options.Create(new HostingOptions { FinalizeSubscriptionId = " " }),
            Mock.Of<IServiceScopeFactory>());

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        await worker.StartAsync(cts.Token);
        await Task.Delay(50);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, transport.SubscribeAttempts);
    }

    [Fact]
    public async Task ExecuteAsync_ValidPayload_SendsCommandAndAcks()
    {
        var transport = new ScriptedFinalizeTransport();
        transport.Enqueue(
            "sub-finalize",
            new PubSubMessage
            {
                Id = "m1",
                Data = """{"bucket":"fiap-x-upload-originais","name":"u/v/original"}"""
            });
        transport.CompleteAfterDrain("sub-finalize");

        RegistrarObjetoRecebidoCommand? sent = null;
        var mediator = new Mock<IMediator>();
        mediator
            .Setup(m => m.Send(It.IsAny<RegistrarObjetoRecebidoCommand>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((req, _) => sent = (RegistrarObjetoRecebidoCommand)req)
            .ReturnsAsync(true);

        var worker = CreateWorker(
            transport,
            Options.Create(new HostingOptions { FinalizeSubscriptionId = "sub-finalize" }),
            CreateScopeFactory(mediator.Object));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var run = worker.StartAsync(cts.Token);
        await WaitForAsync(() => transport.Acked.Count > 0, TimeSpan.FromSeconds(2));
        await cts.CancelAsync();
        await run;

        Assert.NotNull(sent);
        Assert.Equal("fiap-x-upload-originais", sent.Bucket);
        Assert.Equal("u/v/original", sent.ObjectName);
        Assert.Equal(["m1"], transport.Acked);
        Assert.Empty(transport.Nacked);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidPayload_AcksWithoutSending()
    {
        var transport = new ScriptedFinalizeTransport();
        transport.Enqueue("sub-finalize", new PubSubMessage { Id = "bad", Data = "not-json" });
        transport.CompleteAfterDrain("sub-finalize");

        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        var worker = CreateWorker(
            transport,
            Options.Create(new HostingOptions { FinalizeSubscriptionId = "sub-finalize" }),
            CreateScopeFactory(mediator.Object));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var run = worker.StartAsync(cts.Token);
        await WaitForAsync(() => transport.Acked.Count > 0, TimeSpan.FromSeconds(2));
        await cts.CancelAsync();
        await run;

        Assert.Equal(["bad"], transport.Acked);
        Assert.Empty(transport.Nacked);
        mediator.Verify(
            m => m.Send(It.IsAny<RegistrarObjetoRecebidoCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_HandlerFailure_Nacks()
    {
        var transport = new ScriptedFinalizeTransport();
        transport.Enqueue(
            "sub-finalize",
            new PubSubMessage
            {
                Id = "m-fail",
                Data = """{"bucket":"fiap-x-upload-originais","name":"u/v/original"}"""
            });
        transport.CompleteAfterDrain("sub-finalize");

        var mediator = new Mock<IMediator>();
        mediator
            .Setup(m => m.Send(It.IsAny<RegistrarObjetoRecebidoCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var worker = CreateWorker(
            transport,
            Options.Create(new HostingOptions { FinalizeSubscriptionId = "sub-finalize" }),
            CreateScopeFactory(mediator.Object));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var run = worker.StartAsync(cts.Token);
        await WaitForAsync(() => transport.Nacked.Count > 0, TimeSpan.FromSeconds(2));
        await cts.CancelAsync();
        await run;

        Assert.Equal(["m-fail"], transport.Nacked);
        Assert.Empty(transport.Acked);
    }

    private static ObjectFinalizeWorkerHostedService CreateWorker(
        IPubSubTransport transport,
        IOptions<HostingOptions> options,
        IServiceScopeFactory scopeFactory) =>
        new(
            transport,
            scopeFactory,
            options,
            NullLogger<ObjectFinalizeWorkerHostedService>.Instance);

    private static IServiceScopeFactory CreateScopeFactory(IMediator mediator)
    {
        var provider = new Mock<IServiceProvider>();
        provider.Setup(p => p.GetService(typeof(IMediator))).Returns(mediator);

        var scope = new Mock<IServiceScope>();
        scope.SetupGet(s => s.ServiceProvider).Returns(provider.Object);

        var factory = new Mock<IServiceScopeFactory>();
        factory.Setup(f => f.CreateScope()).Returns(scope.Object);
        return factory.Object;
    }

    private static async Task WaitForAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException("Condition was not met before timeout.");
    }

    private sealed class ScriptedFinalizeTransport : IPubSubTransport
    {
        private int _failuresRemaining;
        private readonly Dictionary<string, Queue<PubSubMessage>> _queues = new(StringComparer.Ordinal);
        private readonly HashSet<string> _completeAfterDrain = new(StringComparer.Ordinal);

        public ScriptedFinalizeTransport(int failuresBeforeSuccess = 0)
        {
            _failuresRemaining = failuresBeforeSuccess;
        }

        public int SubscribeAttempts { get; private set; }

        public List<string> Acked { get; } = [];

        public List<string> Nacked { get; } = [];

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
                throw new InvalidOperationException("transient");
            }

            if (_queues.TryGetValue(subscriptionId, out var queue))
            {
                while (queue.Count > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return queue.Dequeue();
                }
            }

            if (_completeAfterDrain.Contains(subscriptionId))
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
            CancellationToken cancellationToken)
        {
            Acked.Add(messageId);
            return Task.CompletedTask;
        }

        public Task NegativeAcknowledgeAsync(
            string subscriptionId,
            string messageId,
            CancellationToken cancellationToken)
        {
            Nacked.Add(messageId);
            return Task.CompletedTask;
        }
    }
}
