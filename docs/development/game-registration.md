# Game Manifest and Registration Contract

**Status:** Metadata v1 defined in the SDK; registration API is not implemented.

## Purpose

Each generated game repository contains one public `spectrum.game.json` manifest. It describes the game integration and its compatibility range. It contains no secrets, Twitch credentials, pairing tokens, installation identifiers or deployment credentials.

## Fields

| Field | Purpose |
|---|---|
| `schema_version` | Manifest format version; currently 1 |
| `game_id` | Stable lowercase URL-safe identifier, unique in the registry |
| `display_name` | Game name shown in Control Center |
| `mod_name` | Name of the integration/mod |
| `repository_url` | HTTPS source repository |
| `loader_profile` | Loader adapter profile identifier; selected per game |
| `game_version` | Optional supported/tested game version label |
| `mod_version` | Mod release version |
| `protocol.minimum/maximum` | Inclusive supported protocol range |

The manifest is validated by the SDK and against the JSON Schema in `schemas/game-manifest.schema.json`.

## Registration workflow

1. A project is generated with its own stable `game_id` and manifest.
2. A maintainer triggers registration from the new repository's setup workflow.
3. The workflow obtains a short-lived, narrowly scoped registration grant through an approved platform identity mechanism or a one-time admin-issued code.
4. Control Center validates the manifest, checks repository ownership/approval policy, and performs an idempotent upsert by `game_id`.
5. Control Center creates no arbitrary per-repo secrets and returns only registration status and the generic game-page URL.
6. The generic Games navigation discovers registered entries from the registry.

The exact GitHub identity exchange is intentionally not selected yet. Do not use a long-lived Control Center secret stored in every generated repository.

## Trust and edit policy

Repository authors may propose display metadata, repository URL, mod version and protocol compatibility. Control Center must validate and apply server-side policy. Stable game ID ownership, approval state, loader support status and privileged capability flags remain platform-controlled. A repository cannot grant itself trusted status by editing its manifest.

Registration must be idempotent: repeated workflow runs update permitted metadata for the same authorised repository/game ID, not create duplicate games.

## Current implementation boundary

The manifest model and validator are SDK code. The schema and sample file are committed. There is no live registration endpoint, D1 registry table, GitHub App/OIDC trust exchange or generated Control Center page yet.
