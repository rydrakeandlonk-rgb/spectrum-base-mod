using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Spectrum.BaseMod.Protocol;

internal static class Program
{
    private const string DefaultWorkerUrl = "https://spectrum-game-mods.rydrakeandlonk.workers.dev/";

    private static async Task<int> Main(string[] args)
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.Error.WriteLine("The logging harness currently uses Windows DPAPI for protected credential storage.");
            return 2;
        }

        var gameId = ReadOption(args, "--game-id") ?? "base-mod-test";
        var workerUrl = ReadOption(args, "--worker-url") ?? DefaultWorkerUrl;
        var forceAuthorization = args.Contains("--force-authorize", StringComparer.OrdinalIgnoreCase) || args.Contains("--force-pair", StringComparer.OrdinalIgnoreCase);
        var forget = args.Contains("--forget", StringComparer.OrdinalIgnoreCase);
        if (!Uri.TryCreate(workerUrl, UriKind.Absolute, out var workerUri) || workerUri.Scheme != Uri.UriSchemeHttps)
        {
            Console.Error.WriteLine("--worker-url must be an absolute HTTPS URL.");
            return 2;
        }

        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Spectrum",
            "BaseModLoggingHarness");
        var credentialStore = new DpapiCredentialStore(root);
        if (forget || forceAuthorization)
            await credentialStore.DeleteAsync(gameId);

        if (forget)
        {
            Console.WriteLine("Saved installation credential deleted.");
            return 0;
        }

        PairedInstallation? installation = await credentialStore.LoadAsync(gameId);
        if (installation is null)
        {
            Console.WriteLine("No authorized installation is stored for " + gameId + ".");
            Console.WriteLine("Starting Spectrum browser authorization…");
            using var http = new HttpClient();
            var authorizationClient = new BaseModAuthorizationClient(http, workerUri);
            installation = await authorizationClient.AuthorizeAsync(
                gameId,
                "0.1.0-harness",
                authorizationUri =>
                {
                    Console.WriteLine();
                    Console.WriteLine("Opening Spectrum Control Center in your browser…");
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = authorizationUri.ToString(),
                        UseShellExecute = true
                    });
                    Console.WriteLine("Authorize the game in Control Center. This window will connect automatically.");
                    Console.WriteLine();
                });
            await credentialStore.SaveAsync(installation);
            Console.WriteLine("Authorization complete. The installation credential is protected with Windows DPAPI.");
        }
        else
        {
            Console.WriteLine("Loaded protected installation for " + installation.Context.GameId + ".");
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        var resultPath = Path.Combine(root, gameId, "instruction-results.json");
        using var resultStore = new JsonFileInstructionResultStore(resultPath);
        using var transport = new WebSocketBaseModTransport(installation);
        var processor = new InstructionProcessor(installation.Context, resultStore, new ConsoleLogger());
        var runtime = new BaseModRuntime(installation.Context, transport, processor);

        Console.WriteLine("Connecting to Spectrum Game Mods Worker…");
        Console.WriteLine("This harness handles diagnostic.log instructions only. Press Ctrl+C to disconnect.");
        try
        {
            await runtime.RunAsync(cancellation.Token);
            Console.WriteLine("The server closed the Base Mod session.");
            return 0;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Console.WriteLine("Disconnect requested.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("Base Mod logging harness failed: " + error.Message);
            return 1;
        }
    }

    private static string? ReadOption(string[] args, string name)
    {
        for (var index = 0; index < args.Length - 1; index++)
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
                return args[index + 1];
        return null;
    }

    private sealed class ConsoleLogger : IBaseModLogger
    {
        public void Info(string message) => Console.WriteLine("[INFO] " + message);
        public void Warning(string message) => Console.WriteLine("[WARN] " + message);
        public void Error(string message) => Console.Error.WriteLine("[ERROR] " + message);
    }

    private sealed class DpapiCredentialStore : IInstallationCredentialStore
    {
        private readonly string _root;

        public DpapiCredentialStore(string root) => _root = root;

        public async Task SaveAsync(PairedInstallation installation, CancellationToken cancellationToken = default)
        {
            var directory = Path.Combine(_root, installation.Context.GameId);
            Directory.CreateDirectory(directory);
            var path = GetPath(installation.Context.GameId);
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
            await File.WriteAllBytesAsync(path, protectedBytes, cancellationToken);
        }

        public async Task<PairedInstallation?> LoadAsync(string gameId, CancellationToken cancellationToken = default)
        {
            var path = GetPath(gameId);
            if (!File.Exists(path)) return null;
            var protectedBytes = await File.ReadAllBytesAsync(path, cancellationToken);
            var clearBytes = ProtectedData.Unprotect(
                protectedBytes,
                optionalEntropy: null,
                scope: DataProtectionScope.CurrentUser);
            var stored = JsonSerializer.Deserialize<StoredInstallation>(Encoding.UTF8.GetString(clearBytes));
            if (stored is null || stored.GameId != gameId || !Uri.TryCreate(stored.ConnectUri, UriKind.Absolute, out var connectUri))
                throw new InvalidDataException("The protected installation record is invalid.");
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

        private string GetPath(string gameId) => Path.Combine(_root, gameId + ".credential.dpapi");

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
