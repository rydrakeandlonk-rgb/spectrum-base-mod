# ADR 0003: Installation identity and browser authorization

- **Status:** Superseded by ADR 0006
- **Date:** 2026-11-30

## Decision

Installation identity remains durable and installation-scoped. Player-facing authorization is performed through Spectrum Control Center in a browser; short-lived pairing material, if retained internally for a compatibility bridge, is never shown to or entered by the player.

The design distinguishes broadcaster, game, installation, runtime session, and in-game player identities. Installation identity is durable across reconnects; runtime session identity is temporary. A future multiplayer adapter may resolve a broadcaster/channel to its corresponding connected player, rather than assuming the lobby host is the target.

## Security requirements

- The game opens a short-lived, one-time Control Center authorization URL.
- The browser session identifies the Spectrum member; the game does not submit or choose a broadcaster identity.
- Any internal one-time approval secret is short-lived, single-purpose, and rate-limited, and is not displayed to the player.
- The mod receives an installation-scoped credential after approval.
- Secrets are stored securely and never written to ordinary logs.
- Generated repositories contain no pre-provisioned credentials.
- Reconnection authenticates the installation and creates a new runtime session.

## Open implementation details

The browser authorization flow and its internal handshake are specified in ADR 0006. Token rotation/revocation, heartbeat policy, and reconnect rules remain governed by the connection lifecycle documentation.
