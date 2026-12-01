using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class InstructionProcessorTests
{
    private static readonly InstallationContext Installation = new()
    {
        GameId = "test-game",
        InstallationId = "install-123",
        BroadcasterUserId = "123456"
    };

    [Fact]
    public async Task ValidDiagnosticIsLoggedAndAcknowledged()
    {
        var logger = new RecordingLogger();
        var store = new MemoryResultStore();
        var processor = new InstructionProcessor(Installation, store, logger);

        var result = await processor.ProcessAsync(CreateInstruction());

        Assert.Equal("handled", result.Status);
        Assert.Equal("diagnostic.log", result.Handler);
        Assert.Single(logger.Messages);
        Assert.Contains("instruction_id=instruction-1", logger.Messages[0]);
        Assert.Contains("broadcaster_user_id=123456", logger.Messages[0]);
    }

    [Fact]
    public async Task DuplicateInstructionDoesNotLogTwice()
    {
        var logger = new RecordingLogger();
        var processor = new InstructionProcessor(Installation, new MemoryResultStore(), logger);
        var instruction = CreateInstruction();

        var first = await processor.ProcessAsync(instruction);
        var second = await processor.ProcessAsync(instruction);

        Assert.Equal("handled", first.Status);
        Assert.Equal(first.InstructionId, second.InstructionId);
        Assert.Single(logger.Messages);
    }

    [Fact]
    public async Task MismatchedReplayCannotReuseOrOverwriteCompletedAcknowledgement()
    {
        var logger = new RecordingLogger();
        var processor = new InstructionProcessor(Installation, new MemoryResultStore(), logger);
        var instruction = CreateInstruction();

        var first = await processor.ProcessAsync(instruction);
        instruction.Target.BroadcasterUserId = "999999";
        var replay = await processor.ProcessAsync(instruction);

        Assert.Equal("handled", first.Status);
        Assert.Equal("rejected", replay.Status);
        Assert.Equal("target_mismatch", replay.ReasonCode);
        Assert.Single(logger.Messages);
    }

    [Fact]
    public async Task InstructionForAnotherBroadcasterIsRejected()
    {
        var logger = new RecordingLogger();
        var instruction = CreateInstruction();
        instruction.Source.BroadcasterUserId = "999999";
        instruction.Target.BroadcasterUserId = "999999";

        var result = await new InstructionProcessor(Installation, new MemoryResultStore(), logger)
            .ProcessAsync(instruction);

        Assert.Equal("rejected", result.Status);
        Assert.Equal("target_mismatch", result.ReasonCode);
        Assert.Empty(logger.Messages);
    }

    [Fact]
    public async Task ExpiredInstructionIsRejected()
    {
        var instruction = CreateInstruction();
        instruction.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);

        var result = await new InstructionProcessor(Installation, new MemoryResultStore(), new RecordingLogger())
            .ProcessAsync(instruction);

        Assert.Equal("rejected", result.Status);
        Assert.Equal("instruction_expired", result.ReasonCode);
    }

    [Fact]
    public async Task UnknownInstructionTypeIsRejected()
    {
        var instruction = CreateInstruction();
        instruction.InstructionType = "game.spawn";

        var result = await new InstructionProcessor(Installation, new MemoryResultStore(), new RecordingLogger())
            .ProcessAsync(instruction);

        Assert.Equal("rejected", result.Status);
        Assert.Equal("unsupported_instruction_type", result.ReasonCode);
    }

    [Fact]
    public async Task GameSpecificInstructionIsDispatchedToRegisteredHandler()
    {
        var handler = new RecordingHandler("game.spawn");
        var instruction = CreateInstruction();
        instruction.InstructionType = "game.spawn";
        instruction.Payload = new Dictionary<string, string> { ["item_id"] = "example-item" };

        var processor = new InstructionProcessor(
            Installation,
            new MemoryResultStore(),
            new RecordingLogger(),
            new[] { handler });

        var result = await processor.ProcessAsync(instruction);

        Assert.Equal("handled", result.Status);
        Assert.Equal("game.spawn", result.Handler);
        Assert.Equal("example-item", handler.ReceivedPayload);
        Assert.Contains("game.spawn", processor.RegisteredInstructionTypes);
    }

    [Fact]
    public async Task MultilineDiagnosticIsRejected()
    {
        var instruction = CreateInstruction();
        instruction.Payload["message"] = "line one\nline two";

        var result = await new InstructionProcessor(Installation, new MemoryResultStore(), new RecordingLogger())
            .ProcessAsync(instruction);

        Assert.Equal("rejected", result.Status);
        Assert.Equal("invalid_diagnostic_payload", result.ReasonCode);
    }

    private static InstructionEnvelope CreateInstruction() => new()
    {
        InstructionId = "instruction-1",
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
        Payload = new Dictionary<string, string> { ["message"] = "Test redemption received." }
    };

    private sealed class RecordingHandler : IBaseModInstructionHandler
    {
        public RecordingHandler(string instructionType) => InstructionType = instructionType;
        public string InstructionType { get; }
        public string? ReceivedPayload { get; private set; }

        public Task<InstructionHandlerResult> HandleAsync(
            InstructionEnvelope instruction,
            CancellationToken cancellationToken = default)
        {
            ReceivedPayload = instruction.Payload["item_id"];
            return Task.FromResult(InstructionHandlerResult.Handled());
        }
    }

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
}
