using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spectrum.BaseMod.Protocol;

/// <summary>Serializes the stable snake_case v1 wire format.</summary>
public static class InstructionJson
{
    public const int MaximumMessageBytes = 16 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        MaxDepth = 16,
        WriteIndented = false
    };

    public static string SerializeInstruction(InstructionEnvelope instruction)
    {
        if (instruction is null) throw new ArgumentNullException(nameof(instruction));
        return SerializeBounded(instruction);
    }

    public static InstructionEnvelope DeserializeInstruction(string json)
    {
        ValidateSize(json);
        return JsonSerializer.Deserialize<InstructionEnvelope>(json, Options)
            ?? throw new JsonException("Instruction envelope cannot be null.");
    }

    public static string SerializeAcknowledgement(InstructionAcknowledgement acknowledgement)
    {
        if (acknowledgement is null) throw new ArgumentNullException(nameof(acknowledgement));
        return SerializeBounded(acknowledgement);
    }

    public static InstructionAcknowledgement DeserializeAcknowledgement(string json)
    {
        ValidateSize(json);
        return JsonSerializer.Deserialize<InstructionAcknowledgement>(json, Options)
            ?? throw new JsonException("Instruction acknowledgement cannot be null.");
    }

    private static string SerializeBounded<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, Options);
        ValidateSize(json);
        return json;
    }

    private static void ValidateSize(string json)
    {
        if (json is null) throw new ArgumentNullException(nameof(json));
        if (Encoding.UTF8.GetByteCount(json) > MaximumMessageBytes)
            throw new JsonException("Protocol message exceeds the 16 KiB limit.");
    }
}
