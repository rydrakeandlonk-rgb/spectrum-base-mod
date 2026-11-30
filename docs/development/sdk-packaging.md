# SDK Packaging and Consumption

**Current package:** `Spectrum.BaseMod.Protocol 0.1.0-alpha.1`  
**Status:** CI artifact only; not published to NuGet.

## Build locally

From the repository root:

```sh
dotnet pack src/Spectrum.BaseMod.Protocol/Spectrum.BaseMod.Protocol.csproj --configuration Release --output artifacts
```

The package targets .NET Standard 2.1 and contains the loader-independent protocol/runtime library. It does not contain a loader bootstrap or game-specific adapter.

## CI artifact

The GitHub Actions workflow runs restore, build, all tests, then `dotnet pack`. It uploads:

- `Spectrum.BaseMod.Protocol.0.1.0-alpha.1.nupkg`
- `Spectrum.BaseMod.Protocol.0.1.0-alpha.1.snupkg` (symbols, if emitted by the SDK)

The artifact is retained for 30 days. Download it from the successful workflow run's Artifacts section.

## Consume from a generated game project

For early local testing, use a project reference to the SDK project. Once a game project is generated in a separate repository, use a local package source or a temporary GitHub Actions artifact download to test the NuGet package.

Do not commit downloaded package binaries to a game repository. Do not publish the package to NuGet or mark it stable until the first real game adapter passes the logging-only end-to-end test.

## Release policy

- Alpha versions are test-only and may change while the protocol is being validated.
- Keep the package version aligned with the protocol SDK release.
- Do not auto-publish from pull requests.
- A stable package requires a reviewed release, compatibility notes, and a passing real-game test.
