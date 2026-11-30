# Spectrum Base Mod — System Overview

**Status:** Proposed foundation architecture  
**Scope:** New game integrations generated from this repository

## Purpose

Spectrum Base Mod is the reusable connection layer for future Spectrum game mods. A generated project should pair with Spectrum Control Center, establish an authenticated session, receive a Twitch Channel Point instruction, log receipt and acknowledge it without implementing any gameplay effect.

## End-to-end flow

```text
Twitch EventSub
  -> Event Hub verifies and preserves source event identity
  -> Control Center resolves broadcaster, game and reward mapping
  -> Game Mods Worker routes to the paired installation/session
  -> Base Mod validates, logs and acknowledges
  -> Control Center shows delivery diagnostics
```

## Responsibilities

- **Control Center:** Twitch OAuth and broadcaster identity; central reward inventory/mapping; game registry; generic game pages; pairing approval; delivery diagnostics.
- **Event Hub:** EventSub verification and central event intake; preserve original broadcaster, redemption and EventSub message identifiers.
- **Game Mods Worker:** shared gateway; authenticated pairing/session transport; routing, pending delivery, retry, deduplication and acknowledgement tracking.
- **Base Mod SDK/runtime:** installation identity, client connection lifecycle, protocol validation, structured logging, idempotent instruction handling and acknowledgement.
- **Game adapter:** loader bootstrap, lifecycle hooks, game-thread scheduling, and future game/player resolution. It owns gameplay-specific behaviour.
- **Charity worker/app:** fundraiser, donation and milestone logic; no duplicate charity logic in this repository.

## Identity model

Keep all of these distinct:

1. **Game ID:** stable Control Center registry identifier.
2. **Broadcaster ID:** Twitch channel that owns the reward and originated the event.
3. **Installation ID:** persistent identity of one paired mod installation.
4. **Runtime session ID:** ephemeral connection generation, replaced on reconnect.
5. **Player/actor ID:** game-specific identity inside a multiplayer session.

The server binds an installation to its game and broadcaster during pairing. A client-supplied field is never proof of identity. Every instruction retains the originating broadcaster identity. A lobby host may be the authoritative executor where a game's network model requires it, but must not silently replace the broadcaster's corresponding player as the action target.

## Delivery and acknowledgement

- Source events and delivered instructions have stable IDs.
- Delivery is at-least-once; the receiver must be idempotent.
- The receiver logs the diagnostic before acknowledging the logging template instruction.
- The base protocol's acknowledgement means protocol-level handling only. It is distinct from a future gameplay-completion acknowledgement.
- The first template has no gameplay handler or game-state mutation.

See [the proposed protocol](../protocol/instruction-envelope.md) and [current platform reconciliation](current-platform-reconciliation.md) for details.

## Game registration

A setup workflow submits validated game metadata to a protected Control Center registration API. Control Center stores it and renders a generic page from a shared template. GitHub Template Repository creation alone cannot register a game or create that page. Registration must be idempotent and must not require a permanent secret committed to the generated repository.

## Compatibility strategy

The existing active portfolio provides evidence for a .NET Standard 2.1 shared library: PEAK and R.E.P.O. BepInEx projects target `netstandard2.1`, while Stardew targets `net6.0`. The shared SDK can target `netstandard2.1`; loader-specific bootstrap projects remain separate. This is a new-project choice and does not change any existing project.

## Non-goals

- Rewriting or migrating existing PEAK, R.E.P.O. or Stardew Valley integrations.
- Replacing the current Event Hub or Game Mods Worker.
- Moving Twitch OAuth or reward inventory into the mod.
- Standardising gameplay actions, item catalogues, or game-specific mechanics.
- Implementing charity donation/milestone logic here.
