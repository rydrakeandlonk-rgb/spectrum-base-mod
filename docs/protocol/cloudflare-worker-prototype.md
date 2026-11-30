# Cloudflare Base Mod transport prototype

**Status:** Implemented on the Spectrum Cloudflare feature branch `feat/base-mod-game-registry`; not merged or deployed. This document records the prototype contract, not a production guarantee.

## Ownership

- Control Center owns Twitch OAuth, broadcaster identity, game registry and future pairing approval.
- Game Mods Worker owns installation session transport and Durable Object lifecycle.
- Each installation receives its own `BaseModSession` Durable Object, keyed by the persistent installation ID.
- The mod authenticates using an installation-scoped bearer credential. Game Mods stores only its SHA-256 hash.
- Runtime session IDs are regenerated on reconnect and do not replace installation IDs.

## Worker routes in the prototype

All internal routes require `X-Dashboard-Shared-Secret` and are intended for authenticated Worker-to-Worker calls only.

| Method | Route | Purpose |
|---|---|---|
| POST | `/internal/v1/base-mod/installations/{installation_id}/provision` | Bind game, installation, broadcaster, credential hash and protocol version |
| POST | `/internal/v1/base-mod/installations/{installation_id}/revoke` | Revoke the installation and close its active socket |
| GET | `/internal/v1/base-mod/installations/{installation_id}/status` | Read connection and instruction counters |
| POST | `/internal/v1/base-mod/installations/{installation_id}/instructions` | Queue/deliver one validated instruction |
| GET (WebSocket upgrade) | `/connect/base-mod/{installation_id}?session_id={uuid}` | Authenticated client connection using `Authorization: Bearer ...` |

Provisioning and instruction routes verify that the installation ID in the request body matches the addressed Durable Object key. The Worker routes do not yet expose browser-facing pairing or credential-issuance APIs.

## Provisioning payload

```json
{
  "game_id": "example-game",
  "installation_id": "paired-installation-id",
  "broadcaster_twitch_id": "verified-channel-id",
  "credential_hash": "sha256-hex",
  "protocol_version": 1
}
```

Plaintext credentials must be generated and shown only by a future approved pairing flow. Never send plaintext credentials to the Worker or store them in D1.

## Instruction delivery

The instruction route accepts the SDK v1 envelope from [Instruction Envelope](instruction-envelope.md). The server validates the source broadcaster against the registered installation, and validates the target game, installation and broadcaster against the same installation. It stores a bounded pending record and delivers it over the authenticated WebSocket. Reconnect redelivers pending, unexpired instructions.

The current prototype has a maximum of 100 pending instructions per installation, an upper instruction lifetime of 24 hours, and an 8 KiB message limit. These are initial guardrails, not final tuning decisions. Acknowledged/expired records are retained temporarily for deduplication and pruned as later instructions arrive.

Acknowledgements are correlated to the authenticated socket and instruction ID. The client cannot choose a broadcaster or installation identity in an acknowledgement. Accepted statuses are `handled`, `rejected` and `failed`; acknowledgement indicates protocol handling, not gameplay completion.

## Explicitly not implemented yet

- Browser-facing pairing request, approval, one-time credential issuance and rotation.
- D1 installation lifecycle API that creates and reconciles installation rows with the Durable Object.
- Registry-backed game metadata UI in Control Center.
- Event Hub routing from verified Twitch redemption events into installation-specific instructions.
- Selection policy when a broadcaster has multiple installations for the same game.
- SDK concrete WebSocket transport implementation and loader-specific secure credential storage.
- Heartbeat timeout/alarm and operational retry policy.
- Production D1 migration, Worker deployment and live end-to-end validation.

## Validation required before release

- Run the Cloudflare Worker CI suite, including Game Mods tests, Control Center registry API tests, central D1 filename validation and disposable SQLite migration tests.
- Dry-run the Game Mods Wrangler configuration to validate the new Durable Object class binding/migration.
- Review the Worker route and authentication boundary.
- Apply the D1 migration only through the repository's confirmed migration workflow after review.
- Deploy through the coordinated platform release workflow and verify health/build SHA before attempting pairing.
