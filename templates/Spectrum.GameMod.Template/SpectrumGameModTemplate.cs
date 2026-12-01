using Spectrum.BaseMod.Protocol;

namespace Spectrum.GameMod.Template;

/// <summary>
/// Contract implemented by a thin game-loader adapter. The adapter owns only
/// loader lifecycle, secure local storage, F8 input, menu rendering and game APIs.
/// </summary>
public interface ISpectrumGameModAdapterHost :
    ISpectrumConnectionsMenuHost,
    IInstallationCredentialStore,
    IBaseModLogger
{
    IInstructionResultStore CreateInstructionResultStore(InstallationContext installation);

    IEnumerable<IBaseModInstructionHandler> CreateInstructionHandlers();
}

/// <summary>
/// Empty reusable mod bootstrap. It installs the shared connection service and
/// Connections Menu, reconnects previously authorized installations on game load,
/// and leaves all gameplay handlers to the game-specific adapter.
/// </summary>
public sealed class SpectrumGameModTemplate : IDisposable
{
    public const string DefaultGameModsWorker =
        "https://spectrum-game-mods.rydrakeandlonk.workers.dev/";
    public const string DefaultControlCenter =
        "https://spectrum-control-center.rydrakeandlonk.workers.dev/";

    private readonly ISpectrumGameModAdapterHost _host;
    private readonly BaseModConnectionService _connectionService;
    private readonly SpectrumConnectionsMenuController _menu;
    private int _disposed;

    public SpectrumGameModTemplate(
        ISpectrumGameModAdapterHost host,
        HttpClient httpClient,
        string gameId,
        string adapterVersion,
        Uri? gameModsWorker = null,
        Uri? controlCenter = null)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        if (httpClient is null) throw new ArgumentNullException(nameof(httpClient));

        var workerUri = gameModsWorker ?? new Uri(DefaultGameModsWorker);
        var controlCenterUri = controlCenter ?? new Uri(DefaultControlCenter);

        _connectionService = new BaseModConnectionService(
            gameId,
            adapterVersion,
            httpClient,
            workerUri,
            _host,
            installation =>
            {
                var resultStore = _host.CreateInstructionResultStore(installation.Context);
                var processor = new InstructionProcessor(
                    installation.Context,
                    resultStore,
                    _host,
                    _host.CreateInstructionHandlers());
                var transport = new WebSocketBaseModTransport(installation);
                return new BaseModRuntime(installation.Context, transport, processor);
            },
            controlCenterUri);

        _menu = new SpectrumConnectionsMenuController(_host, _connectionService);
    }

    public BaseModConnectionSnapshot Connection => _connectionService.Snapshot;

    /// <summary>
    /// Call once from the loader's game-initialized callback. Existing installations
    /// reconnect silently; a first-time installation remains disconnected until the
    /// player selects Connect to Twitch in the F8 menu.
    /// </summary>
    public Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _connectionService.ReconnectSavedAsync(cancellationToken);
    }

    public void ShowConnectionsMenu()
    {
        ThrowIfDisposed();
        _menu.Show();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _menu.Dispose();
        try { _connectionService.DisconnectAsync().GetAwaiter().GetResult(); }
        catch { }
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(SpectrumGameModTemplate));
    }
}
