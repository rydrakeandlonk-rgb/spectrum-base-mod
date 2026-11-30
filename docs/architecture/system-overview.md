# Spectrum Base Mod — System Overview

**Status:** Proposed foundation architecture  
**Scope:** New game integrations generated from this repository

## Purpose

Spectrum Base Mod is the reusable connection layer for future Spectrum game mods. A generated project should be able to pair with Spectrum Control Center, establish a session, receive a Twitch Channel Point redemption instruction, log the receipt, and acknowledge it without implementing any gameplay effect.

This gives every future game integration a known-good starting point and a repeatable end-to-end test.

## High-level flow

```text
Twitch Channel Point redemption
            |
            v
      Spectrum Event Hub
  verifies and forwards event
            |
            v
    Spectrum Control Center
 resolves broadcaster, game,
 reward mapping and target
            |
            v
    Spectrum Game Mods Worker
 routes instruction to session
            |
            v
      Spectrum Base Mod
 validates, logs, acknowledges
            |
            v
    Control Center diagnostics
 shows delivery and acknowledgement
 ```

## Components and responsibilities

### Spectrum Control Center

- Owns Twitch OAuth and broadcaster identity.
- Owns central Twitch reward inventory and reward-to-game/action mappings.
- Owns game registration metadata and the generated game-page experience.
- Resolves which registered game and connected installation should receive an instruction.
- Presents connection, delivery, and acknowledgement diagnostics.
- Does not delegate Twitch credentials to installed game mods.

### Spectrum Event Hub

- Receives Twitch EventSub events.
- Verifies incoming Twitch messages.
- Forwards the original verified event context to the platform's central processing path.
- Preserves broadcaster/channel identity and stable event identifiers.
- Does not implement game-specific gameplay behaviour.

### Spectrum Game Mods Worker

- Remains the shared gateway between Control Center and installed game mods.
- Owns the server-side connection/session transport and instruction delivery.
- Routes instructions to the correct registered game installation and active session.
- Tracks delivery/acknowledgement state using the agreed protocol.
- Does not become a second Twitch authentication or reward-management system.

### Spectrum Base Mod SDK/runtime

- Implements the standard pairing and connection lifecycle.
- Authenticates using a game-installation credential issued through pairing.
- Maintains a connection and receives standard instruction envelopes.
- Validates and logs received instructions.
- Acknowledges receipt and reports useful diagnostics.
- Exposes a narrow adapter boundary for game-loader and game-lifecycle integration.
- Contains no Twitch OAuth tokens or shared platform secrets.

### Generated game project

- Supplies game identity and presentation metadata.
- Supplies the game-specific loader/build configuration and minimal adapter.
- Reuses the shared connection, logging, diagnostics, and acknowledgement implementation.
- Adds gameplay actions only in later game-specific work.

## Game registration and generated Control Center pages

A new game project declares metadata such as:

- Stable game ID (for example, `lethal-company`).
- Display name and optional icon/branding.
- Mod name and version.
- Protocol compatibility version.
- Game loader/runtime.
- Repository URL and installation guidance.

A registration workflow submits validated metadata to a protected Control Center registration endpoint. Control Center stores the registration and renders its page through a generic game-page template.

The GitHub template alone cannot create a Control Center page. The registration API and an authorised setup workflow are required. Registration must not require putting a permanent platform secret in the generated repository.

## Identity model

Keep these identities distinct:

1. **Broadcaster identity** — the Twitch channel whose events and rewards are being processed.
2. **Game identity** — the registered game integration, identified by a stable game ID.
3. **Installation identity** — a specific installed mod instance paired with Control Center.
4. **Runtime session identity** — the current live connection/session for that installation.
5. **Player identity** — the player/character within a multiplayer game, when the game adapter can identify one.

A session is temporary and must not be treated as the installation's permanent identity. The event's broadcaster identity must be preserved end-to-end; the lobby host must not silently become the target-selection rule.

## Delivery semantics

- Every instruction carries a stable event/instruction identifier.
- The receiver logs receipt before acknowledging it.
- Duplicate deliveries must be recognisable and handled idempotently.
- An acknowledgement means the mod received and processed the instruction at the protocol level. It does not mean a gameplay effect occurred.
- The initial template's handler is logging-only: it deliberately performs no in-game action.

## Non-goals

- Rewriting or migrating existing PEAK, R.E.P.O., or Stardew Valley integrations.
- Replacing the current Event Hub or Game Mods Worker.
- Moving Twitch OAuth or reward inventory into the mod or Game Mods Worker.
- Standardising gameplay actions, item catalogues, player targeting rules, or game-specific mechanics.
- Implementing charity donation/milestone logic in this repository.

## Related platform documentation

The detailed source audit for the existing Cloudflare services remains in [spectrum-cloudflare](https://github.com/rydrakeandlonk-rgb/spectrum-cloudflare), under `docs/spectrum-mod-foundation/`. This repository records the reusable base-mod contract and the decisions that future game templates must follow.
