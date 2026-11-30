using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Concrete WebSocket transport for the shared Spectrum Game Mods Worker.
/// It validates the authenticated session.ready identity before exposing instructions.
/// </summary>
public sealed class WebSocketBaseModTransport : IBaseModTransport, IDisposable
{
    private readonly PairedInstallation _installation;
    private readonly TimeSpan _heartbeatInterval;
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private ClientWebSocket? _socket;
    private CancellationTokenSource? _heartbeatCancellation;
    private Task? _heartbeatTask;
    private string? _sessionId;
    private int _disposed;

    /// <summary>Creates a WebSocket transport for a paired installation.</summary>
    public WebSocketBaseModTransport(PairedInstallation installation, TimeSpan? heartbeatInterval = null)
    {
        _installation = installation ?? throw new ArgumentNullException(nameof(installation));
        _heartbeatInterval = heartbeatInterval ?? TimeSpan.FromSeconds(20);
        if (_heartbeatInterval < TimeSpan.FromSeconds(5) || _heartbeatInterval > TimeSpan.FromMinutes(2))
            throw new ArgumentOutOfRangeException(nameof(heartbeatInterval));
    }

    /// <summary>Connects and validates the server-approved installation identity.</summary>
    public async Task ConnectAsync(InstallationContext installation, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        if (_socket is not null) throw new InvalidOperationException("The Base Mod transport is already connected.");
        if (!MatchesInstallation(installation))
            throw new InvalidOperationException("The transport credential does not match the requested installation.");

        var socket = new ClientWebSocket();
        socket.Options.SetRequestHeader("Authorization", "Bearer " + _installation.Credential);
        socket.Options.AddSubProtocol("spectrum-base-mod");
        var sessionId = Guid.NewGuid().ToString("D");
        var builder = new UriBuilder(_installation.ConnectUri)
        {
            Query = "session_id=" + Uri.EscapeDataString(sessionId)
        };

        try
        {
            await socket.ConnectAsync(builder.Uri, cancellationToken).ConfigureAwait(false);
            var readyJson = await ReceiveTextMessageAsync(socket, cancellationToken).ConfigureAwait(false);
            if (readyJson is null) throw new WebSocketException("The server closed before session.ready.");
            ValidateSessionReady(readyJson, installation, sessionId);
            _socket = socket;
            _sessionId = sessionId;
            _heartbeatCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(_heartbeatCancellation.Token), CancellationToken.None);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Streams instruction envelopes from the authenticated WebSocket session.</summary>
    public async IAsyncEnumerable<InstructionEnvelope> ReadInstructionsAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var socket = _socket ?? throw new InvalidOperationException("The Base Mod transport is not connected.");
        while (socket.State == WebSocketState.Open)
        {
            var message = await ReceiveTextMessageAsync(socket, cancellationToken).ConfigureAwait(false);
            if (message is null) yield break;
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            var type = root.TryGetProperty("type", out var typeProperty) ? typeProperty.GetString() : null;
            switch (type)
            {
                case "instruction":
                    yield return InstructionJson.DeserializeInstruction(message);
                    break;
                case "session.pong":
                case "instruction.ack.received":
                    break;
                case "session.error":
                    var error = root.TryGetProperty("message", out var messageProperty) ? messageProperty.GetString() : null;
                    throw new WebSocketException(error ?? "The Base Mod session reported an error.");
                default:
                    // Unknown server frames are ignored for forward-compatible protocol evolution.
                    break;
            }
        }
    }

    /// <summary>Sends a protocol acknowledgement for a processed instruction.</summary>
    public Task SendAcknowledgementAsync(
        InstructionAcknowledgement acknowledgement,
        CancellationToken cancellationToken)
    {
        if (acknowledgement is null) throw new ArgumentNullException(nameof(acknowledgement));
        return SendTextAsync(InstructionJson.SerializeAcknowledgement(acknowledgement), cancellationToken);
    }

    /// <summary>Stops heartbeats and closes the active WebSocket connection.</summary>
    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        var heartbeatCancellation = _heartbeatCancellation;
        _heartbeatCancellation = null;
        heartbeatCancellation?.Cancel();
        if (_heartbeatTask is not null)
        {
            try { await _heartbeatTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (WebSocketException) { }
            catch { }
            _heartbeatTask = null;
        }
        heartbeatCancellation?.Dispose();

        var socket = _socket;
        _socket = null;
        _sessionId = null;
        if (socket is null) return;
        try
        {
            if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Base Mod disconnect", cancellationToken).ConfigureAwait(false);
        }
        catch (WebSocketException) { }
        finally { socket.Dispose(); }
    }

    /// <summary>Releases the WebSocket, heartbeat task and send semaphore.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try { DisconnectAsync(CancellationToken.None).GetAwaiter().GetResult(); }
        catch { }
        _sendGate.Dispose();
    }

    private bool MatchesInstallation(InstallationContext installation) =>
        installation is not null &&
        string.Equals(installation.GameId, _installation.Context.GameId, StringComparison.Ordinal) &&
        string.Equals(installation.InstallationId, _installation.Context.InstallationId, StringComparison.Ordinal) &&
        string.Equals(installation.BroadcasterUserId, _installation.Context.BroadcasterUserId, StringComparison.Ordinal);

    private static void ValidateSessionReady(string json, InstallationContext installation, string sessionId)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        string Read(string name) =>
            root.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String
                ? property.GetString() ?? string.Empty
                : string.Empty;
        if (Read("type") != "session.ready" ||
            !root.TryGetProperty("protocol_version", out var version) || version.GetInt32() != 1 ||
            Read("game_id") != installation.GameId ||
            Read("installation_id") != installation.InstallationId ||
            Read("broadcaster_user_id") != installation.BroadcasterUserId ||
            Read("session_id") != sessionId)
            throw new WebSocketException("The authenticated Base Mod session identity did not match this installation.");
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                await Task.Delay(_heartbeatInterval, cancellationToken).ConfigureAwait(false);
                var ping = JsonSerializer.Serialize(new
                {
                    type = "session.ping",
                    ping_id = Guid.NewGuid().ToString("D")
                });
                await SendTextAsync(ping, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch
        {
            // Wake the receive loop so the runtime can enter its normal cleanup path.
            try { _socket?.Abort(); } catch { }
            throw;
        }
    }

    private async Task SendTextAsync(string message, CancellationToken cancellationToken)
    {
        var socket = _socket ?? throw new InvalidOperationException("The Base Mod transport is not connected.");
        var bytes = Encoding.UTF8.GetBytes(message);
        if (bytes.Length > InstructionJson.MaximumMessageBytes)
            throw new WebSocketException("The Base Mod protocol message exceeds the configured size limit.");
        await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (socket.State != WebSocketState.Open) throw new WebSocketException("The Base Mod WebSocket is not open.");
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
        }
        finally { _sendGate.Release(); }
    }

    private static async Task<string?> ReceiveTextMessageAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        var buffer = new byte[4096];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close) return null;
            if (result.MessageType != WebSocketMessageType.Text)
                throw new WebSocketException("Only text protocol frames are supported.");
            stream.Write(buffer, 0, result.Count);
            if (stream.Length > InstructionJson.MaximumMessageBytes)
                throw new WebSocketException("The server protocol message exceeds the configured size limit.");
        } while (!result.EndOfMessage);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(WebSocketBaseModTransport));
    }
}
