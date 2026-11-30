# Template Generation and Game Registration

**Status:** Proposed workflow

## Desired developer experience

1. Create a new repository from the Spectrum Base Mod template.
2. Run guided setup and provide game metadata and loader profile.
3. Generate the game-specific project configuration and minimal adapter.
4. Register the game with Spectrum Control Center.
5. Control Center creates a generic game page from the shared page template.
6. Build and install the generated mod.
7. Pair the installation through Control Center.
8. Confirm connection diagnostics.
9. Redeem the configured test Channel Point reward.
10. Confirm the mod logs receipt and Control Center records acknowledgement.

## GitHub template versus registration

GitHub's template feature only creates a repository copy. It cannot register a game or create a Control Center page. Those require a protected registration API and an authorised setup workflow.

## Metadata

Collect and validate:

- Stable game ID (lowercase, URL-safe, unique).
- Game display name and mod display name.
- Game/mod repository URLs.
- Loader/runtime profile and supported version range.
- Protocol compatibility version.
- Optional icon/branding and installation guidance.

The loader profile must be explicit. Do not infer BepInEx, SMAPI or another loader solely from the game name.

## Registration security

Prefer a short-lived, narrowly scoped registration credential or an approved GitHub App/OIDC exchange over a long-lived shared secret committed to a generated repository. Validate metadata, enforce game-ID uniqueness and make registration idempotent. Record registration provenance.

## Generic game page

Initially expose shared capabilities only:

- Registered game identity and mod version.
- Pairing instructions and approval state.
- Installation/session connection state and last seen.
- Protocol compatibility and diagnostics.
- Test reward mapping/status.
- Recent instruction delivery and acknowledgement outcomes.

Game-specific controls require explicit extension points; do not create bespoke pages for each game.

## Template repository hygiene

- Keep the template free of game-specific assets and secrets.
- Mark placeholders clearly and fail setup when required metadata is missing.
- Generate a new game ID and repository identity for every project.
- Keep the base template's own identity separate from generated games.
- Include CI build/test validation before enabling GitHub's Template Repository setting.
