# ADR 0001: New-game foundation scope

- **Status:** Accepted
- **Date:** 2026-11-30

## Context

The existing game integrations have evolved independently and contain game-specific behaviour and connection assumptions. Retrofitting them would increase risk and tie the foundation to legacy implementation details.

## Decision

Build a clean, reusable base mod for future game integrations. Do not migrate or rewrite the existing PEAK, R.E.P.O., or Stardew Valley mods as part of this project.

The first milestone is connection and diagnostics only. A generated mod must pair, connect, receive a test Channel Point instruction, log it, and acknowledge it. It must not perform a gameplay action.

## Consequences

- This repository is the source of truth for the base-mod project, its architecture, template, SDK, and developer documentation.
- The existing `spectrum-cloudflare` repository remains the source of truth for platform services and their runtime implementation.
- Existing game repositories remain independent and unchanged.
- Shared code is introduced for new projects only.
- Game-specific mechanics remain outside the shared foundation.
