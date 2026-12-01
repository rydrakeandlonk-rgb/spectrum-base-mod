using System.Text.Json;

namespace Spectrum.BaseMod.Protocol;

/// <summary>
/// File-backed bounded acknowledgement store. The loader adapter supplies a
/// private per-installation data path; this class stores no pairing credentials.
/// Use one store instance per installation process.
/// </summary>
public sealed class JsonFileInstructionResultStore : IInstructionResultStore, IDisposable
{
    public const int DefaultMaximumRecords = 256;
    private const long MaximumStoreBytes = 5 * 1024 * 1024;

    private readonly string _filePath;
    private readonly int _maximumRecords;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Dictionary<string, InstructionAcknowledgement>? _records;
    private bool _disposed;

    public JsonFileInstructionResultStore(string filePath, int maximumRecords = DefaultMaximumRecords)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("A result-store path is required.", nameof(filePath));
        if (maximumRecords < 1 || maximumRecords > 4096)
            throw new ArgumentOutOfRangeException(nameof(maximumRecords));

        _filePath = Path.GetFullPath(filePath);
        _maximumRecords = maximumRecords;
    }

    public async Task<InstructionAcknowledgement?> GetCompletedAsync(
        string instructionId,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
            return _records!.TryGetValue(instructionId, out var acknowledgement)
                ? acknowledgement
                : null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveCompletedAsync(
        InstructionAcknowledgement acknowledgement,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        if (acknowledgement is null)
            throw new ArgumentNullException(nameof(acknowledgement));
        if (!IsValidAcknowledgement(acknowledgement))
            throw new ArgumentException("Only valid instruction acknowledgements can be stored.", nameof(acknowledgement));

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);

            var updated = new Dictionary<string, InstructionAcknowledgement>(_records!, StringComparer.Ordinal)
            {
                [acknowledgement.InstructionId] = acknowledgement
            };

            var bounded = updated.Values
                .OrderByDescending(item => item.HandledAt)
                .Take(_maximumRecords)
                .ToDictionary(item => item.InstructionId, item => item, StringComparer.Ordinal);

            await PersistAsync(bounded, cancellationToken).ConfigureAwait(false);
            _records = bounded;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        if (_records is not null)
            return;

        if (!File.Exists(_filePath))
        {
            _records = new Dictionary<string, InstructionAcknowledgement>(StringComparer.Ordinal);
            return;
        }

        var info = new FileInfo(_filePath);
        if (info.Length > MaximumStoreBytes)
            throw new InvalidDataException("Instruction result store exceeds the 5 MiB safety limit.");

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken).ConfigureAwait(false);
        var loaded = JsonSerializer.Deserialize<List<InstructionAcknowledgement>>(json)
            ?? throw new InvalidDataException("Instruction result store is empty or invalid.");

        if (loaded.Count > _maximumRecords ||
            loaded.Any(item => item is null || !IsValidAcknowledgement(item)) ||
            loaded.Select(item => item.InstructionId).Distinct(StringComparer.Ordinal).Count() != loaded.Count)
            throw new InvalidDataException("Instruction result store contains invalid or excessive records.");

        _records = loaded.ToDictionary(item => item.InstructionId, item => item, StringComparer.Ordinal);
    }

    private async Task PersistAsync(
        Dictionary<string, InstructionAcknowledgement> records,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (string.IsNullOrEmpty(directory))
            throw new InvalidOperationException("Instruction result store requires a parent directory.");

        Directory.CreateDirectory(directory);
        var temporaryPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(records.Values.OrderBy(item => item.HandledAt));
            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaximumStoreBytes)
                throw new InvalidDataException("Instruction result store would exceed the 5 MiB safety limit.");

            await File.WriteAllTextAsync(temporaryPath, json, cancellationToken).ConfigureAwait(false);
            if (File.Exists(_filePath))
                File.Replace(temporaryPath, _filePath, null);
            else
                File.Move(temporaryPath, _filePath);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static bool IsValidAcknowledgement(InstructionAcknowledgement acknowledgement) =>
        IsSafeInstructionId(acknowledgement.InstructionId) &&
        new[] { "handled", "rejected", "failed" }.Contains(acknowledgement.Status, StringComparer.Ordinal) &&
        InstructionValidator.IsValidInstructionType(acknowledgement.Handler) &&
        acknowledgement.HandledAt != default &&
        (acknowledgement.Message is null || acknowledgement.Message.Length <= 240);

    private static bool IsSafeInstructionId(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length <= 128 &&
        value.All(character => char.IsLetterOrDigit(character) ||
            character is '-' or '_' or ':' or '.');

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(JsonFileInstructionResultStore));
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _gate.Dispose();
    }
}
