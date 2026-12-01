using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class SpectrumConnectionsMenuModelTests
{
    [Fact]
    public void DisconnectedMenuOffersConnectToTwitch()
    {
        var model = SpectrumConnectionsMenuModel.FromSnapshot(
            new BaseModConnectionSnapshot(BaseModConnectionState.Disconnected));

        Assert.Equal("Spectrum Connections", model.Title);
        Assert.Equal("F8", model.Shortcut);
        Assert.Equal("Not connected", model.StatusLabel);
        Assert.Equal("Connect to Twitch", model.ConnectButtonLabel);
        Assert.True(model.CanConnect);
        Assert.False(model.CanDisconnect);
    }

    [Fact]
    public void ConnectedMenuOffersDisconnectAndShowsConnectedState()
    {
        var model = SpectrumConnectionsMenuModel.FromSnapshot(
            new BaseModConnectionSnapshot(BaseModConnectionState.Connected));

        Assert.Equal("Connected", model.StatusLabel);
        Assert.False(model.CanConnect);
        Assert.True(model.CanDisconnect);
    }

    [Fact]
    public void AuthorizingMenuPreventsDuplicateConnectActions()
    {
        var model = SpectrumConnectionsMenuModel.FromSnapshot(
            new BaseModConnectionSnapshot(BaseModConnectionState.Authorizing));

        Assert.Equal("Authorizing", model.StatusLabel);
        Assert.False(model.CanConnect);
        Assert.False(model.CanDisconnect);
    }
}
