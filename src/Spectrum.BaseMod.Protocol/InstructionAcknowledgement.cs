using System.Text.Json.Serialization;

namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Protocol-level outcome. "handled" means the registered instruction handler
/// completed its protocol work; it does not mean a gameplay effect occurred.
/// </summary>
public sealed class InstructionAcknowledgement
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "instruction.ack";
    [JsonPropertyName("protocol_version")]
    public int ProtocolVersion { get; set; } = 1;
    [JsonPropertyName("instruction_id")]
    public string InstructionId { get; set; } = string.Empty;
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    [JsonPropertyName("handler")]
    public string Handler { get; set; } = string.Empty;
    [JsonPropertyName("handled_at")]
    public DateTimeOffset HandledAt { get; set; }
    [JsonPropertyName("reason_code")]
    public string? ReasonCode { get; set; }
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
