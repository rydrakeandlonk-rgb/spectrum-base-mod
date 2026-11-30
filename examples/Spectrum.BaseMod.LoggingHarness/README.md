# Spectrum Base Mod Logging Harness

A small Windows console harness for validating the shared Base Mod pairing and transport before choosing a game loader. It is an acceptance-test client, not a game mod.

## Prerequisites

- Windows (uses Windows DPAPI to protect the installation credential for the current Windows user).
- .NET 8 SDK.
- A game ID registered in Control Center by an administrator.
- The Control Center D1 migrations 0031/0032 applied and the Control Center deployment completed.

## Run

A Windows x64 build is also published as the GitHub Actions artifact `spectrum-base-mod-logging-harness-win-x64` (30-day retention) after CI succeeds. It is self-contained for Windows x64 and does not require a separate .NET runtime installation.

From this directory:

```powershell
dotnet run -- --game-id base-mod-test
```

The first run requests a pairing code and displays it in the console. Keep the process running, open Control Center → Game Pairing, and approve the code while signed in to the Twitch account that should own the installation.

After approval, the harness retrieves the credential once and stores it encrypted with Windows DPAPI under the current user's Local AppData. It then connects to the shared Game Mods Worker, receives instructions, writes the logging instruction to the console and acknowledges it.

Subsequent runs reuse the protected installation credential:

```powershell
dotnet run -- --game-id base-mod-test
```

To remove the saved local credential and pair again:

```powershell
dotnet run -- --game-id base-mod-test --forget
dotnet run -- --game-id base-mod-test
```

To force a new installation pairing directly:

```powershell
dotnet run -- --game-id base-mod-test --force-pair
```

An alternate HTTPS Game Mods Worker origin can be supplied with `--worker-url`.

## Test the instruction path

After the harness reports that it is connected:

1. In Control Center → Base Mod Registry, an administrator loads the installation list for the game ID.
2. Select **Test** beside this exact installation.
3. The harness should print a `Spectrum instruction handled` log line.
4. The Durable Object should accept the acknowledgement and mark the instruction handled.

This validates pairing → authenticated WebSocket → instruction delivery → logging → acknowledgement without depending on Twitch EventSub or game-specific gameplay code.

The harness intentionally has no gameplay API. The first real game adapter will reuse the same pairing client, WebSocket transport and runtime, then implement the loader-specific credential store and game lifecycle hooks.
