# Spectrum Base Mod

The reusable starting point for new Spectrum game mods.

Spectrum Base Mod provides the shared connection, pairing, Twitch redemption delivery, diagnostics, logging, and acknowledgement foundation that future Spectrum game integrations can build on.

It is intentionally **not a gameplay mod**. A newly generated game project should be able to connect to Spectrum Control Center, receive a test Channel Point redemption, log that it was received, and acknowledge it before any game-specific gameplay behaviour is added.

## Project goals

- Start new game integrations from a clean, repeatable foundation.
- Keep Twitch authentication and reward management centralised in Spectrum Control Center.
- Use the existing Spectrum Event Hub and Game Mods Worker rather than creating duplicate infrastructure.
- Give each game a generated Control Center page from registered game metadata.
- Standardise pairing, connection lifecycle, instruction envelopes, diagnostics, logging, and acknowledgements.
- Keep game-specific APIs and gameplay behaviour in small game adapters, outside the shared protocol.
- Leave existing PEAK, R.E.P.O., and Stardew Valley mods untouched.

## Current status

The foundation architecture and source reconciliation are documented. The first code slice now exists: a .NET Standard 2.1 protocol library with a logging-only instruction processor, strict identity validation, acknowledgement models and unit tests.

The SDK protocol core is not yet a complete game mod. Pairing transport, persistent installation storage, WebSocket lifecycle, the generic Game Mods Worker routes, Control Center game registry/page and loader bootstrap templates remain to be implemented.

## Architecture at a glance

`Twitch` → `Event Hub` → `Control Center` → `Game Mods Worker` → `Base Mod`

The base mod receives a standard instruction, validates the server-bound target identity, writes a diagnostic log entry and returns a protocol-level acknowledgement. Control Center will display the delivery and acknowledgement state on the registered game's page.

## Build and test

The protocol library targets .NET Standard 2.1. The test project targets .NET 8 and can be run with:

```sh
dotnet test tests/Spectrum.BaseMod.Protocol.Tests/Spectrum.BaseMod.Protocol.Tests.csproj
```

GitHub Actions runs the same restore, build and test sequence for pushes and pull requests.

## Repository map

- `src/Spectrum.BaseMod.Protocol/` — loader-independent protocol models, validation and logging-only instruction processing.
- `tests/` — automated protocol and instruction-processing tests.
- `docs/architecture/` — system boundaries, component responsibilities and source reconciliation.
- `docs/decisions/` — agreed architectural decisions and constraints.
- `docs/protocol/` — connection lifecycle and message contract specifications.
- `docs/development/` — template generation, adapter boundary and testing strategy.
- `docs/roadmap/` — phased implementation plan and acceptance criteria.

## Related repositories

- [Spectrum Cloudflare](https://github.com/rydrakeandlonk-rgb/spectrum-cloudflare) — Control Center, Event Hub, Game Mods Worker and shared platform infrastructure.
- [Spectrum PEAK Mod](https://github.com/rydrakeandlonk-rgb/spectrum-PEAK-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum R.E.P.O. Mod](https://github.com/rydrakeandlonk-rgb/spectrum-REPO-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum Stardew Mod](https://github.com/rydrakeandlonk-rgb/spectrum-stardew-mod) — existing game integration; not part of this migration-free foundation effort.

## Guiding rule

**Standardise the connection, not the gameplay.** The shared foundation owns pairing, transport, diagnostics, logging and acknowledgements. Each game's adapter owns only the game-specific integration needed to run inside that game.
