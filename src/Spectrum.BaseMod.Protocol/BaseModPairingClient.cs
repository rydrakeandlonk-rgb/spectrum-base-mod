using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Coordinates the mod-initiated pairing handshake with the shared Game Mods Worker.
/// The caller is responsible for displaying the one-time code and securely persisting
/// the returned credential using a loader-specific credential store.
/// </summary>
public sealed class BaseModPairingClient
{
    private readonly HttpClient _httpClient;
    private readonly Uri _workerBaseUri;
    private readonly TimeSpan _pollInterval;
    private readonly Uri _controlCenterBaseUri;

    /// <summary>Creates a pairing client for the shared Game Mods Worker.</summary>
    public BaseModPairingClient(HttpClient httpClient, Uri workerBaseUri, TimeSpan? pollInterval = null, Uri? controlCenterBaseUri = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _workerBaseUri = workerBaseUri ?? throw new ArgumentNullException(nameof(workerBaseUri));
        if (_workerBaseUri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("The Game Mods Worker URI must use HTTPS.", nameof(workerBaseUri));
        _pollInterval = pollInterval ?? TimeSpan.FromSeconds(8);
        _controlCenterBaseUri = controlCenterBaseUri ?? new Uri("https://spectrum-control-center.rydrakeandlonk.workers.dev/");
        if (_controlCenterBaseUri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("The Control Center URI must use HTTPS.", nameof(controlCenterBaseUri));
        if (_pollInterval < TimeSpan.FromMilliseconds(250) || _pollInterval > TimeSpan.FromSeconds(15))
            throw new ArgumentOutOfRangeException(nameof(pollInterval));
    }

    /// <summary>Starts a pairing request, displays its code, and waits for one-time credential delivery.</summary>
    public async Task<PairedInstallation> PairAsync(
        string gameId,
        string adapterVersion,
        Action<Uri> openAuthorizationPage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(gameId)) throw new ArgumentException("A game ID is required.", nameof(gameId));
        if (openAuthorizationPage is null) throw new ArgumentNullException(nameof(openAuthorizationPage));

        var installationId = Guid.NewGuid().ToString("D");
        var startPayload = JsonSerializer.Serialize(new
        {
            game_id = gameId,
            installation_id = installationId,
            protocol_version = 1,
            adapter_version = adapterVersion ?? string.Empty
        });

        using var startResponse = await _httpClient.PostAsync(
            new Uri(_workerBaseUri, "/pair/base-mod/start"),
            new StringContent(startPayload, Encoding.UTF8, "application/json"),
            cancellationToken).ConfigureAwait(false);

        var startJson = await startResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!startResponse.IsSuccessStatusCode)
            throw CreateWorkerException(startResponse.StatusCode, startJson, "Could not start Base Mod pairing.");

        using var startDocument = JsonDocument.Parse(startJson);
        var startRoot = startDocument.RootElement;
        var pairingCode = ReadRequiredString(startRoot, "pairing_code");
        if (!System.Text.RegularExpressions.Regex.IsMatch(pairingCode, "^[A-HJ-NP-Z2-9]{8}$"))
            throw new InvalidOperationException("The pairing service returned an invalid pairing code.");
        var responseInstallationId = ReadRequiredString(startRoot, "installation_id");
        if (!string.Equals(responseInstallationId, installationId, StringComparison.Ordinal))
            throw new InvalidOperationException("The pairing service returned a different installation identity.");

        if (!DateTimeOffset.TryParse(ReadRequiredString(startRoot, "expires_at"), out var expiresAt))
            throw new InvalidOperationException("The pairing service returned an invalid pairing expiry.");
        if (!Uri.TryCreate(ReadRequiredString(startRoot, "connect_url"), UriKind.Absolute, out var connectUri) ||
            connectUri.Scheme != "wss" ||
            !string.Equals(connectUri.Host, _workerBaseUri.Host, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The pairing service returned an invalid WebSocket URL.");

        var authorizationUri = new Uri(_controlCenterBaseUri, "/mod-connect/authorize?pairing_code=" + Uri.EscapeDataString(pairingCode));
        openAuthorizationPage(authorizationUri);

        var resultUri = new Uri(_workerBaseUri, "/pair/base-mod/result/" + Uri.EscapeDataString(installationId));
        while (DateTimeOffset.UtcNow < expiresAt)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resultPayload = JsonSerializer.Serialize(new { pairing_code = pairingCode });
            using var resultResponse = await _httpClient.PostAsync(
                resultUri,
                new StringContent(resultPayload, Encoding.UTF8, "application/json"),
                cancellationToken).ConfigureAwait(false);
            var resultJson = await resultResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (resultResponse.StatusCode == HttpStatusCode.Accepted)
            {
                await Task.Delay(_pollInterval, cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (resultResponse.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var retryDelay = resultResponse.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(60);
                if (retryDelay < TimeSpan.FromSeconds(1)) retryDelay = TimeSpan.FromSeconds(1);
                if (retryDelay > TimeSpan.FromMinutes(2)) retryDelay = TimeSpan.FromMinutes(2);
                await Task.Delay(retryDelay, cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (resultResponse.StatusCode == HttpStatusCode.Gone)
                throw CreateWorkerException(resultResponse.StatusCode, resultJson, "The pairing request expired.");

            if (!resultResponse.IsSuccessStatusCode)
                throw CreateWorkerException(resultResponse.StatusCode, resultJson, "Could not retrieve the paired installation credential.");

            using var resultDocument = JsonDocument.Parse(resultJson);
            var resultRoot = resultDocument.RootElement;
            if (!string.Equals(ReadRequiredString(resultRoot, "status"), "paired", StringComparison.Ordinal))
                throw new InvalidOperationException("The pairing service returned an unexpected result status.");

            var pairedInstallationId = ReadRequiredString(resultRoot, "installation_id");
            var credential = ReadRequiredString(resultRoot, "credential");
            var broadcasterUserId = ReadRequiredString(resultRoot, "broadcaster_user_id");
            if (!broadcasterUserId.All(char.IsDigit) || broadcasterUserId.Length > 30)
                throw new InvalidOperationException("The pairing service returned an invalid broadcaster identity.");
            if (!string.Equals(pairedInstallationId, installationId, StringComparison.Ordinal))
                throw new InvalidOperationException("The pairing result does not match this installation.");

            return new PairedInstallation(
                new InstallationContext
                {
                    GameId = gameId,
                    InstallationId = installationId,
                    BroadcasterUserId = broadcasterUserId
                },
                credential,
                connectUri);
        }

        throw new TimeoutException("The Base Mod pairing code expired before approval.");
    }

    private static string ReadRequiredString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property) ||
            property.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(property.GetString()))
            throw new InvalidOperationException("The pairing service response is missing " + name + ".");
        return property.GetString()!;
    }

    private static Exception CreateWorkerException(HttpStatusCode statusCode, string body, string fallback)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                return new InvalidOperationException(error.GetString());
        }
        catch (JsonException) { }
        return new HttpRequestException(fallback + " HTTP " + (int)statusCode + ".");
    }
}

public sealed class PairingCodeInfo
{
    /// <summary>Creates display information for a one-time pairing code.</summary>
    public PairingCodeInfo(string installationId, string code, DateTimeOffset expiresAt)
    {
        InstallationId = installationId;
        Code = code;
        ExpiresAt = expiresAt;
    }

    /// <summary>Persistent installation identifier created by the pairing client.</summary>
    public string InstallationId { get; }
    /// <summary>Short-lived code the user enters in Control Center.</summary>
    public string Code { get; }
    /// <summary>UTC expiry of the pairing request.</summary>
    public DateTimeOffset ExpiresAt { get; }
}

/// <summary>Paired identity plus its one-time-issued installation credential.</summary>
public sealed class PairedInstallation
{
    /// <summary>Creates a paired installation result.</summary>
    public PairedInstallation(InstallationContext context, string credential, Uri connectUri)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Credential = string.IsNullOrWhiteSpace(credential) ? throw new ArgumentException("A credential is required.", nameof(credential)) : credential;
        ConnectUri = connectUri ?? throw new ArgumentNullException(nameof(connectUri));
    }

    /// <summary>Server-approved installation identity.</summary>
    public InstallationContext Context { get; }
    /// <summary>One-time-issued installation credential; store securely and never log.</summary>
    public string Credential { get; }
    /// <summary>Authenticated WebSocket endpoint returned by the Game Mods Worker.</summary>
    public Uri ConnectUri { get; }
}

/// <summary>
/// Adapter boundary for secure local credential persistence. Implement this with
/// the game's supported private configuration/secret storage; never use chat logs.
/// </summary>
public interface IInstallationCredentialStore
{
    /// <summary>Stores the paired installation using loader-appropriate protected storage.</summary>
    Task SaveAsync(PairedInstallation installation, CancellationToken cancellationToken = default);
    /// <summary>Loads a previously paired installation, or null when none is stored.</summary>
    Task<PairedInstallation?> LoadAsync(string gameId, CancellationToken cancellationToken = default);
    /// <summary>Deletes the stored installation credential for the specified game.</summary>
    Task DeleteAsync(string gameId, CancellationToken cancellationToken = default);
}
