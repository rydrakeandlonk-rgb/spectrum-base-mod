# ADR 0002: Centralised Twitch redemptions

- **Status:** Accepted
- **Date:** 2026-11-30

## Decision

Twitch Channel Point redemption handling is centralised in Spectrum Control Center and the existing Event Hub pipeline.

The Control Center owns Twitch authorisation, reward inventory integration, reward IDs, and mapping a reward to a registered game instruction. Event Hub verifies and forwards Twitch events. The Game Mods Worker delivers the resulting instruction to the correct game installation/session.

The mod does not connect to Twitch directly and does not store Twitch OAuth credentials.

## Consequences

- Reward identity is based on stable Twitch reward IDs, not display titles.
- The verified broadcaster/channel identity and source event identifier must survive the complete pipeline.
- A game-specific page can configure or inspect the game's mapping without creating a second reward inventory.
- The initial base-mod handler logs the instruction and acknowledges it; it does not execute gameplay behaviour.
