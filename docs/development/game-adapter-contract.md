# Game Adapter Contract

**Status:** Proposed boundary; shared runtime and file-backed acknowledgement store now exist in the SDK.

## Responsibility split

The shared SDK/runtime owns:

- Protocol framing, validation, version negotiation and bounded payload handling.
- Logging-only instruction processing and acknowledgement.
- A transport-independent receive/process/acknowledge loop.
- A bounded file-backed result store, given a private per-installation path.
- Safe structured diagnostics.

The loader adapter owns:

- Loader entry point and game lifecycle detection.
- Loader-specific configuration and installation paths.
- Secure storage for the paired installation credential.
- Construction of the installation context from authenticated pairing state.
- A concrete `IBaseModTransport` implementation.
- A private per-installation data path for `JsonFileInstructionResultStore`.
- Main-thread/game-thread scheduling where required by future game-specific handlers.
- Game/player/actor discovery and target resolution for future gameplay features.

The adapter must not own Twitch OAuth, EventSub subscriptions, Control Center service credentials or platform routing.

## Implemented SDK boundaries

- `IBaseModTransport`: connect, stream instructions, send acknowledgements and disconnect.
- `BaseModRuntime`: shared receive/process/acknowledge loop with single-run protection and cleanup.
- `IInstructionResultStore`: abstraction for duplicate-result lookup and persistence.
- `JsonFileInstructionResultStore`: bounded local JSON file implementation. The loader chooses the private path and remains responsible for platform-appropriate directory permissions.

The result store persists acknowledgements, not secrets. It keeps a configurable bounded number of recent records and rejects corrupt or oversized store files rather than silently resetting deduplication state.

The processor logs before persisting the acknowledgement. A crash between those two operations can repeat the diagnostic log after redelivery; this is not an atomic exactly-once side-effect guarantee.

## Compatibility strategy

Do not assume one loader or framework for every game. Existing integrations include Unity/BepInEx and SMAPI. Keep the protocol/runtime independent from game APIs, and place loader-specific bootstrap code in separate adapter packages or template profiles.

Before selecting a target framework, inspect the chosen game's loader constraints. Existing mods are reference material only and remain untouched.
