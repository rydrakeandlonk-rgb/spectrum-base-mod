# Implementation Roadmap

**Status:** Active foundation build  
**Rule:** Build the new foundation in this repository; do not migrate or alter existing game mods.

## Phase 0 — Platform reconciliation and protocol

- [x] Establish this repository as the home of the base-mod project.
- [x] Record clean-slate scope and central-redemption/pairing/logging-first decisions.
- [x] Audit Event Hub redemption forwarding and Game Mods Worker pairing/session/acknowledgement patterns.
- [x] Record current PEAK, R.E.P.O. and Stardew differences.
- [x] Define the proposed instruction envelope, identity model and protocol-level acknowledgement.
- [x] Define the game-adapter boundary and first end-to-end test plan.
- [x] Audit Control Center's current per-game dashboard/API patterns, D1 migration stream and Game Mods Durable Object bindings.
- [ ] Confirm final protocol details against the registration and generic gateway design.

## Phase 1 — SDK protocol core and test harness

- [x] Add typed instruction/acknowledgement models and strict identity/expiry validation.
- [x] Add the logging-only instruction processor and result-store abstraction.
- [x] Add unit tests for valid handling, duplicate handling, broadcaster mismatch, expiry and unsupported instruction types.
- [x] Add GitHub Actions restore/build/test workflow; initial CI build and tests passed.
- [ ] Add a local transport/harness that exercises serialisation and acknowledgement framing.
- [ ] Add a durable loader-specific result-store implementation before claiming restart-safe deduplication.

**Current exit criteria:** SDK core builds and passes unit tests. A local transport harness and persistent result store are still required.

## Phase 2 — Game registry and generic Control Center page

- Define validated game metadata and stable game ID rules.
- Design an authenticated, idempotent registration endpoint.
- Design generic game-page discovery/rendering and diagnostics.
- Replace hardcoded game navigation additions with registry-driven entries while preserving existing game pages.
- Use the existing Control Center D1 database. Its consolidated migration stream identifies `0031` as the next available prefix; reconcile the live migration state and test on disposable D1 before adding/applying a migration.
- Reuse the existing Control Center-to-Game Mods service binding.

**Exit criteria:** A test game can be registered safely and appears as a generic game page without bespoke page code.

## Phase 3 — Shared pairing and connection transport

- Add a generic base-mod session adapter to the existing Game Mods Worker.
- Use a separate BaseModSession Durable Object class rather than mixing generic state into Stardew, R.E.P.O. or PEAK sessions. Current Worker migrations end at `v6`; any new class requires an additive migration.
- Finalise pairing and installation identity, including multiple-installation policy.
- Finalise session creation, reconnect, heartbeat and revocation.
- Implement generic instruction ingress, routing, deduplication, queue and acknowledgement.
- Preserve broadcaster identity through every stage and preserve the corresponding in-game player target when a game adapter later executes multiplayer actions.
- Add integration tests against a local Worker/test harness.

**Exit criteria:** A test installation can pair, connect, receive and acknowledge a diagnostic instruction.

## Phase 4 — Loader template and project generation

- Add the first loader bootstrap profile after confirming the chosen target game.
- Add guided metadata setup and project generation.
- Add secure Control Center registration.
- Add build/package workflow and setup documentation.
- Enable GitHub Template Repository only after the scaffold is validated.

**Exit criteria:** A fresh game repository can be generated, built, registered and paired without hand-editing platform internals.

## Phase 5 — Real-game proof

- Select a first game and confirm its loader/runtime.
- Generate a fresh project from the template.
- Build and install it in the game.
- Pair it with Control Center.
- Redeem the test Channel Point reward.
- Verify one diagnostic log and one correlated acknowledgement.

**Exit criteria:** The logging-only end-to-end acceptance test passes in a real game.

## Phase 6 — Future game-specific features

Only after the logging-only foundation is proven should a game project add gameplay actions. Keep gameplay mechanics in game-specific adapters or feature modules.

## Acceptance test

1. Generate a blank game project.
2. Register it and confirm its generic Control Center page exists.
3. Build and install the mod.
4. Pair the installation and confirm connection health.
5. Redeem the configured test reward on the linked Twitch channel.
6. Confirm the mod logs the instruction once.
7. Confirm Control Center displays the matching acknowledgement.
8. Confirm no gameplay action occurred.
