# Implementation Roadmap

**Status:** Active foundation build — SDK transport and Cloudflare pairing/session prototype implemented on draft PRs; no production migration or deployment yet.  
**Rule:** Build the new foundation in this repository; do not migrate or alter existing game mods.

## Phase 0 — Platform reconciliation and protocol

- [x] Establish this repository as the home of the base-mod project.
- [x] Record clean-slate scope and central-redemption/pairing/logging-first decisions.
- [x] Audit Event Hub, Game Mods Worker and Control Center source patterns.
- [x] Define instruction envelope, identity model and protocol-level acknowledgement.
- [x] Define the game-adapter boundary and first end-to-end test plan.

## Phase 1 — SDK protocol core and local runtime harness

- [x] Add typed instruction/acknowledgement models and identity/expiry validation.
- [x] Add bounded snake_case JSON serialization.
- [x] Add logging-only instruction processing and duplicate-result store abstraction.
- [x] Add transport interface and shared receive/process/acknowledge runtime loop.
- [x] Add fake-transport tests for delivery, acknowledgement, cancellation and concurrent-run protection.
- [x] Add bounded file-backed acknowledgement storage with restart persistence and corruption/size guards.
- [x] Add game manifest model, validator, JSON Schema and sample.
- [x] Add GitHub Actions restore/build/test/package workflow; 29 tests pass and the prerelease SDK artifact is uploaded.
- [ ] Add loader-specific secure storage for paired credentials.

**Current exit criteria:** The loader-independent runtime, pairing client and WebSocket transport compile and pass automated tests. A loader adapter must still supply protected credential storage, bootstrap and game lifecycle integration.

## Phase 2 — Game registry and generic Control Center page

- [x] Define public game metadata and validation rules.
- [x] Document secure, idempotent registration workflow and trust boundaries.
- [ ] Implement authenticated registration endpoint.
- [ ] Add registry storage to existing Control Center D1 after migration-state reconciliation and disposable-D1 testing.
- [ ] Add generic registry-backed game navigation and detail page while preserving existing game pages.
- [ ] Reuse the existing Control Center-to-Game Mods service binding.

**Exit criteria:** An authorised test game can be registered. Generated per-game detail pages and registry-backed navigation still need implementation.

## Phase 3 — Shared pairing and connection transport

- [x] Define loader-independent transport interface.
- [ ] Add generic base-mod session adapter to the existing Game Mods Worker.
- [ ] Use a separate BaseModSession Durable Object rather than mixing generic state into existing game sessions.
- [ ] Finalise pairing and installation identity, including multiple-installation policy.
- [ ] Implement authenticated WebSocket transport, reconnect, heartbeat and revocation.
- [ ] Implement generic instruction ingress, routing, deduplication, queue and acknowledgement.
- [ ] Add integration tests against a local Worker/test harness.

**Exit criteria:** The code paths and automated tests exist. The Windows logging acceptance harness is built in CI. A live deployed pairing → WebSocket → diagnostic log → acknowledgement test remains outstanding.

## Phase 4 — Loader template and project generation

- [ ] Select a first game and confirm its loader/runtime.
- [ ] Add the first loader bootstrap profile.
- [ ] Add guided metadata setup and project generation.
- [ ] Add secure Control Center registration workflow.
- [ ] Add build/package workflow and installation documentation.
- [ ] Enable GitHub Template Repository only after the scaffold is validated.

**Exit criteria:** A fresh game repository can be generated, built, registered and paired without hand-editing platform internals.

## Phase 5 — Real-game proof

- [ ] Generate a fresh game project from the base template.
- [ ] Build and install it in the game.
- [ ] Pair it with Control Center.
- [ ] Redeem the test Channel Point reward.
- [ ] Verify one diagnostic log and one correlated acknowledgement.

**Exit criteria:** The logging-only end-to-end acceptance test passes in a real game.

## Phase 6 — Future game-specific features

Only after the logging-only foundation is proven should a game project add gameplay actions. Keep gameplay mechanics in game-specific adapters or feature modules.
