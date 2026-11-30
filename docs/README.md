# Documentation Index

This directory is the design and implementation reference for Spectrum Base Mod.

## Architecture

- [System overview](architecture/system-overview.md) — end-to-end architecture, identity model, and component responsibilities.
- [Platform boundaries](architecture/platform-boundaries.md) — source-of-truth ownership and security boundaries.
- [Current platform reconciliation](architecture/current-platform-reconciliation.md) — source-level findings from Event Hub and the existing Game Mods Worker.
- [Control Center integration assessment](architecture/control-center-integration-assessment.md) — current hardcoded dashboard/API design, D1 migration constraints and proposed generic registry/session shape.

## Decisions

- [ADR 0001: Foundation scope](decisions/0001-foundation-scope.md)
- [ADR 0002: Centralised Twitch redemptions](decisions/0002-central-redemptions.md)
- [ADR 0003: Pairing and installation identity](decisions/0003-pairing-and-identity.md)
- [ADR 0004: Logging-first template](decisions/0004-logging-first-template.md)
- [ADR 0005: Shared runtime target framework](decisions/0005-shared-runtime-target.md)

## Protocol

- [Instruction envelope](protocol/instruction-envelope.md) — proposed base protocol v1, identity rules, idempotency and receipt acknowledgement.

## Development

- [Template generation and game registration](development/template-generation.md)
- [Game adapter contract](development/game-adapter-contract.md)
- [Logging-first end-to-end test plan](development/testing-strategy.md)

## Roadmap

- [Implementation plan](roadmap/implementation-plan.md)

## Status

The architecture, source reconciliation, protocol core and initial CI are under review in [PR #1](https://github.com/rydrakeandlonk-rgb/spectrum-base-mod/pull/1). The proposed protocol is not connected to deployed pairing or delivery endpoints. No existing mod, Worker, EventSub setting or production database has been changed.
