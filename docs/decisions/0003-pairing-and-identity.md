# ADR 0003: Pairing and installation identity

- **Status:** Accepted direction; protocol details to be specified
- **Date:** 2026-11-30

## Decision

New base-mod installations connect to Control Center through an explicit pairing flow.

The design distinguishes broadcaster, game, installation, runtime session, and in-game player identities. Installation identity is durable across reconnects; runtime session identity is temporary. A future multiplayer adapter may resolve a broadcaster/channel to its corresponding connected player, rather than assuming the lobby host is the target.

## Security requirements

- Pairing codes are short-lived, single-purpose, and rate-limited.
- The user approves pairing through Control Center.
- The mod receives an installation-scoped credential after approval.
- Secrets are stored securely and never written to ordinary logs.
- Generated repositories contain no pre-provisioned credentials.
- Reconnection authenticates the installation and creates a new runtime session.

## Open implementation details

The exact pairing endpoints, token format, rotation/revocation behaviour, heartbeat policy, and reconnect rules must be aligned with the existing Game Mods Worker source audit before implementation. This ADR does not claim those details have already been implemented.
