# Instruction Envelope — Draft

**Status:** Contract proposal; not yet implemented  
**Version:** Initial draft

## Requirements

Every instruction delivered to a base-mod installation must:

- Identify the registered game and target installation.
- Preserve the originating broadcaster/channel identity.
- Include a stable instruction/event ID for deduplication.
- Identify the instruction type and protocol version.
- Include a creation timestamp and optional expiry.
- Carry only the minimum data required by the receiving game integration.
- Be acknowledged using the same stable instruction ID.

## Illustrative shape

The following is conceptual JSON, not a deployed schema:

```json
{
  "protocolVersion": 1,
  "instructionId": "stable-unique-id",
  "eventId": "source-event-id",
  "gameId": "example-game",
  "installationId": "paired-installation-id",
  "broadcaster": {
    "platform": "twitch",
    "channelId": "verified-channel-id"
  },
  "type": "diagnostic.log",
  "createdAt": "2026-11-30T00:00:00Z",
  "expiresAt": "2026-11-30T00:05:00Z",
  "payload": {
    "message": "Spectrum test redemption received"
  }
}
```

Do not treat the example identifiers as real credentials or provisioned IDs.

## Acknowledgement requirements

The acknowledgement must correlate to the instruction ID and distinguish at least:

- Received/accepted by the mod.
- Rejected as invalid or incompatible.
- Failed during protocol-level handling.

The precise state names and retry policy remain to be finalised.

## Idempotency

A repeated instruction ID must not be treated as a new independent event. The receiver should recognise duplicates, avoid repeating side effects, and return an acknowledgement consistent with the original processing result.

## Open questions before implementation

- Exact field names and schema validation rules.
- Whether delivery uses WebSocket, HTTP, or the existing worker transport for each lifecycle stage.
- Acknowledgement timeout, retry, and expiry behaviour.
- How installation identity and broadcaster targeting are represented in multiplayer sessions.
- Which fields are persisted server-side versus held only for the active session.
