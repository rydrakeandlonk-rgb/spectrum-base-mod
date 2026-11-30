using System.Text.Json;
using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class InstructionJsonTests
{
    [Fact]
    public void InstructionUsesSnakeCaseWireNamesAndRoundTrips()
    {
        var instruction = new InstructionEnvelope
        {
            InstructionId = "instruction-1",
            Source = new InstructionSource
            {
                EventId = "redemption-1",
                EventMessageId = "eventsub-1",
                BroadcasterUserId = "123456"
            },
            Target = new InstructionTarget
            {
                GameId = "test-game",
                InstallationId = "install-123",
                BroadcasterUserId = "123456"
            },
            InstructionType = "diagnostic.log",
            CreatedAt = DateTimeOffset.Parse("2026-11-30T00:00:00Z"),
            Payload = new Dictionary<string, string> { ["message"] = "Test received." }
        };

        var json = InstructionJson.SerializeInstruction(instruction);
        var roundTrip = InstructionJson.DeserializeInstruction(json);

        Assert.Contains("\"protocol_version\":1", json);
        Assert.Contains("\"broadcaster_user_id\":\"123456\"", json);
        Assert.DoesNotContain("\"ProtocolVersion\"", json);
        Assert.Equal(instruction.InstructionId, roundTrip.InstructionId);
        Assert.Equal(instruction.Source.BroadcasterUserId, roundTrip.Source.BroadcasterUserId);
        Assert.Equal(instruction.Target.InstallationId, roundTrip.Target.InstallationId);
        Assert.Equal("Test received.", roundTrip.Payload["message"]);
    }

    [Fact]
    public void AcknowledgementUsesSnakeCaseWireNamesAndRoundTrips()
    {
        var acknowledgement = new InstructionAcknowledgement
        {
            InstructionId = "instruction-1",
            Status = "handled",
            Handler = "diagnostic.log",
            HandledAt = DateTimeOffset.Parse("2026-11-30T00:00:01Z")
        };

        var json = InstructionJson.SerializeAcknowledgement(acknowledgement);
        var roundTrip = InstructionJson.DeserializeAcknowledgement(json);

        Assert.Contains("\"instruction_id\":\"instruction-1\"", json);
        Assert.Contains("\"handled_at\":", json);
        Assert.Equal("handled", roundTrip.Status);
        Assert.Equal("diagnostic.log", roundTrip.Handler);
    }

    [Fact]
    public void OversizedWireMessageIsRejected()
    {
        var json = "\"".PadRight(InstructionJson.MaximumMessageBytes + 1, 'a') + "\"";
        Assert.Throws<JsonException>(() => InstructionJson.DeserializeInstruction(json));
    }
}
