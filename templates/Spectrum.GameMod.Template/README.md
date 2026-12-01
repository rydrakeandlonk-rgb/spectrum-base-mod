# Spectrum Game Mod Template

This is the empty, reusable starting point for a new Spectrum game integration. It contains no gameplay behaviour.

The template wires together the shared Base Mod authorization client, protected installation credential store, reconnecting WebSocket connection service, instruction dispatcher and Spectrum Connections Menu controller.

## What a game adapter must provide

Implement `ISpectrumGameModAdapterHost` using the selected game's mod loader:

- Register the F8 toggle and raise `ToggleRequested`.
- Render the shared menu model and raise `ConnectRequested` / `DisconnectRequested` from its buttons.
- Implement `DispatchToMainThread` so menu updates and browser launching are marshalled to the game's main thread.
- Implement `OpenBrowser` using the platform's browser-launch API.
- Implement `IInstallationCredentialStore` using protected, per-user or game-private storage.
- Implement `IBaseModLogger`.
- Create a persistent `IInstructionResultStore` for the installation.
- Register game-specific `IBaseModInstructionHandler` implementations.

The SDK supplies a default `diagnostic.log` handler. A game adapter should register only the additional instruction types that its gameplay implementation supports.

## Bootstrap

Create one `SpectrumGameModTemplate` during the loader's plugin initialization. Call `InitializeAsync` once the game is ready:

- If an authorized credential already exists, the template reconnects automatically.
- If no credential exists, it stays disconnected until the player opens F8 and selects **Connect to Twitch**.
- The first connection opens Spectrum Control Center in the default browser. No pairing code is shown or entered.
- The shared service stores the credential through the adapter's protected store and reconnects after transient network interruptions.

Dispose the bootstrap when the plugin unloads.

## Game-specific behaviour

Add gameplay only through `IBaseModInstructionHandler` implementations. The shared connection layer must not know how to spawn items, alter players, create monsters, or call game-specific APIs.

Handlers that touch Unity/game APIs must marshal work onto the game's main thread. A protocol acknowledgement means the handler completed its protocol work; it is not proof that a requested gameplay effect occurred.

## Build

From the repository root:

```sh
dotnet build templates/Spectrum.GameMod.Template/Spectrum.GameMod.Template.csproj --configuration Release
```

The loader-specific entry point and actual menu rendering are intentionally supplied by the thin game adapter. The template keeps authentication, connection lifecycle, menu state, instruction dispatch and acknowledgement behaviour shared.
