namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Handles one game-specific instruction type. Implementations are supplied by the
/// game adapter; handlers that touch game APIs must marshal work onto the game's
/// required main thread before calling those APIs.
/// </summary>
public interface IBaseModInstructionHandler
{
    string InstructionType { get; }

    Task<InstructionHandlerResult> HandleAsync(
        InstructionEnvelope instruction,
        CancellationToken cancellationToken = default);
}

/// <summary>Outcome returned by a game-specific instruction handler.</summary>
public sealed class InstructionHandlerResult
{
    private InstructionHandlerResult(string status, string? reasonCode, string? message)
    {
        Status = status;
        ReasonCode = reasonCode;
        Message = message;
    }

    public string Status { get; }
    public string? ReasonCode { get; }
    public string? Message { get; }

    public static InstructionHandlerResult Handled(string? message = null) =>
        new("handled", null, message);

    public static InstructionHandlerResult Rejected(string reasonCode, string? message = null) =>
        new("rejected", reasonCode, message);

    public static InstructionHandlerResult Failed(string reasonCode, string? message = null) =>
        new("failed", reasonCode, message);
}

/// <summary>
/// Simple handler registry used by the shared instruction processor. Game adapters
/// register only the instruction types implemented by their game.
/// </summary>
public sealed class InstructionHandlerRegistry
{
    private readonly Dictionary<string, IBaseModInstructionHandler> _handlers =
        new(StringComparer.Ordinal);

    public void Register(IBaseModInstructionHandler handler)
    {
        if (handler is null) throw new ArgumentNullException(nameof(handler));
        if (!InstructionValidator.IsValidInstructionType(handler.InstructionType))
            throw new ArgumentException("The instruction handler type is invalid.", nameof(handler));
        if (!_handlers.TryAdd(handler.InstructionType, handler))
            throw new InvalidOperationException("An instruction handler is already registered for " + handler.InstructionType + ".");
    }

    public bool TryGet(string instructionType, out IBaseModInstructionHandler? handler) =>
        _handlers.TryGetValue(instructionType, out handler);

    public IReadOnlyCollection<string> RegisteredInstructionTypes => _handlers.Keys.ToArray();
}
