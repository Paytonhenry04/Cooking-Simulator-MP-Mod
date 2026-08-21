# Cooking Simulator MP Mod

A BepInEx mod that adds co-op multiplayer to [**Cooking Simulator**](https://store.steampowered.com/app/641320) (2019, Steam app 641320) — a single-player Unity game with no native multiplayer support.

## Overview

Cooking Simulator is a physics-heavy Unity game: nearly every interactable — ingredients, knives, pots, liquids — is a real rigidbody. This project retrofits two-player co-op onto it by running Harmony patches over the decompiled game code, without modifying any game files on disk.

Built for two players (me and one friend) to actually play together, and doubling as a resume/portfolio project — the repo is public. Direct precedent/inspiration: [**Nitrox**](https://github.com/SubnauticaNitrox/Nitrox), the community multiplayer mod for Subnautica (another single-player Unity game facing the same core problem).

**Architecture, in short:** host-authoritative physics. The host runs the real simulation; on the client, remote-synced rigidbodies go kinematic and interpolate toward host-reported transforms. Only objects that are awake or recently interacted with get synced — never the whole scene at once. When a client grabs an object, it requests ownership from the host, simulates it locally while held, and streams transforms back.

> **Just want to help test it?** See [`PLAYTESTING.md`](PLAYTESTING.md) — download a ready-to-extract bundle, no dev tools required. (The "Building from source" section further down is for development, not testing.)

## Progress

**Milestone 1 — Hello world: ✅ Done**

BepInEx is installed, the plugin loads, and a Harmony patch on the game's own code proves hooking works — verified end-to-end in-game, not just compiling. See [`NOTES.md`](NOTES.md) for the exact patch target, gotchas hit along the way (e.g. `Debug.Log` not reaching BepInEx's disk log by default), and other discovered game internals.

**Milestone 2 — Networking: 🚧 Code done, live test pending**

Message protocol, Steam init handling, and a `SteamNetworkingSockets`-based P2P manager are built and verified solo (plugin loads, listens, no errors). What's left is the actual two-machine connection test — see [`PLAYTESTING.md`](PLAYTESTING.md) if you're helping test this, and grab the bundle from the [latest release](https://github.com/Paytonhenry04/Cooking-Simulator-MP-Mod/releases/latest).

**Milestone 3 — Ghost player: 🚧 Code done, live test pending**

Player transform sync (head/hand/body pose) and a primitive-built ghost avatar are implemented and solo-verified (builds clean, protocol round-trip correct, no errors idling). Actually seeing it work — both live over the network and rendering correctly — is blocked on the same live two-player test as Milestone 2.

## Milestones

Work proceeds in order — later milestones aren't started until earlier ones run in-game.

1. ✅ **Hello world** — BepInEx installed, plugin loads, logs to console, one trivial game method Harmony-patched to prove hooking works.
2. 🚧 **Networking** — Steam P2P connection between two machines via friend ID; send/receive a chat message. Small message protocol (type byte + payload) defined early. Uses the game's own bundled `Steamworks.NET.dll` rather than adding a second Steam wrapper.
3. 🚧 **Ghost player** — render the remote player as floating hands/head (maybe a simple oval body), VR-puppet style, mirroring their movement in the same kitchen level.
4. ⬜ **One synced object** — a single tomato both players can pick up, move, and throw. Solves ownership handoff, the hardest single problem in the project. Gets rock-solid before generalizing.
5. ⬜ **General object sync** — extend to all interactables using the awake-objects-only strategy.
6. ⬜ **Game state sync** — orders, timers, oven/stove states, score/money, level start/end.

## Tech stack

- **[BepInEx 5.x](https://github.com/BepInEx/BepInEx)** — mod loader; drops into the game folder and loads the plugin DLL without touching game files.
- **HarmonyX** (bundled with BepInEx) — runtime method patching of game code.
- **[ilspycmd](https://github.com/icsharpcode/ILSpy)** — decompiles `Assembly-CSharp.dll` into readable, grep-able source for study (never committed — see [Legal & disclaimer](#legal--disclaimer)).
- **Steamworks.NET** — the game already bundles and links this for its own Steam integration; the mod reuses it for P2P networking instead of adding a second Steam wrapper.
- C# class library targeting `net472` (matches the game's Mono-era runtime), built with the modern .NET SDK via `Microsoft.NETFramework.ReferenceAssemblies` — no Visual Studio or Framework targeting pack install required.

## Project structure

```
CookingSimMP/
├── CLAUDE.md                    project instructions / constraints / architecture decisions
├── NOTES.md                     discovered game internals, patch targets, gotchas (running log)
├── PLAYTESTING.md               setup steps for a second player helping test networking
├── CookingSimMP.slnx            solution
├── Directory.Build.props        centralizes the game install path (overridable via COOKINGSIM_GAME_DIR)
├── src/
│   └── CookingSimMP/
│       ├── CookingSimMP.csproj
│       ├── Plugin.cs            BepInEx plugin entry point + Harmony patches
│       ├── Networking/          message protocol + Steam P2P manager (Milestone 2/3)
│       └── Avatars/             remote ghost player avatar (Milestone 3)
└── decompiled/                  gitignored — local-only decompiled game source, regenerate as needed
```

## Building from source

*(This section is for development, not for testing — if you just want to help playtest, see [`PLAYTESTING.md`](PLAYTESTING.md) instead.)*

**Requirements**
- A licensed copy of Cooking Simulator on Steam
- [.NET SDK](https://dotnet.microsoft.com/download) (10.x or later)
- [BepInEx 5.x](https://github.com/BepInEx/BepInEx/releases) extracted into the game's install folder
- (Optional, for exploring game code) [`ilspycmd`](https://www.nuget.org/packages/ilspycmd): `dotnet tool install --global ilspycmd`

**Build**

```powershell
dotnet build src\CookingSimMP\CookingSimMP.csproj -c Release
```

By default the project looks for the game at `D:\SteamLibrary\steamapps\common\CookingSimulator`. On another machine, point it elsewhere with an environment variable before building:

```powershell
$env:COOKINGSIM_GAME_DIR = "C:\Path\To\CookingSimulator"
```

**Deploy**

Copy the built DLL into the game's plugin folder:

```powershell
Copy-Item src\CookingSimMP\bin\Release\CookingSimMP.dll `
  "<game install path>\BepInEx\plugins\CookingSimMP\CookingSimMP.dll" -Force
```

Launch the game and check `BepInEx\LogOutput.log` for `[CookingSimMP]` entries to confirm the plugin loaded.

## Legal & disclaimer

This is an unofficial, fan-made mod, not affiliated with or endorsed by the developers or publisher of Cooking Simulator. It requires a legitimate copy of the game to use. No game assets, assemblies, or decompiled source are redistributed in this repository — `decompiled/` is local-only and gitignored, and the mod only ships a small plugin DLL that patches the game at runtime via BepInEx.

## Acknowledgments

- [Nitrox](https://github.com/SubnauticaNitrox/Nitrox) — proof that this kind of retrofit multiplayer mod is possible, and the main design inspiration here.
- [BepInEx](https://github.com/BepInEx/BepInEx) / [HarmonyX](https://github.com/BepInEx/HarmonyX) / [ILSpy](https://github.com/icsharpcode/ILSpy) — the tooling that makes reverse-engineering and patching a closed-source Unity game tractable.
