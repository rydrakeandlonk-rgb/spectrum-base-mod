using System.Text.Json.Serialization;

namespace Spectrum.BaseMod.Protocol;

/// <summary>Public, non-secret metadata used to register a game integration.</summary>
public sealed class GameManifest
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;
    [JsonPropertyName("game_id")]
    public string GameId { get; set; } = string.Empty;
    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;
    [JsonPropertyName("mod_name")]
    public string ModName { get; set; } = string.Empty;
    [JsonPropertyName("repository_url")]
    public string RepositoryUrl { get; set; } = string.Empty;
    [JsonPropertyName("loader_profile")]
    public string LoaderProfile { get; set; } = string.Empty;
    [JsonPropertyName("game_version")]
    public string? GameVersion { get; set; }
    [JsonPropertyName("mod_version")]
    public string ModVersion { get; set; } = "0.1.0";
    [JsonPropertyName("protocol")]
    public GameProtocolSupport Protocol { get; set; } = new();
}

public sealed class GameProtocolSupport
{
    [JsonPropertyName("minimum")]
    public int Minimum { get; set; } = 1;
    [JsonPropertyName("maximum")]
    public int Maximum { get; set; } = 1;
}

public static class GameManifestValidator
{
    public static IReadOnlyList<string> Validate(GameManifest? manifest)
    {
        var errors = new List<string>();
        if (manifest is null)
            return new[] { "manifest_required" };

        if (manifest.SchemaVersion != 1)
            errors.Add("unsupported_manifest_schema");
        if (!IsGameId(manifest.GameId))
            errors.Add("invalid_game_id");
        if (!HasLength(manifest.DisplayName, 2, 80))
            errors.Add("invalid_display_name");
        if (!HasLength(manifest.ModName, 2, 80))
            errors.Add("invalid_mod_name");
        if (!Uri.TryCreate(manifest.RepositoryUrl, UriKind.Absolute, out var repositoryUri) ||
            repositoryUri.Scheme != Uri.UriSchemeHttps)
            errors.Add("repository_url_must_be_https");
        if (!IsProfileId(manifest.LoaderProfile))
            errors.Add("invalid_loader_profile");
        if (!IsVersionLabel(manifest.ModVersion))
            errors.Add("invalid_mod_version");
        if (manifest.GameVersion is not null && !IsVersionLabel(manifest.GameVersion))
            errors.Add("invalid_game_version");
        if (manifest.Protocol is null ||
            manifest.Protocol.Minimum < 1 ||
            manifest.Protocol.Maximum < manifest.Protocol.Minimum ||
            manifest.Protocol.Maximum > 1000)
            errors.Add("invalid_protocol_range");

        return errors;
    }

    private static bool HasLength(string? value, int minimum, int maximum) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length >= minimum && value.Length <= maximum;

    private static bool IsGameId(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 64 &&
        value[0] != '-' && value[^1] != '-' &&
        value.All(c => char.IsLower(c) || char.IsDigit(c) || c == '-');

    private static bool IsProfileId(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 48 &&
        value.All(c => char.IsLower(c) || char.IsDigit(c) || c is '-' or '_') &&
        value[0] != '-' && value[0] != '_';

    private static bool IsVersionLabel(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 32 &&
        value.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '+');
}
