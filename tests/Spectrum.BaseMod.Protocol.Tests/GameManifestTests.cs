using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class GameManifestTests
{
    [Fact]
    public void ValidManifestPassesValidation()
    {
        var manifest = new GameManifest
        {
            GameId = "example-game",
            DisplayName = "Example Game",
            ModName = "Spectrum Example Game",
            RepositoryUrl = "https://github.com/example/spectrum-example-game",
            LoaderProfile = "bepinex-5",
            ModVersion = "0.1.0",
            Protocol = new GameProtocolSupport { Minimum = 1, Maximum = 1 }
        };

        Assert.Empty(GameManifestValidator.Validate(manifest));
    }

    [Theory]
    [InlineData("Example-Game")]
    [InlineData("-example")]
    [InlineData("example-")]
    [InlineData("example_game")]
    public void InvalidGameIdsAreRejected(string gameId)
    {
        var manifest = ValidManifest();
        manifest.GameId = gameId;

        Assert.Contains("invalid_game_id", GameManifestValidator.Validate(manifest));
    }

    [Theory]
    [InlineData("http://github.com/example/repo")]
    [InlineData("not-a-url")]
    public void NonHttpsRepositoryUrlsAreRejected(string repositoryUrl)
    {
        var manifest = ValidManifest();
        manifest.RepositoryUrl = repositoryUrl;

        Assert.Contains("repository_url_must_be_https", GameManifestValidator.Validate(manifest));
    }

    [Fact]
    public void InvalidProtocolRangeIsRejected()
    {
        var manifest = ValidManifest();
        manifest.Protocol = new GameProtocolSupport { Minimum = 2, Maximum = 1 };

        Assert.Contains("invalid_protocol_range", GameManifestValidator.Validate(manifest));
    }

    [Fact]
    public void NullManifestIsRejected()
    {
        Assert.Contains("manifest_required", GameManifestValidator.Validate(null));
    }

    private static GameManifest ValidManifest() => new()
    {
        GameId = "example-game",
        DisplayName = "Example Game",
        ModName = "Spectrum Example Game",
        RepositoryUrl = "https://github.com/example/spectrum-example-game",
        LoaderProfile = "bepinex-5",
        ModVersion = "0.1.0",
        Protocol = new GameProtocolSupport { Minimum = 1, Maximum = 1 }
    };
}
