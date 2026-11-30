using System.Text;
using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class JsonFileInstructionResultStoreTests
{
    [Fact]
    public async Task CompletedAcknowledgementSurvivesStoreRecreation()
    {
        var path = NewStorePath();
        try
        {
            var acknowledgement = CreateAcknowledgement("persisted-1");
            using (var first = new JsonFileInstructionResultStore(path))
                await first.SaveCompletedAsync(acknowledgement, CancellationToken.None);

            using var second = new JsonFileInstructionResultStore(path);
            var loaded = await second.GetCompletedAsync("persisted-1", CancellationToken.None);

            Assert.NotNull(loaded);
            Assert.Equal("handled", loaded!.Status);
            Assert.Equal("diagnostic.log", loaded.Handler);
        }
        finally
        {
            DeleteStore(path);
        }
    }

    [Fact]
    public async Task StoreRetainsOnlyConfiguredNumberOfRecentResults()
    {
        var path = NewStorePath();
        try
        {
            using (var store = new JsonFileInstructionResultStore(path, maximumRecords: 2))
            {
                await store.SaveCompletedAsync(CreateAcknowledgement("old"), CancellationToken.None);
                await store.SaveCompletedAsync(CreateAcknowledgement("middle"), CancellationToken.None);
                await store.SaveCompletedAsync(CreateAcknowledgement("new"), CancellationToken.None);
            }

            using var reopened = new JsonFileInstructionResultStore(path, maximumRecords: 2);
            Assert.Null(await reopened.GetCompletedAsync("old", CancellationToken.None));
            Assert.NotNull(await reopened.GetCompletedAsync("middle", CancellationToken.None));
            Assert.NotNull(await reopened.GetCompletedAsync("new", CancellationToken.None));
        }
        finally
        {
            DeleteStore(path);
        }
    }

    [Fact]
    public async Task StoreRejectsNonHandledAcknowledgements()
    {
        var path = NewStorePath();
        try
        {
            using var store = new JsonFileInstructionResultStore(path);
            var acknowledgement = CreateAcknowledgement("not-handled");
            acknowledgement.Status = "rejected";

            await Assert.ThrowsAsync<ArgumentException>(
                () => store.SaveCompletedAsync(acknowledgement, CancellationToken.None));
        }
        finally
        {
            DeleteStore(path);
        }
    }

    [Fact]
    public async Task CorruptStoreFailsClosedInsteadOfSilentlyDiscardingDeduplicationState()
    {
        var path = NewStorePath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, "{ definitely not valid JSON");

            using var store = new JsonFileInstructionResultStore(path);
            await Assert.ThrowsAsync<System.Text.Json.JsonException>(
                () => store.GetCompletedAsync("any", CancellationToken.None));
        }
        finally
        {
            DeleteStore(path);
        }
    }

    private static InstructionAcknowledgement CreateAcknowledgement(string id) => new()
    {
        InstructionId = id,
        Status = "handled",
        Handler = "diagnostic.log",
        HandledAt = DateTimeOffset.UtcNow.AddTicks(id.Length)
    };

    private static string NewStorePath() =>
        Path.Combine(Path.GetTempPath(), "spectrum-base-mod-tests", Guid.NewGuid().ToString("N"), "results.json");

    private static void DeleteStore(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}
