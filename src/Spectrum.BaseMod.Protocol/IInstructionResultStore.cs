namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Stores completed instruction outcomes for duplicate suppression.
/// Implementations should persist a bounded set across runtime restarts.
/// </summary>
public interface IInstructionResultStore
{
    Task<InstructionAcknowledgement?> GetCompletedAsync(string instructionId, CancellationToken cancellationToken);
    Task SaveCompletedAsync(InstructionAcknowledgement acknowledgement, CancellationToken cancellationToken);
}
