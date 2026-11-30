namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// Loader-independent transport boundary. Implementations authenticate an already
/// paired installation and expose only instructions routed to that installation.
/// </summary>
public interface IBaseModTransport
{
    Task ConnectAsync(InstallationContext installation, CancellationToken cancellationToken);

    IAsyncEnumerable<InstructionEnvelope> ReadInstructionsAsync(CancellationToken cancellationToken);

    Task SendAcknowledgementAsync(
        InstructionAcknowledgement acknowledgement,
        CancellationToken cancellationToken);

    Task DisconnectAsync(CancellationToken cancellationToken);
}
