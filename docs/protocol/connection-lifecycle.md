# Base Mod Connection Lifecycle — Draft

**Status:** The initial installation-scoped Durable Object transport is merged to `spectrum-cloudflare` main and the Game Mods Worker is deployed. Control Center remains held pending explicit D1 migrations 0031/0032; live pairing and instruction delivery have not yet been tested. Browser-facing pairing, SDK transport integration and end-to-end routing remain outstanding.  
**Purpose:** Define the common lifecycle that the SDK transport and existing Game Mods Worker adapter will implement.

## Design constraints

- Reuse the existing Game Mods Worker and Control Center service binding.
- Keep Control Center responsible for Twitch OAuth and pairing approval.
- Keep the installation credential private to the mod and server; never return it to browser JavaScript.
- Bind game, installation and broadcaster identity on the server during pairing.
- Issue a new runtime session ID on every successful connection; never rotate the persistent installation ID during reconnect.
- Treat every client message as untrusted. The server derives target identity from the authenticated installation record.
- Do not reuse Stardew, PEAK or R.E.P.O. message contracts as if they were already generic.
- Acknowledgement means protocol-level handling, not gameplay completion.

## Lifecycle

### 1. Pairing

1. The mod starts an unauthenticated, short-lived pairing request for its registered game.
2. Control Center requires the user to be signed in and explicitly chooses/derives the broadcaster identity.
3. The user approves the pairing request in Control Center.
4. The platform binds the resulting installation record to `game_id`, `installation_id` and `broadcaster_user_id`.
5. The mod receives an installation-scoped credential once, over the approved pairing channel.
6. The server stores only a credential hash and metadata needed to authenticate/revoke the installation.

The generic Worker transport prototype now has installation-scoped provision, revoke, status and instruction routes. A first browser-facing pairing approval and one-time credential delivery path is now implemented on the same Cloudflare feature branch; automated recovery/reconciliation and runtime validation remain outstanding. Pairing codes must be short-lived, single-use, rate-limited and bound to one pending request.

### 2. Authenticated connection

The SDK's `IBaseModTransport.ConnectAsync` is responsible for presenting the installation credential over TLS and opening the authenticated transport. The server resolves the installation record and does not trust a client-provided broadcaster ID.

After authentication, the server sends a session-ready frame containing:

- `type: session.ready`
- `protocol_version`
- `game_id`
- `installation_id`
- `broadcaster_user_id`
- `session_id` (new for this connection)
- `server_time`

The client validates the server-bound context against its paired installation before accepting instructions.

### 3. Heartbeat

- Client sends `session.ping` with a monotonically increasing or unique ping ID.
- Server replies `session.pong` with the same ping ID and server time.
- Heartbeat interval and timeout are server policy and should be tuned from observed Worker behaviour.
- Heartbeats remain in the Durable Object/session layer; do not write a D1 row for every ping.

### 4. Instruction delivery

- Server sends the v1 `instruction` envelope.
- The client validates protocol version, expiry, game, installation and broadcaster identity.
- The logging-first handler writes one diagnostic entry.
- The client sends `instruction.ack` with the matching instruction ID.
- The server correlates the acknowledgement to the authenticated session and pending instruction. It ignores client-supplied identity as authority.

The instruction and acknowledgement body schemas are defined in [Instruction Envelope](instruction-envelope.md).

### 5. Reconnect

- A reconnect creates a new `session_id`.
- The persistent `installation_id` and broadcaster binding remain unchanged.
- Unacknowledged, unexpired instructions may be redelivered.
- The client consults its persistent result store before repeating a handled instruction.
- The server rejects credentials for revoked or disabled installations.

### 6. Revocation and shutdown

- Control Center revocation invalidates the installation credential and closes its active session.
- The Worker must reject subsequent reconnects using the revoked credential.
- Client shutdown sends a best-effort close frame and disposes transport resources.
- A lost connection is detected through heartbeat timeout and normal WebSocket close/error handling.

## Draft frame catalogue

| Direction | Frame | Purpose |
|---|---|---|
| Server → client | `session.ready` | Confirm authenticated, server-bound identity and session |
| Client → server | `session.ping` | Liveness check |
| Server → client | `session.pong` | Liveness response |
| Server → client | `instruction` | Deliver a centrally routed redemption instruction |
| Client → server | `instruction.ack` | Acknowledge protocol-level handling |
| Server → client | `session.error` | Bounded protocol/session error |
| Either direction | WebSocket close | Normal shutdown/revocation |

All frames must have a bounded size and explicit protocol version. Unknown message types must not trigger arbitrary dispatch or gameplay behaviour.

## Still to resolve before production pairing and end-to-end use

1. Exact pairing and WebSocket routes, based on the current Worker router and auth patterns.
2. Whether one broadcaster/game can have multiple paired installations and how a redemption selects recipients.
3. Exact credential format, rotation, expiry and revocation mechanics.
4. Whether a server-side session-ready response includes the protocol version selected by negotiation or the only supported version.
5. Queue capacity, delivery retry cadence, acknowledgement timeout and retention policy.
6. Validate the new `BaseModSession` Durable Object, binding and WebSocket lifecycle through Wrangler dry-run and runtime tests; avoid D1 heartbeat writes.
7. The exact registration trust mechanism (GitHub App/OIDC exchange versus one-time admin-issued setup grant).

The prototype adds a draft D1 registry migration and a new `BaseModSession` Durable Object binding on an isolated feature branch. Neither is applied or deployed. Production configuration must remain unchanged until CI, disposable D1 tests, review and the approved deployment workflow succeed.
