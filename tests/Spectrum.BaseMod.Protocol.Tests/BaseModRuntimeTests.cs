using System.Runtime.CompilerServices;
using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class BaseModRuntimeTests
{
    private static readonly InstallationContext Installation = new()
    {
        GameId = "test-game",
        InstallationId = "install-123",
        BroadcasterUserId = "123456"
    };

    [Fact]
    public async Task RuntimeConnectsProcessesLogsAcknowledgesAndDisconnects()
    {
        var instruction = CreateInstruction();
        var transport = new FakeTransport(new[] { instruction });
        var logger = new RecordingLogger();
        var processor = new InstructionProcessor(Installation, new MemoryResultStore(), logger);
        var runtime = new BaseModRuntime(Installation, transport, processor);

        await runtime.RunAsync();

        Assert.True(transport.Connected);
        Assert.True(transport.Disconnected);
        Assert.Single(logger.Messages);
        var acknowledgement = Assert.Single(transport.Acknowledgements);
        Assert.Equal(instruction.InstructionId, acknowledgement.InstructionId);
        Assert.Equal("handled", acknowledgement.Status);
    }

    [Fact]
    public async Task RuntimeRejectsConcurrentRunOnSameInstance()
    {
        var transport = new BlockingTransport();
        var logger = new RecordingLogger();
        var runtime = new BaseModRuntime(
            Installation,
            transport,
            new InstructionProcessor(Installation, new MemoryResultStore(), logger));

        using var cancellation = new CancellationTokenSource();
        var firstRun = runtime.RunAsync(cancellation.Token);
        await transport.ConnectedSignal.Task;

        await Assert.ThrowsAsync<InvalidOperationException>(() => runtime.RunAsync());
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => firstRun);
        Assert.True(transport.Disconnected);
    }

    private static InstructionEnvelope CreateInstruction() => new()
    {
        InstructionId = "runtime-instruction-1",
        Source = new InstructionSource
        {
            EventId = "redemption-1",
            EventMessageId = "eventsub-1",
            BroadcasterUserId = "123456"
        },
        Target = new InstructionTarget
        {
            GameId = "test-game",
            InstallationId = "install-123",
            BroadcasterUserId = "123456"
        },
        InstructionType = "diagnostic.log",
        CreatedAt = DateTimeOffset.UtcNow,
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
        Payload = new Dictionary<string, string> { ["message"] = "Runtime harness received test instruction." }
    };

    private sealed class RecordingLogger : IBaseModLogger
    {
        public List<string> Messages { get; } = new();
        public void Info(string message) => Messages.Add(message);
        public void Warning(string message) { }
        public void Error(string message) { }
    }

    private sealed class MemoryResultStore : IInstructionResultStore
    {
        private readonly Dictionary<string, InstructionAcknowledgement> _results = new();

        public Task<InstructionAcknowledgement?> GetCompletedAsync(string instructionId, CancellationToken cancellationToken) =>
            Task.FromResult(_results.TryGetValue(instructionId, out var result) ? result : null);

        public Task SaveCompletedAsync(InstructionAcknowledgement acknowledgement, CancellationToken cancellationToken)
        {
            _results[acknowledgement.InstructionId] = acknowledgement;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTransport : IBaseModTransport
    {
        private readonly IReadOnlyList<InstructionEnvelope> _instructions;
        public FakeTransport(IReadOnlyList<InstructionEnvelope> instructions) => _instructions = instructions;
        public bool Connected { get; private set; }
        public bool Disconnected { get; private set; }
        public List<InstructionAcknowledgement> Acknowledgements { get; } = new();

        public Task ConnectAsync(InstallationContext installation, CancellationToken cancellationToken)
        {
            Assert.Equal(Installation.InstallationId, installation.InstallationId);
            Connected = true;
            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<InstructionEnvelope> ReadInstructionsAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var instruction in _instructions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return instruction;
            }
        }

        public Task SendAcknowledgementAsync(InstructionAcknowledgement acknowledgement, CancellationToken cancellationToken)
        {
            Acknowledgements.Add(acknowledgement);
            return Task.CompletedTask;
        }

        public Task DisconnectAsync(CancellationToken cancellationToken)
        {
            Disconnected = true;
            return Task.CompletedTask;
        }
    }

    private sealed class BlockingTransport : IBaseModTransport
    {
        public TaskCompletionSource<bool> ConnectedSignal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool Disconnected { get; private set; }

        public Task ConnectAsync(InstallationContext installation, CancellationToken cancellationToken)
        {
            ConnectedSignal.TrySetResult(true);
            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<InstructionEnvelope> ReadInstructionsAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            yield break;
        }

        public Task SendAcknowledgementAsync(InstructionAcknowledgement acknowledgement, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task DisconnectAsync(CancellationToken cancellationToken)
        {
            Disconnected = true;
            return Task.CompletedTask;
        }
    }
}
