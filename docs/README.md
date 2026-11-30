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

- [Instruction envelope](protocol/instruction-envelope.md) — v1 instruction and acknowledgement wire contract.
- [Connection lifecycle](protocol/connection-lifecycle.md) — draft pairing, authenticated session, heartbeat, reconnect and revocation lifecycle.

## Development

- [Template generation](development/template-generation.md)
- [Game registration and manifest](development/game-registration.md)
- [Game adapter contract](development/game-adapter-contract.md)
- [Logging-first end-to-end test plan](development/testing-strategy.md)

## Roadmap

- [Implementation plan](roadmap/implementation-plan.md)

## Status

The protocol SDK now includes a transport abstraction and receive/process/acknowledge runtime loop, plus a validated game manifest model and schema. The local fake-transport harness exercises the loop without a live Worker or game loader. Pairing, authenticated WebSocket transport, durable installation storage, Control Center registry/page and loader bootstrap remain unimplemented. No existing mod, Worker, EventSub setting or production database has been changed.
