namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Runs the shared instruction receive/process/acknowledge loop over a loader- or
/// test-provided transport. It deliberately contains no game APIs or gameplay actions.
/// </summary>
public enum BaseModRuntimeState { Connecting, Connected, Disconnected }

public sealed class BaseModRuntime
{
    private readonly InstallationContext _installation;
    private readonly IBaseModTransport _transport;
    private readonly InstructionProcessor _processor;
    private int _isRunning;

    public event Action<BaseModRuntimeState>? StateChanged;

    public BaseModRuntime(
        InstallationContext installation,
        IBaseModTransport transport,
        InstructionProcessor processor)
    {
        _installation = installation ?? throw new ArgumentNullException(nameof(installation));
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _processor = processor ?? throw new ArgumentNullException(nameof(processor));
    }

    private void PublishState(BaseModRuntimeState state)
    {
        try { StateChanged?.Invoke(state); }
        catch { /* Observers must not interrupt transport cleanup or delivery. */ }
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.CompareExchange(ref _isRunning, 1, 0) != 0)
            throw new InvalidOperationException("The base mod runtime is already running.");

        var connected = false;
        try
        {
            PublishState(BaseModRuntimeState.Connecting);
            await _transport.ConnectAsync(_installation, cancellationToken).ConfigureAwait(false);
            connected = true;
            PublishState(BaseModRuntimeState.Connected);

            await foreach (var instruction in _transport
                .ReadInstructionsAsync(cancellationToken)
                .WithCancellation(cancellationToken)
                .ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var acknowledgement = await _processor
                    .ProcessAsync(instruction, cancellationToken)
                    .ConfigureAwait(false);

                await _transport
                    .SendAcknowledgementAsync(acknowledgement, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            try
            {
                if (connected)
                    await _transport.DisconnectAsync(CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                PublishState(BaseModRuntimeState.Disconnected);
                Volatile.Write(ref _isRunning, 0);
            }
        }
    }
}
