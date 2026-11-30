# Implementation Roadmap

**Status:** Planning baseline  
**Rule:** No production runtime changes until the relevant design and acceptance criteria are agreed.

## Phase 0 — Foundation documentation

- [x] Establish this repository as the home of the base-mod project.
- [x] Record the clean-slate scope and keep existing mods out of migration scope.
- [x] Record central redemptions, pairing, and logging-first decisions.
- [x] Define component boundaries and the initial instruction contract.
- [ ] Reconcile protocol details against the current Game Mods Worker audit.
- [ ] Record remaining open questions and finalise the first implementation design.

## Phase 1 — Game registry and generic Control Center page

- Define the game metadata schema and stable game ID rules.
- Design a protected, idempotent game-registration endpoint.
- Design how the generic Control Center page discovers and displays registered games.
- Define registration authorisation and credential lifecycle.
- Verify that the design reuses existing Control Center storage and routing patterns.

**Exit criteria:** A test game can be registered safely and appears as a generic game page without a bespoke page implementation.

## Phase 2 — Shared connection protocol

- Finalise pairing and installation identity.
- Finalise session creation, reconnect, heartbeat, and disconnect semantics.
- Finalise instruction envelope, acknowledgement schema, expiry, and retry behaviour.
- Define safe diagnostics and logging fields.
- Align the design with the existing Game Mods Worker without breaking current integrations.

**Exit criteria:** Protocol contract and server/client responsibilities are documented and testable.

## Phase 3 — Base mod runtime

- Create the shared SDK/runtime structure.
- Implement pairing and connection lifecycle.
- Implement structured diagnostics.
- Implement the logging-only instruction handler.
- Implement acknowledgement and duplicate handling.
- Add automated tests for protocol and lifecycle behaviour.

**Exit criteria:** A local test harness can connect a base mod, deliver a test instruction, log receipt, and verify acknowledgement.

## Phase 4 — GitHub template and registration automation

- Enable/use GitHub Template Repository behaviour.
- Add guided project setup and metadata validation.
- Generate game-specific configuration and adapter placeholders.
- Add secure Control Center registration.
- Add build/package workflow and setup documentation.

**Exit criteria:** A new game repository can be generated and registered without hand-editing platform internals.

## Phase 5 — First real-game proof

- Select a first game and confirm its loader/runtime.
- Generate a fresh project from the template.
- Build and install it in the game.
- Pair it with Control Center.
- Redeem the test Channel Point reward.
- Verify mod log receipt and Control Center acknowledgement.

**Exit criteria:** The full Twitch-to-mod logging-only acceptance test passes in a real game.

## Phase 6 — Future game-specific features

Only after the logging-only foundation is proven should a game project add gameplay actions. Keep those actions in the game's adapter or feature modules; do not move game-specific mechanics into the shared transport SDK.

## First end-to-end acceptance test

1. Generate a blank game project from this template.
2. Register the game and confirm its Control Center page exists.
3. Build and install the mod.
4. Launch the game and pair the installation.
5. Confirm the page reports a healthy connection.
6. Redeem the configured test reward on the linked Twitch channel.
7. Confirm the mod log records the instruction ID and receipt.
8. Confirm Control Center displays the matching acknowledgement.
9. Confirm no gameplay action occurred.
