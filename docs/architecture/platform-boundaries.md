# Platform Boundaries

This document defines which system owns each responsibility. These boundaries prevent duplicate sources of truth and keep the base mod small.

| Responsibility | Owner | Base mod involvement |
|---|---|---|
| Twitch OAuth and broadcaster authorisation | Control Center | None; never receives Twitch tokens |
| Twitch reward inventory and CRUD | Reward Manager / Control Center | None |
| Central reward-to-game mapping | Control Center | Receives resulting instruction only |
| EventSub verification and event intake | Event Hub | None |
| Verified event forwarding | Event Hub | None |
| Game registration metadata | Control Center game registry | Supplies metadata during setup |
| Generic game dashboard page | Control Center | Reports diagnostics to it |
| Installation pairing and approval | Control Center + Game Mods Worker | Runs pairing client flow |
| Connection/session transport | Game Mods Worker | Connects using installation-scoped credential |
| Instruction routing and delivery | Game Mods Worker | Receives instruction |
| Receipt logging and acknowledgement | Base Mod SDK/runtime | Implements |
| Game-specific API and gameplay action | Generated game's adapter | Future game-specific implementation |
| Charity fundraiser, donation and milestone logic | Charity worker/app | None |

## Security boundaries

- Twitch OAuth credentials remain server-side in Control Center.
- A generated mod receives only the credential required for its own game installation.
- A template repository contains no live credentials, secrets, or pre-provisioned installation tokens.
- Registration and pairing use short-lived, scoped credentials or codes.
- The server derives the authenticated installation identity from the credential/session; it must not trust a client-supplied identity as proof.
- Logs must not print pairing secrets, access credentials, or full authentication payloads.

## Existing game integrations

Existing PEAK, R.E.P.O., and Stardew Valley mods are not being migrated to this SDK. Their current behaviour and production connections remain unchanged. The base foundation is for new projects only.

## Source audit reference

Existing worker routes, pairing flows, session handling, and platform discrepancies are documented in the [Spectrum Cloudflare foundation audit](https://github.com/rydrakeandlonk-rgb/spectrum-cloudflare/tree/feat/spectrum-mod-foundation/docs/spectrum-mod-foundation). Treat those audit documents as a snapshot of the existing implementation, not as permission to retrofit it.
