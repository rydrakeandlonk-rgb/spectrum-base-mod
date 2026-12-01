namespace Spectrum.BaseMod.Protocol;

public enum BaseModConnectionState
{
    Disconnected,
    Authorizing,
    Connecting,
    Connected,
    Reconnecting,
    Error
}

/// <summary>Immutable state displayed by the shared Spectrum Connections Menu.</summary>
public sealed class BaseModConnectionSnapshot
{
    public BaseModConnectionSnapshot(BaseModConnectionState state, string? detail = null)
    {
        State = state;
        Detail = detail;
    }

    public BaseModConnectionState State { get; }
    public string? Detail { get; }
    public bool IsConnected => State == BaseModConnectionState.Connected;
}

/// <summary>
/// Owns first-time browser authorization, protected credential persistence and the
/// long-running connection/reconnection loop. It contains no game or UI APIs.
/// </summary>
public sealed class BaseModConnectionService
{
    private readonly string _gameId;
    private readonly string _adapterVersion;
    private readonly HttpClient _httpClient;
    private readonly Uri _workerBaseUri;
    private readonly Uri _controlCenterBaseUri;
    private readonly IInstallationCredentialStore _credentialStore;
    private readonly Func<PairedInstallation, BaseModRuntime> _runtimeFactory;
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private CancellationTokenSource? _connectionCancellation;
    private Task? _connectionTask;
    private BaseModRuntime? _runtime;
    private BaseModConnectionSnapshot _snapshot = new(BaseModConnectionState.Disconnected);

    public BaseModConnectionService(
        string gameId,
        string adapterVersion,
        HttpClient httpClient,
        Uri workerBaseUri,
        IInstallationCredentialStore credentialStore,
        Func<PairedInstallation, BaseModRuntime> runtimeFactory,
        Uri? controlCenterBaseUri = null)
    {
        if (string.IsNullOrWhiteSpace(gameId)) throw new ArgumentException("A game ID is required.", nameof(gameId));
        _gameId = gameId;
        _adapterVersion = adapterVersion ?? string.Empty;
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _workerBaseUri = workerBaseUri ?? throw new ArgumentNullException(nameof(workerBaseUri));
        _controlCenterBaseUri = controlCenterBaseUri ?? new Uri("https://spectrum-control-center.rydrakeandlonk.workers.dev/");
        _credentialStore = credentialStore ?? throw new ArgumentNullException(nameof(credentialStore));
        _runtimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
    }

    public event Action<BaseModConnectionSnapshot>? StateChanged;

    public BaseModConnectionSnapshot Snapshot => _snapshot;

    /// <summary>
    /// Loads an existing protected installation or opens Control Center for first-time
    /// authorization, then starts the background connection and reconnect loop.
    /// </summary>
    public async Task ConnectAsync(Action<Uri> openAuthorizationPage, CancellationToken cancellationToken = default)
    {
        if (openAuthorizationPage is null) throw new ArgumentNullException(nameof(openAuthorizationPage));
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connectionTask is { IsCompleted: false }) return;

            var installation = await _credentialStore.LoadAsync(_gameId, cancellationToken).ConfigureAwait(false);
            if (installation is null)
            {
                SetState(BaseModConnectionState.Authorizing);
                var authorizationClient = new BaseModAuthorizationClient(
                    _httpClient, _workerBaseUri, controlCenterBaseUri: _controlCenterBaseUri);
                installation = await authorizationClient.AuthorizeAsync(
                    _gameId, _adapterVersion, openAuthorizationPage, cancellationToken).ConfigureAwait(false);
                await _credentialStore.SaveAsync(installation, cancellationToken).ConfigureAwait(false);
            }

            StartRuntime(installation);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            SetState(BaseModConnectionState.Disconnected);
            throw;
        }
        catch (Exception error)
        {
            SetState(BaseModConnectionState.Error, SafeDetail(error.Message));
            throw;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    /// <summary>
    /// Reconnects using an existing protected credential without opening a browser.
    /// Returns false when this game has never been authorized on this installation.
    /// </summary>
    public async Task<bool> ReconnectSavedAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connectionTask is { IsCompleted: false }) return true;
            var installation = await _credentialStore.LoadAsync(_gameId, cancellationToken).ConfigureAwait(false);
            if (installation is null)
            {
                SetState(BaseModConnectionState.Disconnected);
                return false;
            }
            StartRuntime(installation);
            return true;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            SetState(BaseModConnectionState.Error, SafeDetail(error.Message));
            throw;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    private void StartRuntime(PairedInstallation installation)
    {
        _runtime = _runtimeFactory(installation);
        _runtime.StateChanged += OnRuntimeStateChanged;
        _connectionCancellation = new CancellationTokenSource();
        SetState(BaseModConnectionState.Connecting);
        _connectionTask = RunConnectionLoopAsync(_runtime, _connectionCancellation.Token);
    }

    /// <summary>Disconnects this running game process but retains its authorized credential.</summary>
    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _connectionCancellation?.Cancel();
            if (_connectionTask is not null)
            {
                try { await _connectionTask.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
                catch { }
            }
            if (_runtime is not null) _runtime.StateChanged -= OnRuntimeStateChanged;
            _runtime = null;
            _connectionTask = null;
            _connectionCancellation?.Dispose();
            _connectionCancellation = null;
            SetState(BaseModConnectionState.Disconnected);
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    /// <summary>Disconnects and removes the locally protected credential for this game.</summary>
    public async Task ForgetInstallationAsync(CancellationToken cancellationToken = default)
    {
        await DisconnectAsync(cancellationToken).ConfigureAwait(false);
        await _credentialStore.DeleteAsync(_gameId, cancellationToken).ConfigureAwait(false);
    }

    private async Task RunConnectionLoopAsync(BaseModRuntime runtime, CancellationToken cancellationToken)
    {
        var retryDelay = TimeSpan.FromSeconds(2);
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await runtime.RunAsync(cancellationToken).ConfigureAwait(false);
                if (cancellationToken.IsCancellationRequested) break;
                throw new IOException("The Spectrum connection closed unexpectedly.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                SetState(BaseModConnectionState.Reconnecting, SafeDetail(error.Message));
                await Task.Delay(retryDelay, cancellationToken).ConfigureAwait(false);
                retryDelay = TimeSpan.FromSeconds(Math.Min(retryDelay.TotalSeconds * 2, 30));
            }
        }
        SetState(BaseModConnectionState.Disconnected);
    }

    private void OnRuntimeStateChanged(BaseModRuntimeState state)
    {
        if (state == BaseModRuntimeState.Connecting) SetState(BaseModConnectionState.Connecting);
        else if (state == BaseModRuntimeState.Connected) SetState(BaseModConnectionState.Connected);
    }

    private void SetState(BaseModConnectionState state, string? detail = null)
    {
        _snapshot = new BaseModConnectionSnapshot(state, detail);
        try { StateChanged?.Invoke(_snapshot); }
        catch { /* A UI observer must not interrupt connection lifecycle management. */ }
    }

    private static string SafeDetail(string value) =>
        string.IsNullOrWhiteSpace(value) ? "Connection unavailable." : value.Length > 240 ? value[..240] : value;
}
