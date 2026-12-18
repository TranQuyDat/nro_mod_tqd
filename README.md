# DragonBoy Mod

BepInEx/Harmony mod for the Mono/Unity 5.6 DragonBoy250 build. The current code includes AutoMap from saved routes, route recording, a map-selection menu, selected game input hooks, and F10 window minimize/restore.

The Auto Play, Auto Pickup, Auto Revive, and other `ActionManager` actions are not implemented yet; their menu toggles are placeholders. The PNG/ICO files in `Assets/` are not currently loaded by the game.

For the full runtime flow, event wiring, data format, limitations, and per-file responsibilities, see [MOD_FLOW_AND_CLASSES.md](./MOD_FLOW_AND_CLASSES.md).

## Project structure

- `Scripts/Core/`: plugin entry point, event bus, and commands.
- `Scripts/Features/`: AutoMap, route recording, movement, and teleport features.
- `Scripts/Data/`: map edges, route state, and settings data.
- `Scripts/Integration/`: Harmony patches and window integration.
- `Scripts/UI/`: menu, layouts, reusable controls, and drawing helpers.
- `Tools/AccountKeyring/`: standalone Python account keyring helper.
- `Assets/`: image and icon assets.

## Build

```sh
dotnet build DragonBoyMod.csproj --configuration Release
```

The project targets .NET Framework 3.5 for the game's Unity 5.6 Mono runtime. By default, `GameRoot` points to `../../Games/DragonBoy250_pc` relative to the project. Override it for another installation:

```sh
dotnet build DragonBoyMod.csproj --configuration Release -p:GameRoot="C:\Games\DragonBoy250_pc"
```

Copy `bin/Release/net35/DragonBoyMod.dll` into the game's `BepInEx/plugins` folder.
