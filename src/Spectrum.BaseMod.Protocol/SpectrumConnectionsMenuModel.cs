namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Shared menu presentation model. Game adapters render this model rather than
/// inventing their own connection wording or state semantics.
/// </summary>
public sealed class SpectrumConnectionsMenuModel
{
    private SpectrumConnectionsMenuModel(
        string title,
        string shortcut,
        string statusLabel,
        string description,
        string connectButtonLabel,
        string disconnectButtonLabel,
        bool canConnect,
        bool canDisconnect,
        BaseModConnectionState state)
    {
        Title = title;
        Shortcut = shortcut;
        StatusLabel = statusLabel;
        Description = description;
        ConnectButtonLabel = connectButtonLabel;
        DisconnectButtonLabel = disconnectButtonLabel;
        CanConnect = canConnect;
        CanDisconnect = canDisconnect;
        State = state;
    }

    public string Title { get; }
    public string Shortcut { get; }
    public string StatusLabel { get; }
    public string Description { get; }
    public string ConnectButtonLabel { get; }
    public string DisconnectButtonLabel { get; }
    public bool CanConnect { get; }
    public bool CanDisconnect { get; }
    public BaseModConnectionState State { get; }

    public static SpectrumConnectionsMenuModel FromSnapshot(BaseModConnectionSnapshot snapshot)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
        var description = string.IsNullOrWhiteSpace(snapshot.Detail) ? DefaultDescription(snapshot.State) : snapshot.Detail!;
        var status = snapshot.State switch
        {
            BaseModConnectionState.Authorizing => "Authorizing",
            BaseModConnectionState.Connecting => "Connecting",
            BaseModConnectionState.Connected => "Connected",
            BaseModConnectionState.Reconnecting => "Reconnecting",
            BaseModConnectionState.Error => "Connection error",
            _ => "Not connected"
        };
        var busy = snapshot.State is BaseModConnectionState.Authorizing or BaseModConnectionState.Connecting;
        return new SpectrumConnectionsMenuModel(
            "Spectrum Connections",
            "F8",
            status,
            description,
            "Connect to Twitch",
            "Disconnect",
            snapshot.State is BaseModConnectionState.Disconnected or BaseModConnectionState.Error,
            snapshot.State is BaseModConnectionState.Connected or BaseModConnectionState.Reconnecting,
            snapshot.State);
    }

    private static string DefaultDescription(BaseModConnectionState state) => state switch
    {
        BaseModConnectionState.Authorizing => "Opening Spectrum Control Center to authorize this game.",
        BaseModConnectionState.Connecting => "Your installation is authorized. Connecting to Spectrum.",
        BaseModConnectionState.Connected => "This game is connected to Spectrum.",
        BaseModConnectionState.Reconnecting => "The connection was interrupted. Spectrum is reconnecting automatically.",
        BaseModConnectionState.Error => "Spectrum could not complete the connection. Check the connection details and try again.",
        _ => "Connect this game to your Spectrum account to enable Twitch integrations."
    };
}
