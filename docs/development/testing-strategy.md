# First End-to-End Test Plan

**Milestone:** Logging-only base mod  
**Status:** Planned; no runtime implementation yet.

## Goal

Prove the complete central redemption and paired-mod delivery path without executing gameplay actions:

`Twitch EventSub → Event Hub → Control Center/Game Mods routing → paired mod → diagnostic log → instruction acknowledgement → Control Center diagnostics`

## Test stages

### 1. Build and load

- Generate a new game project from the base template.
- Build the mod with a clean checkout and documented SDK/toolchain.
- Install it using the target game's supported mod loader.
- Confirm the mod starts and reports game ID, mod version, protocol version and installation ID without logging secrets.

### 2. Pairing

- Start pairing from the mod.
- Approve through the authenticated Control Center page.
- Confirm the browser never receives the private installation credential.
- Confirm the mod receives a credential only after approval.
- Confirm the server binds the installation to the registered game and signed-in broadcaster.
- Confirm revoke and re-pair invalidate the old credential.

### 3. Connection

- Establish the authenticated WebSocket.
- Confirm the server sends a session-ready message containing the server-bound game, installation and broadcaster context.
- Reconnect and confirm a new runtime session ID is issued without changing the persistent installation ID.
- Confirm invalid credentials and revoked installations are rejected.

### 4. Redemption delivery

- Redeem the registered test reward on the paired broadcaster's channel.
- Confirm Event Hub verifies and forwards the event.
- Confirm the original Twitch redemption ID, EventSub message ID and broadcaster ID remain correlated.
- Confirm Game Mods routes only to the matching paired installation/broadcaster session.
- Confirm an unpaired or different broadcaster does not receive the instruction.

### 5. Logging and acknowledgement

- Confirm the mod logs one bounded diagnostic entry for the instruction.
- Confirm the log contains safe correlation IDs and instruction type, but no tokens or secrets.
- Confirm the mod sends an acknowledgement correlated to the instruction ID.
- Confirm Control Center shows received, handled, rejected or failed status.
- Replay the same source event and confirm the handler does not produce a second log side effect.

### 6. Reliability and safety

- Disconnect before delivery; reconnect and confirm pending delivery behaviour.
- Disconnect after handling but before acknowledgement; confirm redelivery does not repeat the log side effect.
- Deliver an expired instruction and confirm it is rejected.
- Send an unknown protocol version or instruction type and confirm a safe rejection.
- Revoke access during a connection and confirm the session is closed.
- Confirm no gameplay action, spawn, game-state mutation or arbitrary command execution is possible in the logging template.

## Exit criteria

The milestone is complete when a clean generated project can pair, connect, receive a real test redemption, log it once, acknowledge it, and show the correlated result in Control Center. All negative and reconnect tests above must pass before enabling the new integration for normal use.

## Evidence to capture

- Build/test output and generated artifact version.
- Pairing and connection diagnostics.
- EventSub message ID, redemption ID and broadcaster ID correlation (safe IDs only).
- Instruction ID and acknowledgement result.
- Duplicate/reconnect test results.
- Confirmation that existing game integrations and production readiness gates were unchanged.
