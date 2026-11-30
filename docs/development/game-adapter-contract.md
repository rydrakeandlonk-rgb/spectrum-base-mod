# Game Adapter Contract

**Status:** Proposed boundary for the logging-first template.

## Responsibility split

The shared SDK/runtime owns:

- Persistent installation identity and credential storage abstraction.
- Pairing and authenticated connection lifecycle.
- Protocol framing, validation, version negotiation and bounded payload handling.
- Instruction deduplication and acknowledgement.
- Safe structured diagnostics.
- Lifecycle hooks exposed to a loader-specific integration.

The game adapter owns:

- Loader entry point and game lifecycle detection.
- Loader-specific configuration and installation paths.
- Main-thread/game-thread scheduling where required by the loader.
- Game/player/actor discovery and target resolution for future gameplay features.
- Game-specific gameplay handlers, which are not part of the first template.

The adapter must not own Twitch OAuth, EventSub subscriptions, Control Center service credentials or platform routing.

## Minimal interface shape

The exact C# types are to be finalised after selecting a compatible target framework. The intended conceptual responsibilities are:

- `IGameModAdapter`: exposes immutable game metadata, loader/game lifecycle and a safe diagnostic sink.
- `ISpectrumRuntime`: starts/stops the shared runtime and reports connection state.
- `IInstructionHandler`: declares supported instruction types and handles validated instructions.
- `IInstallationIdentityStore`: reads/writes the persistent installation ID and paired credential through a loader-appropriate secure storage implementation.
- `IGameThreadDispatcher`: schedules work on the game thread only when a game-specific handler needs it.

The logging handler is a pure protocol handler and must not require a game object or game-thread access.

## Compatibility strategy

Do not assume one loader or framework for every game. The existing portfolio includes Unity/BepInEx and SMAPI integrations. Keep the protocol/runtime independent from game APIs, and place loader-specific bootstrap code in separate adapter packages or template profiles.

Before selecting the target framework, inspect the existing projects' target frameworks and loader constraints. Prefer the narrowest common supported target that does not force existing projects to migrate; existing projects are reference material only and remain untouched.
