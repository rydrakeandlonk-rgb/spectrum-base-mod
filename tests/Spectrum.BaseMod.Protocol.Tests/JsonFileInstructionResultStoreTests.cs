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
    public async Task StorePersistsRejectedAndFailedAcknowledgementsForIdempotentDispatch()
    {
        var path = NewStorePath();
        try
        {
            using (var store = new JsonFileInstructionResultStore(path))
            {
                var rejected = CreateAcknowledgement("rejected-1");
                rejected.Status = "rejected";
                rejected.Handler = "game.spawn";
                rejected.ReasonCode = "unsupported_target";
                await store.SaveCompletedAsync(rejected, CancellationToken.None);

                var failed = CreateAcknowledgement("failed-1");
                failed.Status = "failed";
                failed.Handler = "game.spawn";
                failed.ReasonCode = "handler_exception";
                await store.SaveCompletedAsync(failed, CancellationToken.None);
            }

            using var reopened = new JsonFileInstructionResultStore(path);
            Assert.Equal("rejected", (await reopened.GetCompletedAsync("rejected-1", CancellationToken.None))!.Status);
            Assert.Equal("failed", (await reopened.GetCompletedAsync("failed-1", CancellationToken.None))!.Status);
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
