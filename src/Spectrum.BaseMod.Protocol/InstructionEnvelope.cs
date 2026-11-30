using System.Text.Json.Serialization;

namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// A server-routed instruction. Identity fields are supplied by the authenticated
/// platform session and must never be treated as client-controlled authority.
/// </summary>
public sealed class InstructionEnvelope
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "instruction";
    [JsonPropertyName("protocol_version")]
    public int ProtocolVersion { get; set; } = 1;
    [JsonPropertyName("instruction_id")]
    public string InstructionId { get; set; } = string.Empty;
    [JsonPropertyName("source")]
    public InstructionSource Source { get; set; } = new();
    [JsonPropertyName("target")]
    public InstructionTarget Target { get; set; } = new();
    [JsonPropertyName("instruction_type")]
    public string InstructionType { get; set; } = string.Empty;
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
    [JsonPropertyName("expires_at")]
    public DateTimeOffset? ExpiresAt { get; set; }
    [JsonPropertyName("payload")]
    public Dictionary<string, string> Payload { get; set; } = new();
}

public sealed class InstructionSource
{
    [JsonPropertyName("platform")]
    public string Platform { get; set; } = "twitch";
    [JsonPropertyName("event_id")]
    public string EventId { get; set; } = string.Empty;
    [JsonPropertyName("event_message_id")]
    public string EventMessageId { get; set; } = string.Empty;
    [JsonPropertyName("broadcaster_user_id")]
    public string BroadcasterUserId { get; set; } = string.Empty;
}

public sealed class InstructionTarget
{
    [JsonPropertyName("game_id")]
    public string GameId { get; set; } = string.Empty;
    [JsonPropertyName("installation_id")]
    public string InstallationId { get; set; } = string.Empty;
    [JsonPropertyName("broadcaster_user_id")]
    public string BroadcasterUserId { get; set; } = string.Empty;
}

/// <summary>Identity bound to the locally paired installation.</summary>
public sealed class InstallationContext
{
    public string GameId { get; set; } = string.Empty;
    public string InstallationId { get; set; } = string.Empty;
    public string BroadcasterUserId { get; set; } = string.Empty;
}
