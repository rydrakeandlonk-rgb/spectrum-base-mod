namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Processes the logging-only v1 instruction supported by the initial template.
/// Calls are serialized within this processor instance.
/// </summary>
public sealed class InstructionProcessor
{
    private readonly InstallationContext _installation;
    private readonly IInstructionResultStore _resultStore;
    private readonly IBaseModLogger _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public InstructionProcessor(
        InstallationContext installation,
        IInstructionResultStore resultStore,
        IBaseModLogger logger)
    {
        _installation = installation ?? throw new ArgumentNullException(nameof(installation));
        _resultStore = resultStore ?? throw new ArgumentNullException(nameof(resultStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<InstructionAcknowledgement> ProcessAsync(
        InstructionEnvelope instruction,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!string.IsNullOrWhiteSpace(instruction?.InstructionId))
            {
                var existing = await _resultStore.GetCompletedAsync(
                    instruction.InstructionId, cancellationToken).ConfigureAwait(false);
                if (existing is not null)
                    return existing;
            }

            var validation = InstructionValidator.Validate(instruction, _installation, DateTimeOffset.UtcNow);
            if (!validation.IsValid)
            {
                var rejected = CreateAcknowledgement(
                    instruction?.InstructionId ?? string.Empty,
                    "rejected",
                    validation.ReasonCode);
                if (!string.IsNullOrWhiteSpace(rejected.InstructionId))
                    await _resultStore.SaveCompletedAsync(rejected, cancellationToken).ConfigureAwait(false);
                return rejected;
            }

            var message = instruction!.Payload["message"];
            _logger.Info(
                $"Spectrum instruction handled | instruction_id={instruction.InstructionId} " +
                $"event_id={instruction.Source.EventId} " +
                $"broadcaster_user_id={instruction.Source.BroadcasterUserId} " +
                $"message={message}");

            var acknowledgement = CreateAcknowledgement(instruction.InstructionId, "handled", null);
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
        string status,
        string? reasonCode) => new()
    {
        InstructionId = instructionId,
        Status = status,
        Handler = "diagnostic.log",
        HandledAt = DateTimeOffset.UtcNow,
        ReasonCode = reasonCode
    };
}
