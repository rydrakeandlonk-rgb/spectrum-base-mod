namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Validates and dispatches instructions to handlers registered by the game adapter.
/// Calls are serialized within this processor instance.
/// </summary>
public sealed class InstructionProcessor
{
    private readonly InstallationContext _installation;
    private readonly IInstructionResultStore _resultStore;
    private readonly IBaseModLogger _logger;
    private readonly InstructionHandlerRegistry _handlers;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public InstructionProcessor(
        InstallationContext installation,
        IInstructionResultStore resultStore,
        IBaseModLogger logger,
        IEnumerable<IBaseModInstructionHandler>? handlers = null)
    {
        _installation = installation ?? throw new ArgumentNullException(nameof(installation));
        _resultStore = resultStore ?? throw new ArgumentNullException(nameof(resultStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _handlers = new InstructionHandlerRegistry();
        _handlers.Register(new DiagnosticLogInstructionHandler(logger));
        if (handlers is not null)
        {
            foreach (var handler in handlers)
                _handlers.Register(handler);
        }
    }

    public IReadOnlyCollection<string> RegisteredInstructionTypes => _handlers.RegisteredInstructionTypes;

    public async Task<InstructionAcknowledgement> ProcessAsync(
        InstructionEnvelope instruction,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var validation = InstructionValidator.Validate(instruction, _installation, DateTimeOffset.UtcNow);
            if (!validation.IsValid)
            {
                // Never cache a rejection for an untrusted/mismatched envelope:
                // it must not overwrite a previously completed valid instruction.
                return CreateAcknowledgement(
                    instruction?.InstructionId ?? string.Empty,
                    instruction?.InstructionType ?? "unknown",
                    "rejected",
                    validation.ReasonCode);
            }

            var existing = await _resultStore.GetCompletedAsync(
                instruction!.InstructionId, cancellationToken).ConfigureAwait(false);
            if (existing is not null)
                return existing;

            if (!_handlers.TryGet(instruction.InstructionType, out var handler) || handler is null)
            {
                var unsupported = CreateAcknowledgement(
                    instruction.InstructionId,
                    instruction.InstructionType,
                    "rejected",
                    "unsupported_instruction_type");
                await _resultStore.SaveCompletedAsync(unsupported, cancellationToken).ConfigureAwait(false);
                return unsupported;
            }

            InstructionHandlerResult outcome;
            try
            {
                outcome = await handler.HandleAsync(instruction, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception error)
            {
                _logger.Error("Spectrum instruction handler failed | instruction_type=" +
                    instruction.InstructionType + " error=" + error.Message);
                outcome = InstructionHandlerResult.Failed("handler_exception");
            }

            if (outcome is null ||
                !new[] { "handled", "rejected", "failed" }.Contains(outcome.Status, StringComparer.Ordinal))
                outcome = InstructionHandlerResult.Failed("invalid_handler_result");

            var acknowledgement = CreateAcknowledgement(
                instruction.InstructionId,
                instruction.InstructionType,
                outcome.Status,
                outcome.ReasonCode,
                outcome.Message);
            await _resultStore.SaveCompletedAsync(acknowledgement, cancellationToken).ConfigureAwait(false);
            return acknowledgement;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static InstructionAcknowledgement CreateAcknowledgement(
        string instructionId,
        string handler,
        string status,
        string? reasonCode,
        string? message = null) => new()
    {
        InstructionId = instructionId,
        Handler = handler,
        Status = status,
        HandledAt = DateTimeOffset.UtcNow,
        ReasonCode = reasonCode,
        Message = string.IsNullOrWhiteSpace(message) ? null : message.Length > 240 ? message[..240] : message
    };

    private sealed class DiagnosticLogInstructionHandler : IBaseModInstructionHandler
    {
        private readonly IBaseModLogger _logger;

        public DiagnosticLogInstructionHandler(IBaseModLogger logger) => _logger = logger;

        public string InstructionType => "diagnostic.log";

        public Task<InstructionHandlerResult> HandleAsync(
            InstructionEnvelope instruction,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!instruction.Payload.TryGetValue("message", out var message) ||
                string.IsNullOrWhiteSpace(message) || message.Length > 500 ||
                message.Any(char.IsControl))
                return Task.FromResult(InstructionHandlerResult.Rejected("invalid_diagnostic_payload"));

            _logger.Info(
                "Spectrum instruction handled | instruction_id=" + instruction.InstructionId +
                " event_id=" + instruction.Source.EventId +
                " broadcaster_user_id=" + instruction.Source.BroadcasterUserId +
                " message=" + message);
            return Task.FromResult(InstructionHandlerResult.Handled());
        }
    }
}
