namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Protocol-level outcome. "handled" means the registered instruction handler
/// completed its protocol work; it does not mean a gameplay effect occurred.
/// </summary>
public sealed class InstructionAcknowledgement
{
    public string Type { get; set; } = "instruction.ack";
    public int ProtocolVersion { get; set; } = 1;
    public string InstructionId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Handler { get; set; } = string.Empty;
    public DateTimeOffset HandledAt { get; set; }
    public string? ReasonCode { get; set; }
}
