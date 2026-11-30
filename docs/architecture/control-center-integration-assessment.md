# Control Center and Gateway Integration Assessment

**Reviewed:** 2026-11-30  
**Scope:** Read-only source review of Control Center dashboard/API, central D1 migrations and Game Mods Worker configuration.  
**No production files or settings were changed.**

## Findings

### Control Center currently has no generic game registry

The current dashboard is explicitly game-specific:

- The Games navigation contains fixed entries for Stardew Valley, R.E.P.O., PEAK and Sea of Thieves.
- The HTML template contains dedicated game panels.
- The browser API map contains separate endpoints such as `/api/admin/mods/stardew`, `/api/admin/mods/repo/config` and `/api/admin/mods/peak`.
- `handleManagementApi` has separate per-game route branches, membership checks and service calls.

There is no generic registry-backed game navigation/page flow in the reviewed source. The new integration should introduce one reusable page renderer and registry-driven navigation rather than adding another hardcoded page for every game.

### Current registration and pairing is trusted and server-mediated

Existing self-service pairing routes derive the broadcaster identity from the authenticated Control Center session. The browser submits a pairing code, not an arbitrary broadcaster ID. Control Center checks active membership and calls Game Mods through the existing `SPECTRUM_GAME_MODS` service binding with a server-only dashboard secret.

This is the right security pattern to preserve. New registration and pairing must not let a generated repository choose its own trusted broadcaster identity or receive a permanent platform secret.

### Existing D1 schema is central but game access is specialised

The Control Center uses the existing `CONTROL_DB` database and a consolidated migration stream. The current Stardew-specific migration creates `stardew_mod_access` and `stardew_mod_reward_mappings`; this is not a generic game registry. The migration comment explicitly describes access as private/admin-controlled.

The consolidated migration README identifies `0031` as the next available migration prefix. Historical collisions in earlier prefixes must not be renamed or replayed. Any future registry migration must be additive, reviewed against the live migration state, tested against disposable D1, and applied only through the existing controlled migration process.

### Reuse the existing Game Mods Worker

Control Center already has the `SPECTRUM_GAME_MODS` service binding. The Game Mods Worker already hosts several isolated Durable Object classes:

- `GameHostSession` (Stardew and shared pairing support)
- `RepoHostSession`
- `PeakHostSession`
- R.E.P.O. configuration/coordinator and diagnostics classes

Do not create another Worker or another Twitch OAuth integration. A generic base-mod session likely needs its own narrowly scoped Durable Object class and binding in the existing Worker because the current game-specific session classes have different state and message contracts. That would require an additive Durable Object migration (next tag after the current `v6`), not a new service.

Do not reuse Stardew's gameplay-oriented `GameHostSession` as the generic base-mod runtime merely because it already exists. Its state and command semantics are game-specific.

## Proposed integration shape

### Registry metadata in Control Center

A future additive registry should contain stable game metadata, for example:

- `game_id` (unique, lowercase, URL-safe)
- display name and mod name
- repository URL and optional icon
- loader profile and supported game/loader versions
- supported protocol version range
- registration status
- created/updated timestamps and registration provenance

Keep live connection state, heartbeats, pending instructions and retry state in the Game Mods Durable Object layer. Do not poll or write D1 for routine heartbeats.

A separate mapping may associate a broadcaster, game ID and stable Twitch reward ID with a validated instruction type. Reward inventory remains owned by Reward Manager; the base mod never manages Twitch rewards directly.

### Generic Control Center experience

- One registry-backed Games navigation list.
- One generic game detail view rendered from metadata.
- Shared installation/pairing status, last-seen state, protocol compatibility, reward mapping and instruction/acknowledgement diagnostics.
- Explicit extension points for future game-specific settings; no per-game bespoke UI unless the feature genuinely needs it.

### Generic Game Mods session

Add a base-mod session adapter to the existing Worker. It should own the installation-scoped credential hash, server-bound game/broadcaster/installation identity, one live runtime session, and a bounded pending-instruction queue with deduplication and acknowledgement tracking.

Use a new Durable Object class rather than adding base-mod behaviour to the existing Stardew, R.E.P.O. or PEAK classes. Reuse the existing Worker, service binding, secret boundary and deployment pipeline.

Pairing state can be evaluated for reuse separately; do not assume that a current game-specific pairing route is already generic.

### Event Hub

Keep EventSub signature verification and event intake central. A future registry-driven dispatch path should forward the original Twitch redemption ID, EventSub message ID, reward ID and broadcaster ID. Game Mods resolves the registered game/reward mapping and routes to the installation bound to that broadcaster. Do not let the game mod subscribe to Twitch or replace broadcaster identity with lobby-host identity.

## Open design questions before Cloudflare implementation

1. Can one broadcaster/game have multiple paired installations, and if so, which installation(s) receive a redemption?
2. Does registration require an admin-issued one-time setup code, or can an approved GitHub App/OIDC exchange provide short-lived scoped authorisation?
3. Which registry metadata fields are editable by the generated repository versus locked by an administrator?
4. Should reward-to-instruction mapping be global per game, per broadcaster, or both?
5. What exact diagnostic retention is needed without introducing unnecessary D1 writes?

## Explicit safety constraints

- Do not change production EventSub subscriptions or readiness gates during the base SDK work.
- Do not deploy the new registry or Durable Object until the migration and Worker changes have passed CI and a disposable-environment test.
- Do not create another Worker, D1 database, KV namespace or Twitch OAuth flow unless a source-backed need is demonstrated.
- Existing PEAK, R.E.P.O. and Stardew code remains untouched.
