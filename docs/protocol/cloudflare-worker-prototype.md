# Cloudflare Base Mod transport prototype

**Status:** The implementation is merged to Spectrum Cloudflare main. The shared Game Mods Worker and BaseModSession Durable Object are deployed and health-checked. Control Center remains held until D1 migrations 0031/0032 are explicitly applied; no live pairing or instruction session has been tested yet. This document records the prototype contract, not a production guarantee.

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
| POST | `/pair/base-mod/start` | Mod-initiated pairing request; returns a short-lived pairing code |
| POST | `/pair/base-mod/result/{installation_id}` | Retrieve the one-time credential after user approval |
| GET (WebSocket upgrade) | `/connect/base-mod/{installation_id}?session_id={uuid}` | Authenticated client connection using `Authorization: Bearer ...` |

Provisioning and instruction routes verify that the installation ID in the request body matches the addressed Durable Object key. The prototype includes a one-time pairing path: the mod starts a request, the signed-in user approves it in Control Center, and the mod retrieves its installation credential once using the pairing code.

## Pairing flow

1. The game mod generates a persistent installation UUID and calls `POST /pair/base-mod/start` with game ID, installation ID, protocol version and adapter version.
2. Game Mods asks Control Center to create a 10-minute pairing request. Control Center stores only a hash of the generated eight-character code and returns the code to the mod.
3. The user signs into Control Center and enters the code in Games → Base Mod Registry. Control Center derives broadcaster identity from the authenticated session; the browser cannot supply another broadcaster ID.
4. Control Center creates a pending installation row, generates a random installation credential, sends only its hash plus a short-lived one-time delivery copy to the installation Durable Object, then marks the installation and pairing request active/approved. The plaintext credential is never returned to the browser or stored in D1.
5. The game mod polls `POST /pair/base-mod/result/{installation_id}` with the pairing code. The Durable Object verifies the code hash and releases the credential once, then deletes the temporary copy.
6. The mod stores the credential in its secure local adapter storage and connects to the WebSocket route.

Pairing approval requires an authenticated active Control Center member. Codes are single-use and expire after 10 minutes. A new installation ID is required to start another request after an existing request has been created.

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

- Credential rotation/recovery UI and automatic cleanup of expired pairing requests.
- Automated reconciliation/repair if the D1 installation update succeeds but the Durable Object or final approval update fails.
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


The Control Center management API also provides administrator-only `GET /api/admin/mod-games/{game_id}/installations` and `POST /api/admin/mod-games/installations/{installation_id}/revoke`. Revocation calls the existing Game Mods Worker, closes the live socket and marks the D1 installation record revoked. Installation status views omit credential hashes.


For the first logging-only acceptance test, Control Center exposes administrator-only `POST /api/admin/mod-games/installations/{installation_id}/test-instruction`. It sends a `diagnostic.log` envelope to that exact installation through the internal Game Mods Worker route. This intentionally bypasses Twitch/EventSub so pairing, WebSocket delivery, logging and acknowledgement can be validated independently before central reward mapping and Event Hub routing are added.
