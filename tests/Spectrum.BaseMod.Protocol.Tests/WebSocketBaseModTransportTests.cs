using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class WebSocketBaseModTransportTests
{
    [Fact]
    public async Task ConnectRejectsAnInstallationContextThatDoesNotMatchThePairedCredential()
    {
        var paired = new PairedInstallation(
            new InstallationContext
            {
                GameId = "demo-game",
                InstallationId = "12345678-1234-4234-8234-123456789abc",
                BroadcasterUserId = "123456"
            },
            "sbm_" + new string('a', 64),
            new Uri("wss://spectrum-game-mods.example/connect/base-mod/12345678-1234-4234-8234-123456789abc"));
        using var transport = new WebSocketBaseModTransport(paired);

        await Assert.ThrowsAsync<InvalidOperationException>(() => transport.ConnectAsync(
            new InstallationContext
            {
                GameId = "demo-game",
                InstallationId = "12345678-1234-4234-8234-123456789abc",
                BroadcasterUserId = "999999"
            },
            CancellationToken.None));
    }

    [Fact]
    public void HeartbeatIntervalMustRemainWithinSupportedBounds()
    {
        var paired = new PairedInstallation(
            new InstallationContext { GameId = "demo-game", InstallationId = "12345678-1234-4234-8234-123456789abc", BroadcasterUserId = "123456" },
            "sbm_" + new string('a', 64),
            new Uri("wss://spectrum-game-mods.example/connect/base-mod/12345678-1234-4234-8234-123456789abc"));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WebSocketBaseModTransport(paired, TimeSpan.FromSeconds(1)));
    }
}
