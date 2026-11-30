namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// A server-routed instruction. Identity fields are supplied by the authenticated
/// platform session and must never be treated as client-controlled authority.
/// </summary>
public sealed class InstructionEnvelope
{
    public string Type { get; set; } = "instruction";
    public int ProtocolVersion { get; set; } = 1;
    public string InstructionId { get; set; } = string.Empty;
    public InstructionSource Source { get; set; } = new();
    public InstructionTarget Target { get; set; } = new();
    public string InstructionType { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public Dictionary<string, string> Payload { get; set; } = new();
}

public sealed class InstructionSource
{
    public string Platform { get; set; } = "twitch";
    public string EventId { get; set; } = string.Empty;
    public string EventMessageId { get; set; } = string.Empty;
    public string BroadcasterUserId { get; set; } = string.Empty;
}

public sealed class InstructionTarget
{
    public string GameId { get; set; } = string.Empty;
    public string InstallationId { get; set; } = string.Empty;
    public string BroadcasterUserId { get; set; } = string.Empty;
}

/// <summary>Identity bound to the locally paired installation.</summary>
public sealed class InstallationContext
{
    public string GameId { get; set; } = string.Empty;
    public string InstallationId { get; set; } = string.Empty;
    public string BroadcasterUserId { get; set; } = string.Empty;
}
