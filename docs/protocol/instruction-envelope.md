# Instruction Envelope — Proposed Base Protocol v1

**Status:** Design baseline for the new base mod; not deployed.  
**Scope:** Generic Twitch Channel Point instruction delivery and protocol-level acknowledgement. Gameplay actions remain game-specific.

## Design rules

1. The Control Center is authoritative for the signed-in Twitch broadcaster and the registered game.
2. Event Hub verifies Twitch EventSub and forwards the original event identity. The mod never receives Twitch OAuth credentials or service secrets.
3. The Game Mods Worker authenticates the paired installation and binds its server-side session to a game, installation and broadcaster. A client must not be allowed to choose or overwrite its broadcaster identity in a message.
4. Preserve the broadcaster/channel identity from the original event through delivery. Do not silently replace it with the lobby host identity.
5. Use stable IDs for source-event deduplication and instruction delivery. Retries must not create a second logical instruction.
6. A runtime session ID is ephemeral and distinct from the persistent installation ID.
7. Acknowledgement stages must be explicit. Receipt/handling acknowledgement is not proof that a gameplay effect occurred.

## Proposed instruction envelope

This is a proposed wire contract, not a deployed schema:

```json
{
  "type": "instruction",
  "protocol_version": 1,
  "instruction_id": "stable-instruction-id",
  "source": {
    "platform": "twitch",
    "event_id": "twitch-redemption-id",
    "event_message_id": "eventsub-message-id",
    "broadcaster_user_id": "verified-channel-id"
  },
  "target": {
    "game_id": "example-game",
    "installation_id": "paired-installation-id",
    "broadcaster_user_id": "same-verified-channel-id"
  },
  "instruction_type": "diagnostic.log",
  "created_at": "2026-11-30T00:00:00Z",
  "expires_at": "2026-11-30T00:05:00Z",
  "payload": {
    "message": "Spectrum test redemption received"
  }
}
```

The server derives `target.broadcaster_user_id` from the authenticated session and validates that it matches the source broadcaster. The client treats these values as context, not authority to retarget another channel.

## Proposed acknowledgement

The first template acknowledges protocol handling only:

```json
{
  "type": "instruction.ack",
  "protocol_version": 1,
  "instruction_id": "stable-instruction-id",
  "status": "handled",
  "handler": "diagnostic.log",
  "handled_at": "2026-11-30T00:00:01Z"
}
```

Allowed initial statuses:

- `handled`: the registered handler accepted and completed its protocol-level work (for the first template, wrote the diagnostic log entry).
- `rejected`: the instruction was validly received but unsupported or rejected by the handler; include a bounded, non-sensitive reason code.
- `failed`: protocol handling failed; include a bounded, non-sensitive reason code.

A duplicate instruction ID must not repeat handler side effects. The client returns the stored/consistent outcome for the original instruction. The server correlates acknowledgements by instruction ID and authenticated connection; it does not trust a client-supplied broadcaster identity.

## Identity model

| Identity | Lifetime | Authority | Purpose |
|---|---|---|---|
| Game ID | Registry lifetime | Control Center registry | Identifies the game integration |
| Broadcaster ID | Twitch account lifetime | Control Center / verified EventSub | Identifies the originating channel |
| Installation ID | Persistent local installation | Created during pairing; bound server-side | Identifies one installed mod instance |
| Session ID | One runtime connection | Game Mods Worker | Identifies a live connection/reconnect generation |
| Player/actor ID | Game session lifetime | Game adapter/game runtime | Identifies the corresponding in-game player |

A lobby host is an execution authority where a game's networking model requires it. It is not a replacement for the broadcaster/player target. If a host must perform an authoritative network action for another broadcaster, the game adapter must resolve the broadcaster's corresponding player/actor and preserve that target through execution.

## Delivery and retry rules to implement

- Event Hub forwards a stable source event ID and EventSub message ID.
- Game Mods creates or retrieves one stable instruction ID for that source event and target.
- Delivery is at-least-once; the client must be idempotent.
- The worker retains an instruction until a correlated acknowledgement or expiry.
- Reconnect may redeliver unacknowledged instructions.
- The client deduplicates before invoking a handler and retains a bounded result record across reconnects/restarts.
- Expired instructions are rejected without invoking gameplay handlers.
- Queue bounds, retention windows, retry cadence and acknowledgement timeout must be configurable server policy, not hidden assumptions in the SDK.

## Existing platform compatibility notes

- Stardew's existing WebSocket contract uses `game.command`, `game.action`, `command.ack` and `action.ack`. Its command acknowledgement currently means successful game-action completion. Do not reinterpret it as this protocol's receipt acknowledgement.
- PEAK's existing connection contract uses `session.ready`, `session.ping`/`session.pong`, and `session.state`/`session.state.ack`; it currently has no gameplay instruction channel.
- R.E.P.O. has a separate session adapter and game-specific spawn delivery/acknowledgement messages.
- The new protocol is a clean contract for future integrations. Do not change existing endpoints or wire messages as part of this foundation work.

## Remaining implementation decisions

- Select a common .NET target compatible with the first supported loader(s).
- Finalise transport framing and bounded payload limits.
- Decide durable client-side deduplication storage and corruption recovery.
- Define exact server-side source-event/instruction uniqueness constraints.
- Define retry/expiry timings after measuring the existing worker behaviour.
- Specify a game-adapter target-resolution interface for multiplayer games.
