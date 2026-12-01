using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BepInEx;
using BepInEx.Logging;
using Spectrum.BaseMod.Protocol;
using Spectrum.GameMod.Template;
using UnityEngine;

namespace Spectrum.BaseMod.BepInEx;

/// <summary>
/// Generic BepInEx 5 / Unity entry point for the empty Spectrum mod template.
/// Change GameId, plugin metadata and add only the game-specific handlers when
/// creating a new integration. No gameplay behaviour is included here.
/// </summary>
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class SpectrumBaseModPlugin : BaseUnityPlugin, ISpectrumGameModAdapterHost
{
    public const string PluginGuid = "com.spectrum.basemod.template";
    public const string PluginName = "Spectrum Base Mod Template";
    public const string PluginVersion = "0.2.0-alpha.1";

    // Replace this placeholder with the stable ID registered in Control Center.
    public const string GameId = "spectrum-template";

    private readonly ConcurrentQueue<Action> _mainThreadActions = new();
    private readonly Dictionary<string, JsonFileInstructionResultStore> _resultStores = new(StringComparer.Ordinal);
    private ProtectedFileCredentialStore? _credentialStore;
    private HttpClient? _httpClient;
    private SpectrumGameModTemplate? _template;
    private SpectrumConnectionsMenuModel _menuModel =
        SpectrumConnectionsMenuModel.FromSnapshot(new BaseModConnectionSnapshot(BaseModConnectionState.Disconnected));
    private Rect _windowRect = new(32f, 32f, 390f, 250f);
    private bool _menuVisible;

    public event Action? ToggleRequested;
    public event Action? ConnectRequested;
    public event Action? DisconnectRequested;

    private void Awake()
    {
        _credentialStore = new ProtectedFileCredentialStore(
            Path.Combine(Paths.ConfigPath, "Spectrum", "BaseMod"));
        _httpClient = new HttpClient();
        _template = new SpectrumGameModTemplate(
            this,
            _httpClient,
            GameId,
            PluginVersion);

        Logger.LogInfo(PluginName + " loaded. Press F8 to open Spectrum Connections.");
        _ = ReconnectSavedInstallationAsync();
    }

    private async Task ReconnectSavedInstallationAsync()
    {
        try
        {
            var reconnected = await _template!.InitializeAsync();
            if (!reconnected)
                Logger.LogInfo("No saved Spectrum authorization exists. Open the F8 menu and select Connect to Twitch.");
        }
        catch (Exception error)
        {
            Logger.LogWarning("Spectrum could not restore the saved connection: " + error.Message);
        }
    }

    private void Update()
    {
        while (_mainThreadActions.TryDequeue(out var action))
        {
            try { action(); }
            catch (Exception error) { Logger.LogWarning("Spectrum main-thread action failed: " + error.Message); }
        }

        if (Input.GetKeyDown(KeyCode.F8))
            ToggleRequested?.Invoke();
    }

    private void OnGUI()
    {
        if (_menuVisible)
            _windowRect = GUILayout.Window(731045, _windowRect, DrawConnectionsWindow, "Spectrum Connections");
    }

    private void DrawConnectionsWindow(int windowId)
    {
        GUILayout.Label("Spectrum Base Mod " + PluginVersion);
        GUILayout.Space(6f);
        GUILayout.Label("Twitch account: " + _menuModel.StatusLabel);
        GUILayout.Label(_menuModel.Description);
        GUILayout.Space(10f);

        if (_menuModel.CanConnect && GUILayout.Button(_menuModel.ConnectButtonLabel, GUILayout.Height(32f)))
            ConnectRequested?.Invoke();

        if (_menuModel.CanDisconnect && GUILayout.Button(_menuModel.DisconnectButtonLabel, GUILayout.Height(28f)))
            DisconnectRequested?.Invoke();

        GUILayout.Space(6f);
        GUILayout.Label("Press F8 to close this menu.");
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
    }

    public void SetVisible(bool visible) => _menuVisible = visible;

    public void Render(SpectrumConnectionsMenuModel model) =>
        _menuModel = model ?? throw new ArgumentNullException(nameof(model));

    public void OpenBrowser(Uri authorizationUri) =>
        Application.OpenURL(authorizationUri?.ToString() ?? throw new ArgumentNullException(nameof(authorizationUri)));

    public void DispatchToMainThread(Action action)
    {
        if (action is null) throw new ArgumentNullException(nameof(action));
        _mainThreadActions.Enqueue(action);
    }

    public Task SaveAsync(PairedInstallation installation, CancellationToken cancellationToken = default) =>
        CredentialStore.SaveAsync(installation, cancellationToken);

    public Task<PairedInstallation?> LoadAsync(string gameId, CancellationToken cancellationToken = default) =>
        CredentialStore.LoadAsync(gameId, cancellationToken);

    public Task DeleteAsync(string gameId, CancellationToken cancellationToken = default) =>
        CredentialStore.DeleteAsync(gameId, cancellationToken);

    public IInstructionResultStore CreateInstructionResultStore(InstallationContext installation)
    {
        if (_resultStores.TryGetValue(installation.GameId, out var existing))
            return existing;

        var path = Path.Combine(Paths.ConfigPath, "Spectrum", "BaseMod", installation.GameId, "instruction-results.json");
        var store = new JsonFileInstructionResultStore(path);
        _resultStores.Add(installation.GameId, store);
        return store;
    }

    public IEnumerable<IBaseModInstructionHandler> CreateInstructionHandlers() =>
        Array.Empty<IBaseModInstructionHandler>();

    void IBaseModLogger.Info(string message) => Logger.LogInfo(message);
    void IBaseModLogger.Warning(string message) => Logger.LogWarning(message);
    void IBaseModLogger.Error(string message) => Logger.LogError(message);

    private ProtectedFileCredentialStore CredentialStore =>
        _credentialStore ?? throw new InvalidOperationException("The credential store has not been initialized.");

    private void OnDestroy()
    {
        try { _template?.Dispose(); }
        catch (Exception error) { Logger.LogWarning("Spectrum shutdown reported: " + error.Message); }
        _httpClient?.Dispose();
        foreach (var store in _resultStores.Values) store.Dispose();
        _resultStores.Clear();
    }

    private sealed class ProtectedFileCredentialStore : IInstallationCredentialStore
    {
        private readonly string _directory;

        public ProtectedFileCredentialStore(string directory) => _directory = directory;

        public async Task SaveAsync(PairedInstallation installation, CancellationToken cancellationToken = default)
        {
            EnsureWindows();
            Directory.CreateDirectory(_directory);
            var json = JsonSerializer.Serialize(new StoredInstallation
            {
                GameId = installation.Context.GameId,
                InstallationId = installation.Context.InstallationId,
                BroadcasterUserId = installation.Context.BroadcasterUserId,
                Credential = installation.Credential,
                ConnectUri = installation.ConnectUri.ToString()
            });
            var protectedBytes = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(json),
                optionalEntropy: null,
                scope: DataProtectionScope.CurrentUser);
            await File.WriteAllBytesAsync(GetPath(installation.Context.GameId), protectedBytes, cancellationToken);
        }

        public async Task<PairedInstallation?> LoadAsync(string gameId, CancellationToken cancellationToken = default)
        {
            EnsureWindows();
            var path = GetPath(gameId);
            if (!File.Exists(path)) return null;

            var protectedBytes = await File.ReadAllBytesAsync(path, cancellationToken);
            var clearBytes = ProtectedData.Unprotect(
                protectedBytes,
                optionalEntropy: null,
                scope: DataProtectionScope.CurrentUser);
            var stored = JsonSerializer.Deserialize<StoredInstallation>(Encoding.UTF8.GetString(clearBytes));
            if (stored is null || stored.GameId != gameId ||
                !Uri.TryCreate(stored.ConnectUri, UriKind.Absolute, out var connectUri) ||
                connectUri.Scheme != "wss")
                throw new InvalidDataException("The protected Spectrum installation record is invalid.");

            return new PairedInstallation(
                new InstallationContext
                {
                    GameId = stored.GameId,
                    InstallationId = stored.InstallationId,
                    BroadcasterUserId = stored.BroadcasterUserId
                },
                stored.Credential,
                connectUri);
        }

        public Task DeleteAsync(string gameId, CancellationToken cancellationToken = default)
        {
            var path = GetPath(gameId);
            if (File.Exists(path)) File.Delete(path);
            return Task.CompletedTask;
        }

        private string GetPath(string gameId) => Path.Combine(_directory, gameId + ".credential.dpapi");

        private static void EnsureWindows()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException("This initial BepInEx credential-store adapter currently uses Windows DPAPI.");
        }

        private sealed class StoredInstallation
        {
            public string GameId { get; set; } = string.Empty;
            public string InstallationId { get; set; } = string.Empty;
            public string BroadcasterUserId { get; set; } = string.Empty;
            public string Credential { get; set; } = string.Empty;
            public string ConnectUri { get; set; } = string.Empty;
        }
    }
}
