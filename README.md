# Spectrum Base Mod

The reusable starting point for new Spectrum game mods.

Spectrum Base Mod provides the shared connection, pairing, Twitch redemption delivery, diagnostics, logging, and acknowledgement foundation that every future Spectrum game integration can build on.

It is intentionally **not** a gameplay mod. A newly generated game project should be able to connect to Spectrum Control Center, receive a test Channel Point redemption, log that it was received, and acknowledge it before any game-specific gameplay behaviour is added.

## Project goals

- Start new game integrations from a clean, repeatable foundation.
- Keep Twitch authentication and reward management centralised in Spectrum Control Center.
- Use the existing Spectrum Event Hub and Game Mods Worker rather than creating duplicate infrastructure.
- Give each game a generated Control Center page from registered game metadata.
- Standardise pairing, connection lifecycle, instruction envelopes, diagnostics, logging, and acknowledgements.
- Keep game-specific APIs and gameplay behaviour in small game adapters, outside the shared protocol.
- Leave existing PEAK, R.E.P.O., and Stardew Valley mods untouched.

## Current status

This repository is being established as the source of truth for the base-mod project, its architecture, implementation plan, developer documentation, and future template.

The initial work is documentation and architecture definition. Runtime code and production infrastructure changes will be introduced in later, reviewed stages.

## Architecture at a glance

`Twitch` → `Event Hub` → `Control Center` → `Game Mods Worker` → `Base Mod`

The base mod receives a standard instruction, writes a structured log entry, and returns an acknowledgement. Control Center displays the delivery and acknowledgement state on the registered game's page.

## Repository map

- `docs/architecture/` — system boundaries, component responsibilities, and data flow.
- `docs/decisions/` — agreed architectural decisions and constraints.
- `docs/protocol/` — connection lifecycle and message contract specifications.
- `docs/development/` — template generation, local development, testing, and release workflow.
- `docs/roadmap/` — phased implementation plan and acceptance criteria.

## Related repositories

- [Spectrum Cloudflare](https://github.com/rydrakeandlonk-rgb/spectrum-cloudflare) — Control Center, Event Hub, Game Mods Worker, and shared platform infrastructure.
- [Spectrum PEAK Mod](https://github.com/rydrakeandlonk-rgb/spectrum-PEAK-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum R.E.P.O. Mod](https://github.com/rydrakeandlonk-rgb/spectrum-REPO-mod) — existing game integration; not part of this migration-free foundation effort.
- [Spectrum Stardew Mod](https://github.com/rydrakeandlonk-rgb/spectrum-stardew-mod) — existing game integration; not part of this migration-free foundation effort.

## Guiding rule

**Standardise the connection, not the gameplay.** The shared foundation owns pairing, transport, diagnostics, logging, and acknowledgements. Each game's adapter owns only the game-specific integration needed to run inside that game.
