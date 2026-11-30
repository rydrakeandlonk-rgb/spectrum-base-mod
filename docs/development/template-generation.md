# Template Generation and Game Registration

**Status:** Proposed workflow

## Desired developer experience

1. Open the Spectrum Base Mod template repository.
2. Use the GitHub template to create a new game repository.
3. Run a guided setup workflow and provide the game's metadata.
4. Generate the game-specific project configuration and minimal adapter.
5. Register the game with Spectrum Control Center.
6. Control Center creates a game entry using its generic game-page template.
7. Build and install the generated mod.
8. Pair the installation through Control Center.
9. Confirm connection diagnostics.
10. Redeem the configured test Channel Point reward.
11. Confirm the mod logs receipt and Control Center records acknowledgement.

## Important distinction

GitHub's template feature creates a repository copy. It does not, by itself, register a game or create a Control Center page. That requires an explicit registration workflow and a protected Control Center API.

## Metadata

The setup flow should collect and validate at least:

- Stable game ID (lowercase, URL-safe, unique).
- Game display name.
- Mod display name.
- Mod repository URL.
- Game loader/runtime and supported version range.
- Protocol compatibility version.
- Optional icon/branding and installation instructions.

Avoid collecting secrets as ordinary template inputs.

## Registration security

The registration flow must be explicitly authorised. Prefer a short-lived, narrowly scoped registration credential or an approved GitHub App/OIDC-based exchange over a long-lived shared secret committed to the generated repository.

The Control Center must validate metadata, enforce stable game-ID uniqueness, and record who/what registered the game. Registration must be safe to retry without creating duplicate game entries.

## Generic game page

The generated page should initially expose only the shared capabilities:

- Registered game identity and mod version.
- Pairing instructions and approval status.
- Current installation/session connection state.
- Last heartbeat/last seen information.
- Protocol compatibility and basic diagnostics.
- Test reward mapping/status.
- Recent instruction delivery and acknowledgement results.

Game-specific controls can be added later through explicit extension points. Do not build a bespoke page for every new game.

## Template repository hygiene

- Keep the template free of game-specific assets and secrets.
- Mark every placeholder clearly.
- Include a setup validation step that fails on unfilled required metadata.
- Ensure generated projects receive a new game ID and repository identity.
- Keep the base template's own identity distinct from every generated game.
