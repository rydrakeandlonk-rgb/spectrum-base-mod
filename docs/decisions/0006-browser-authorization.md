# ADR 0006: Browser-based game installation authorization

- **Status:** Accepted
- **Date:** 2026-12-01
- **Supersedes:** ADR 0003's player-visible pairing-code experience

## Decision

Players authorize a Spectrum game installation through Spectrum Control Center in their browser. The in-game experience is a single **Connect to Twitch** action. Players never copy, type, or manually approve a pairing code.

The existing short-lived pairing primitive may remain as an internal implementation detail during the authorization handshake. It is a bearer capability between the game process and the Control Center authorization page, not a player-facing verification step.

## Player flow

1. The player opens the shared Spectrum Connections Menu and selects **Connect to Twitch**.
2. The mod creates a durable installation ID and requests an internal authorization transaction from the existing Game Mods Worker.
3. The mod opens the returned Spectrum Control Center authorization URL in the default browser.
4. If the browser has no active Control Center session, Control Center sends the user through its existing Twitch login and returns to the one-time authorization page.
5. Control Center derives the broadcaster identity from the authenticated server-side session, checks active Spectrum membership and approves the pending installation.
6. The Game Mods Worker provisions an installation-scoped credential and makes it available once to the waiting game process.
7. The mod stores the credential using the adapter's protected credential store and connects over the authenticated WebSocket transport.
8. The shared Connections Menu reports the live connection state.

The browser authorization page confirms success. The game process completes the connection independently; it does not require a deep link or manual return action.

## Security requirements

- The browser never supplies the broadcaster Twitch ID. Control Center derives it from the authenticated session.
- Only active Spectrum members can authorize an installation.
- The one-time authorization URL is short-lived, non-cacheable, and restricted to the Base Mod authorization route.
- OAuth return destinations are validated against a strict local-path allowlist to prevent open redirects.
- The installation credential is returned once, is never included in browser HTML, and is stored as a hash server-side.
- The credential is stored locally only through the game adapter's protected credential store.
- Installation ID, broadcaster ID, game ID and runtime session ID remain distinct.
- Revocation invalidates the installation credential and closes its active session.
- Authorization polling uses a conservative interval and honours HTTP 429 retry guidance.

## Reuse and infrastructure

- Reuse the existing Control Center OAuth session, Base Mod registry, Game Mods Worker, Durable Object session and D1 tables.
- Do not create a new Worker, D1 database or KV namespace for this flow.
- Do not modify PEAK, R.E.P.O. or Stardew integrations as part of the Base Mod rollout.
- The browser authorization mechanism is shared SDK functionality. A game adapter supplies only browser launch, protected credential storage, game lifecycle and menu rendering.

## Connection versus gameplay

Authorization and transport do not define game behaviour. The shared SDK validates and dispatches instruction envelopes to registered game-specific handlers. Each game adapter implements only its own instruction handlers and gameplay APIs.

## Acceptance criteria

- A first-time installation opens Control Center from the game.
- An unauthenticated browser can sign in and return to the same authorization transaction.
- An active Spectrum member authorizes the installation without entering a code.
- The game process receives the credential once and establishes a WebSocket session.
- Restarting the game reuses its protected installation credential and reconnects without another browser authorization.
- Revoked installations cannot reconnect.
- Rate limiting does not crash the client; it backs off and continues until authorization expiry.
