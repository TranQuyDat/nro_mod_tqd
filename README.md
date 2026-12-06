# DragonBoy Mod

This is a clean-room BepInEx mod for the Mono/Unity 5.6 DragonBoy250 build. It does not copy files, code, assets, or saved accounts from `MOD_DVK_246 copy`.

## Features

- `X` opens the utilities window.
- `A` toggles the game's built-in auto-play.
- `N` toggles periodic nearby-item pickup.
- `E` toggles revive requests while the character is dead.
- `M` opens the game's normal zone menu.
- `T` opens the game's training screen.
- `W` saves a screenshot under `CaptureScreen`.
- Named local profiles store only these feature toggles in BepInEx configuration.

Arbitrary map teleportation, speed changes, and chat cheat commands are not implemented. They are not required for normal map/zone navigation and can put an account at risk.

## Build

```sh
dotnet build DragonBoyMod.csproj --configuration Release
```

The project targets .NET Framework 3.5 for compatibility with the game's Unity 5.6 Mono runtime. By default, it locates the game at `../../Games/DragonBoy250_pc` relative to this project. For another installation, pass its path explicitly:

```sh
dotnet build DragonBoyMod.csproj --configuration Release -p:GameRoot="C:\Games\DragonBoy250_pc"
```

Copy `bin/Release/net35/DragonBoyMod.dll` into the game's `BepInEx/plugins` folder.

On Windows, launch the game normally. Test it on a separate game copy first.
