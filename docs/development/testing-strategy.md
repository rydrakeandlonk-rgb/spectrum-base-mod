# First End-to-End Test Plan

**Milestone:** Logging-only base mod  
**Status:** Planned; the SDK's local transport loop is implemented, but no live platform transport exists.

## Goal

Prove the complete central redemption and paired-mod delivery path without executing gameplay actions:

`Twitch EventSub → Event Hub → Control Center/Game Mods routing → paired mod → diagnostic log → instruction acknowledgement → Control Center diagnostics`

## Completed local SDK tests

- Validate and serialise instruction and acknowledgement messages.
- Process a valid diagnostic instruction and log it once.
- Reject mismatched broadcaster/installation identity, expired instructions and unsupported instruction types.
- Exercise the receive/process/acknowledge loop using a fake transport.
- Confirm the runtime disconnects on normal completion and cancellation.
- Confirm one runtime instance cannot be started concurrently twice.
- Validate game manifest metadata and protocol compatibility ranges.

## Remaining integration stages

### 1. Build and load

- Generate a new game project from the base template.
- Build the mod with a clean checkout and documented toolchain.
- Install it using the target game's supported mod loader.
- Confirm startup diagnostics do not expose credentials.

### 2. Pairing and connection

- Approve pairing through the authenticated Control Center page.
- Keep private installation credentials out of browser-visible responses and repository secrets.
- Bind the installation server-side to the registered game and signed-in broadcaster.
- Establish authenticated WebSocket transport.
- Test reconnect, revocation and invalid credentials.

### 3. Redemption delivery

- Redeem the registered test reward on the paired broadcaster's channel.
- Confirm Event Hub forwards the original Twitch redemption ID, EventSub message ID and broadcaster ID.
- Confirm Game Mods routes only to the matching paired installation.
- Confirm another broadcaster or unpaired installation does not receive the instruction.

### 4. Logging and acknowledgement

- Confirm the mod logs one bounded diagnostic entry.
- Confirm the acknowledgement correlates to the instruction ID.
- Confirm Control Center displays received, handled, rejected or failed status.
- Replay the same event and confirm the handler does not produce a second log side effect.

### 5. Reliability and safety

- Disconnect before delivery and confirm pending delivery behaviour.
- Disconnect after handling but before acknowledgement and verify durable deduplication after restart.
- Deliver an expired instruction and confirm it is rejected.
- Revoke access during a connection and confirm the session is closed.
- Confirm the logging template cannot execute gameplay actions or arbitrary commands.

## Exit criteria

The milestone is complete when a clean generated project can pair, connect, receive a real test redemption, log it once, acknowledge it, and show the correlated result in Control Center.

## Evidence to capture

- Build/test output and generated artifact version.
- Pairing and connection diagnostics.
- EventSub message ID, redemption ID and broadcaster ID correlation (safe IDs only).
- Instruction ID and acknowledgement result.
- Duplicate/reconnect test results.
- Confirmation that existing game integrations and production readiness gates were unchanged.
