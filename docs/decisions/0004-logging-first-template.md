# ADR 0004: Logging-only first template

- **Status:** Accepted
- **Date:** 2026-11-30

## Decision

The first generated game project implements a logging-only instruction handler.

When a valid test instruction arrives, the mod writes a structured log containing safe diagnostic fields such as instruction ID, game ID, event type, received timestamp, and handling result. It then sends an acknowledgement.

It does not spawn items, modify the game world, target players, or trigger any gameplay effect.

## Why

This isolates and verifies the complete Twitch-to-mod connection path before any game-specific gameplay code is introduced.

## Acceptance evidence

A successful test must be visible in both places:

1. The mod log records receipt of the test instruction.
2. Control Center records the corresponding acknowledgement for that instruction.

A transport-level acknowledgement is not proof that a gameplay action happened.
