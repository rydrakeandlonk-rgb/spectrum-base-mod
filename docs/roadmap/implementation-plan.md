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
- [ ] Confirm final protocol details against the registration and generic gateway design.

## Phase 1 — SDK protocol core and test harness

- Implement typed instruction/acknowledgement models and strict validation.
- Implement idempotent instruction handling and structured diagnostic logging.
- Add unit tests for valid, invalid, duplicate, expired and mismatched-target instructions.
- Add CI build/test workflow.
- Keep transport behind an interface until the generic Game Mods routes are designed.

**Exit criteria:** SDK core builds and passes tests; a local harness can handle a synthetic instruction exactly once and produce a correlated acknowledgement.

## Phase 2 — Game registry and generic Control Center page

- Define validated game metadata and stable game ID rules.
- Design an authenticated, idempotent registration endpoint.
- Design generic game-page discovery/rendering and diagnostics.
- Reuse existing Control Center storage and routing patterns; no new Worker unless source audit proves it necessary.

**Exit criteria:** A test game can be registered safely and appears as a generic game page without bespoke page code.

## Phase 3 — Shared pairing and connection transport

- Finalise pairing and installation identity.
- Finalise session creation, reconnect, heartbeat and revocation.
- Implement generic instruction ingress, routing, deduplication, queue and acknowledgement.
- Preserve broadcaster identity through every stage.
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
