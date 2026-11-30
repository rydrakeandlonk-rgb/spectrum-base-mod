namespace Spectrum.BaseMod.Protocol;

public sealed class InstructionValidationResult
{
    private InstructionValidationResult(bool isValid, string? reasonCode)
    {
        IsValid = isValid;
        ReasonCode = reasonCode;
    }

    public bool IsValid { get; }
    public string? ReasonCode { get; }

    public static InstructionValidationResult Valid() => new(true, null);
    public static InstructionValidationResult Invalid(string reasonCode) => new(false, reasonCode);
}

public static class InstructionValidator
{
    public static InstructionValidationResult Validate(
        InstructionEnvelope? instruction,
        InstallationContext? installation,
        DateTimeOffset now)
    {
        if (instruction is null || installation is null)
            return InstructionValidationResult.Invalid("invalid_envelope");

        if (instruction.Type != "instruction" || instruction.ProtocolVersion != 1)
            return InstructionValidationResult.Invalid("unsupported_protocol");

        if (!IsSafeIdentifier(instruction.InstructionId) ||
            !IsSafeIdentifier(instruction.Source?.EventId) ||
            !IsSafeIdentifier(instruction.Source?.EventMessageId))
            return InstructionValidationResult.Invalid("invalid_event_identity");

        if (instruction.Source is null || instruction.Target is null ||
            instruction.Source.Platform != "twitch" ||
            !IsBroadcasterId(instruction.Source.BroadcasterUserId))
            return InstructionValidationResult.Invalid("invalid_source");

        if (!IsGameId(instruction.Target.GameId) ||
            !IsSafeIdentifier(instruction.Target.InstallationId) ||
            !IsBroadcasterId(instruction.Target.BroadcasterUserId))
            return InstructionValidationResult.Invalid("invalid_target");

        if (!string.Equals(instruction.Target.GameId, installation.GameId, StringComparison.Ordinal) ||
            !string.Equals(instruction.Target.InstallationId, installation.InstallationId, StringComparison.Ordinal) ||
            !string.Equals(instruction.Target.BroadcasterUserId, installation.BroadcasterUserId, StringComparison.Ordinal) ||
            !string.Equals(instruction.Source.BroadcasterUserId, installation.BroadcasterUserId, StringComparison.Ordinal))
            return InstructionValidationResult.Invalid("target_mismatch");

        if (instruction.CreatedAt == default || instruction.CreatedAt > now.AddMinutes(5))
            return InstructionValidationResult.Invalid("invalid_created_at");

        if (instruction.ExpiresAt.HasValue &&
            (instruction.ExpiresAt.Value <= now || instruction.ExpiresAt.Value <= instruction.CreatedAt))
            return InstructionValidationResult.Invalid("instruction_expired");

        if (instruction.InstructionType != "diagnostic.log")
            return InstructionValidationResult.Invalid("unsupported_instruction_type");

        if (instruction.Payload is null ||
            !instruction.Payload.TryGetValue("message", out var message) ||
            string.IsNullOrWhiteSpace(message) || message.Length > 500 ||
            message.Any(char.IsControl))
            return InstructionValidationResult.Invalid("invalid_diagnostic_payload");

        return InstructionValidationResult.Valid();
    }

    private static bool IsBroadcasterId(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length <= 30 &&
        value.All(char.IsDigit);

    private static bool IsGameId(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length <= 64 &&
        value.All(c => char.IsLower(c) || char.IsDigit(c) || c == '-') &&
        value[0] != '-' && value[^1] != '-';

    private static bool IsSafeIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length <= 128 &&
        value.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ':' or '.');
}
