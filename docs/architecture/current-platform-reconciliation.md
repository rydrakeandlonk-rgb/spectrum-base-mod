# Existing Platform Reconciliation

**Reviewed:** 2026-11-30  
**Purpose:** Record what the existing platform already provides and what the new base mod must not assume.  
**Source of truth for current implementation:** `rydrakeandlonk-rgb/spectrum-cloudflare`. This document is a source-level review, not a production deployment verification.

## Confirmed existing foundations

### Event Hub

The Event Hub verifies Twitch EventSub webhook signatures using the message ID, timestamp and raw body, and rejects stale messages. The existing Stardew redemption path forwards:

- `event_sub_message_id`
- `redemption_id`
- `broadcaster_user_id`
- `reward_id`
- `reward_title`
- `behavior_key`
- validated game configuration and redemption metadata

The downstream request uses the Game Mods service binding and the shared Event Hub secret. This is the right architectural direction for central event intake: the game mod does not subscribe to Twitch directly.

### Game Mods Worker

The existing Worker already provides shared service hosting, game-specific route adapters, authenticated device pairing, WebSocket sessions, per-game Durable Object isolation, transient state, command queues and acknowledgement handling.

The current Stardew path has a ten-minute device pairing flow, a one-time device credential delivery, a broadcaster-scoped session, a pending command queue and command/action acknowledgement messages. Its command IDs are idempotency keys; commands remain pending until acknowledged. This is a useful reference, not a wire contract to copy blindly.

### PEAK adapter

The PEAK adapter uses the existing Game Mods Worker and existing pairing-state Durable Object binding. Its session stores a broadcaster ID and a hash of the host token, validates the bearer token on WebSocket connection, and associates the connection with a client-generated runtime session ID. The server sends `session.ready` with the broadcaster ID and session ID.

Its current WebSocket messages are limited to:

- `session.ping` → `session.pong`
- `session.state` → `session.state.ack`

The state snapshot includes lobby/player observations. There is no current PEAK instruction or gameplay-command delivery path in this adapter.

### R.E.P.O. adapter

R.E.P.O. uses a separate broadcaster-scoped session adapter and pairing namespace. Its WebSocket connection is authenticated with a paired bearer token and a runtime session ID. Its session state and gameplay delivery are R.E.P.O.-specific. It must not be treated as an interchangeable implementation of the Stardew or PEAK wire protocol.

## Consequences for the base foundation

1. Reuse the existing Game Mods Worker; do not create a second gateway or a new Twitch OAuth flow.
2. Keep Twitch OAuth, refresh tokens, EventSub secrets and service credentials out of the mod.
3. Standardise future pairing and session semantics at the SDK boundary, while allowing thin server-side compatibility adapters during rollout.
4. Keep game IDs, installation IDs, broadcaster IDs, runtime session IDs and in-game player/actor IDs distinct.
5. Bind broadcaster identity server-side at pairing/session establishment. Do not accept a client message as authority to retarget the connection.
6. Preserve the original broadcaster ID from Event Hub to the final game adapter. Host authority must not silently change the target player.
7. Define receipt acknowledgement separately from gameplay completion acknowledgement.
8. Keep the first template's handler diagnostic-only; no gameplay APIs are called.

## Explicitly out of scope

- Migrating or refactoring existing PEAK, R.E.P.O. or Stardew mods.
- Changing production EventSub subscriptions or readiness gates.
- Changing deployed Worker routes, Durable Object namespaces, D1 schemas or secrets.
- Treating current game-specific endpoints as already generic.
- Claiming the proposed base protocol is deployed or production-tested.

## Source references

- `workers/spectrum-event-hub/src/index.js`
- `workers/spectrum-game-mods/src/index.js`
- `workers/spectrum-game-mods/src/game-host-session.js`
- `workers/spectrum-game-mods/src/peak-host-session.js`
- `workers/spectrum-game-mods/src/repo-host-session.js`
- `workers/spectrum-game-mods/README.md`
- `docs/SPECTRUM-GAME-MODS-ARCHITECTURE.md`
