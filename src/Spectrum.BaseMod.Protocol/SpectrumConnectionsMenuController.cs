namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Game-loader boundary for the shared Connections Menu. The adapter binds F8 to
/// ToggleRequested, renders the supplied snapshot using the standard Spectrum menu
/// design, and opens authorization URLs in the system browser.
/// </summary>
public interface ISpectrumConnectionsMenuHost
{
    event Action? ToggleRequested;
    event Action? ConnectRequested;
    event Action? DisconnectRequested;

    void SetVisible(bool visible);
    void Render(SpectrumConnectionsMenuModel model);
    void OpenBrowser(Uri authorizationUri);
    void DispatchToMainThread(Action action);
}

/// <summary>
/// Shared menu controller. It owns visibility and actions while the loader adapter
/// supplies only the game's input, rendering and browser-launch primitives.
/// </summary>
public sealed class SpectrumConnectionsMenuController : IDisposable
{
    private readonly ISpectrumConnectionsMenuHost _host;
    private readonly BaseModConnectionService _connectionService;
    private bool _visible;
    private int _disposed;

    public SpectrumConnectionsMenuController(
        ISpectrumConnectionsMenuHost host,
        BaseModConnectionService connectionService)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _connectionService = connectionService ?? throw new ArgumentNullException(nameof(connectionService));
        _host.ToggleRequested += Toggle;
        _host.ConnectRequested += OnConnectRequested;
        _host.DisconnectRequested += OnDisconnectRequested;
        _connectionService.StateChanged += OnStateChanged;
        _host.SetVisible(false);
        _host.Render(SpectrumConnectionsMenuModel.FromSnapshot(_connectionService.Snapshot));
    }

    public void Toggle()
    {
        ThrowIfDisposed();
        _visible = !_visible;
        _host.SetVisible(_visible);
        if (_visible) _host.Render(SpectrumConnectionsMenuModel.FromSnapshot(_connectionService.Snapshot));
    }

    public void Show()
    {
        ThrowIfDisposed();
        _visible = true;
        _host.SetVisible(true);
        _host.Render(SpectrumConnectionsMenuModel.FromSnapshot(_connectionService.Snapshot));
    }

    public void Hide()
    {
        ThrowIfDisposed();
        _visible = false;
        _host.SetVisible(false);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _host.ToggleRequested -= Toggle;
        _host.ConnectRequested -= OnConnectRequested;
        _host.DisconnectRequested -= OnDisconnectRequested;
        _connectionService.StateChanged -= OnStateChanged;
        _host.SetVisible(false);
    }

    private async void OnConnectRequested()
    {
        try
        {
            await _connectionService.ConnectAsync(uri => _host.DispatchToMainThread(() => _host.OpenBrowser(uri))).ConfigureAwait(false);
        }
        catch
        {
            // The connection service publishes the actionable error state to the menu.
        }
    }

    private async void OnDisconnectRequested()
    {
        try { await _connectionService.DisconnectAsync().ConfigureAwait(false); }
        catch { /* The service always publishes its final state. */ }
    }

    private void OnStateChanged(BaseModConnectionSnapshot snapshot)
    {
        if (_visible) _host.DispatchToMainThread(() => _host.Render(SpectrumConnectionsMenuModel.FromSnapshot(snapshot)));
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(SpectrumConnectionsMenuController));
    }
}
