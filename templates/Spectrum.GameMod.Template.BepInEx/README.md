# Spectrum Base Mod — BepInEx 5 / Unity adapter

This is the first ready-to-install loader adapter for the empty Spectrum game-mod template.

It supplies:

- A BepInEx 5 plugin entry point.
- F8 to open and close the shared Spectrum Connections Menu.
- The common menu presentation and Connect to Twitch / Disconnect actions.
- Browser launch through Spectrum Control Center.
- Main-thread dispatch for Unity UI and browser launch.
- Windows DPAPI-protected per-user installation credentials.
- Persistent instruction acknowledgement storage.
- Automatic reconnect when a previously authorized game starts.
- No game-specific gameplay handlers.

## Important template values

Before using this as the basis of a new game mod, change these constants in `SpectrumBaseModPlugin.cs`:

- `GameId` — the stable lowercase ID registered in Control Center.
- `PluginGuid` — unique BepInEx plugin GUID for the new game mod.
- `PluginName` — display name.
- `PluginVersion` — mod release version.

The placeholder game ID is `spectrum-template`. It must be registered and enabled in Control Center before first-time authorization can succeed.

## Install the built template

The CI artifact contains the plugin and its managed dependencies. Extract the contents into the game's BepInEx installation. The plugin folder is:

```
BepInEx/plugins/SpectrumBaseMod/
```

The game itself supplies BepInEx and Unity assemblies; those are not bundled.

## First connection

1. Launch the game.
2. Press F8.
3. Select **Connect to Twitch**.
4. Complete the Spectrum Control Center authorization in the browser.
5. The game connects automatically and the menu reports its connection state.

On subsequent launches, the adapter restores the protected installation credential and reconnects without opening the browser again.

## Platform support

This initial credential-store implementation uses Windows DPAPI and therefore currently targets Windows. Other platforms need an equivalent OS-backed protected credential store before they should be advertised as supported.

## Extending gameplay

Add game-specific `IBaseModInstructionHandler` implementations through `CreateInstructionHandlers()`. Keep all item spawning, player effects, world interactions and other game APIs out of the shared connection code. Unity/game API calls must be marshalled onto the Unity main thread.
