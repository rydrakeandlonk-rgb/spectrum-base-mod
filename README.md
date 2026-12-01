# Spectrum Base Mod

The reusable starting point for new Spectrum game mods.

Spectrum Base Mod provides the shared connection, browser authorization, Twitch redemption delivery, diagnostics, logging, and acknowledgement foundation that future Spectrum game integrations can build on.

It is intentionally **not a gameplay mod**. A newly generated game project should be able to connect to Spectrum Control Center, receive a test Channel Point redemption, log that it was received, and acknowledge it before any game-specific gameplay behaviour is added.

## Project goals

- Start new game integrations from a clean, repeatable foundation.
- Keep Twitch authentication and reward management centralised in Spectrum Control Center.
- Use the existing Spectrum Event Hub and Game Mods Worker rather than creating duplicate infrastructure.
- Give each game a generated Control Center page from registered game metadata.
- Standardise browser authorization, connection lifecycle, instruction envelopes, diagnostics, logging, and acknowledgements.
- Keep game-specific APIs and gameplay behaviour in small game adapters, outside the shared protocol.
- Leave existing PEAK, R.E.P.O., and Stardew Valley mods untouched.

## Current status

The loader-independent SDK slice now includes:

- .NET Standard 2.1 protocol models, identity/expiry validation and bounded JSON serialization.
- Logging-only instruction processing with a duplicate-result store abstraction.
- A shared receive/process/acknowledge runtime loop with observable connection state and a reconnecting connection service.
- A shared Connections Menu state model and controller. Game adapters provide only F8 input, main-thread dispatch, browser launch and rendering.
- An extensible instruction-handler registry so each game can register its own gameplay handlers without changing the shared connection layer.
- An empty game-mod bootstrap template that reuses browser authorization, protected credentials, WebSocket transport, reconnection, menu state and instruction dispatch.
- A mod-initiated browser authorization client that opens Spectrum Control Center, waits for approval and receives the installation credential once without asking the player to enter a code.
- An authenticated WebSocket transport that validates `session.ready`, streams SDK v1 instructions, sends acknowledgements and emits heartbeats.
- An adapter-facing secure credential-store interface; the actual protected storage implementation remains loader-specific.
- A bounded file-backed acknowledgement store for loader adapters to use with a private per-installation data path.
- A public game manifest model, validator, JSON Schema and example manifest.
- 34 automated tests, including fake-transport, persistence, validation, browser-authorization and WebSocket identity tests.

The file-backed store persists acknowledgement outcomes across restarts, but it does not make an external log write and result-store write one atomic operation. It must not be described as crash-proof exactly-once execution.

The repository now contains a buildable empty BepInEx 5 / Unity plugin adapter with the shared F8 Connections Menu, browser authorization, protected Windows credential storage, automatic reconnect and extensible instruction handlers. It is an installable template build, but still needs a real-game runtime acceptance test before it should be called stable. Other mod loaders will need thin adapters implementing the same shared host contract.

## Architecture at a glance

`Twitch` → `Event Hub` → `Control Center` → `Game Mods Worker` → `Base Mod`

The base runtime receives a standard instruction through an adapter-provided transport, validates the server-bound target identity, writes a diagnostic log entry and returns a protocol-level acknowledgement. Control Center will display the delivery and acknowledgement state on the registered game's page.

## Build and test

The protocol library targets .NET Standard 2.1. The test project targets .NET 8 and can be run with:

```sh
dotnet test tests/Spectrum.BaseMod.Protocol.Tests/Spectrum.BaseMod.Protocol.Tests.csproj
```

GitHub Actions runs restore, build and tests on pushes and pull requests.

## Repository map

- `src/Spectrum.BaseMod.Protocol/` — loader-independent protocol, runtime, manifest and result-store code.
- `schemas/` — public game manifest schema.
- `examples/` — example game manifest and Windows logging acceptance harness.
- `templates/Spectrum.GameMod.Template/` — loader-independent empty game-mod bootstrap and adapter contract.
- `templates/Spectrum.GameMod.Template.BepInEx/` — BepInEx 5 / Unity plugin, shared F8 menu and Windows DPAPI credential store.
- `tests/` — protocol, runtime, persistence, browser authorization client, WebSocket identity and manifest tests.
- `docs/` — architecture, decisions, protocol and development plans.

## Related repositories

- [Spectrum Cloudflare](https://github.com/rydrakeandlonk-rgb/spectrum-cloudflare) — Control Center, Event Hub, Game Mods Worker and shared platform infrastructure.
- [Spectrum PEAK Mod](https://github.com/rydrakeandlonk-rgb/spectrum-PEAK-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum R.E.P.O. Mod](https://github.com/rydrakeandlonk-rgb/spectrum-REPO-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum Stardew Mod](https://github.com/rydrakeandlonk-rgb/spectrum-stardew-mod) — existing game integration; not part of this migration-free foundation effort.

## Guiding rule

**Standardise the connection, not the gameplay.** The shared foundation owns account authorization, installation identity, Connections Menu state, transport, reconnection, instruction dispatch, diagnostics, logging and acknowledgements. Each game's adapter owns only the game-specific integration needed to run inside that game.
