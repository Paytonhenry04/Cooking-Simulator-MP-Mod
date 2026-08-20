# Cooking Simulator Multiplayer Mod ("CookingSimMP")

## Project goal
Build a co-op multiplayer mod for **Cooking Simulator (2019, Steam app 641320)** for two players (me and one friend). Also a resume/portfolio project — the repo is public on GitHub. Precedent/inspiration: **Nitrox** (community multiplayer mod for Subnautica, another single-player Unity game).

## Hard constraints — read first
- Work is allowed by default inside this project directory **and** the Cooking Simulator game folder (`D:\SteamLibrary\steamapps\common\CookingSimulator`) — e.g. installing BepInEx there, writing the plugin DLL into `BepInEx/plugins/`, and launching the game to test are all fine without asking each time.
- Do not touch anything else on the machine without asking first.
- Never redistribute or commit game assemblies (`Assembly-CSharp.dll`, other game DLLs) or decompiled game source to the repo — this applies regardless of the repo being public or private. Decompiled code stays local only (`./decompiled/`, gitignored).

## Established facts (verified)
- Cooking Simulator uses the **Mono scripting backend** — confirmed: `CookingSim_Data/Managed/Assembly-CSharp.dll` exists, no `GameAssembly.dll` present, `MonoBleedingEdge/` folder present alongside `CookingSim.exe`.
- Game exe is `CookingSim.exe`; the data folder is `CookingSim_Data` (not "Cooking Simulator_Data").
- Unity version: **2022.3.62f3**.
- The game already bundles `Steamworks.NET.dll` in `Managed/` and links `steam_api64.dll` itself — see Networking below.
- The game is physics-heavy: nearly every interactable (ingredients, knives, pots, liquids) is a Unity rigidbody. This is the core difficulty of the whole project.

## Tech stack
- **BepInEx 5.x** — mod loader (drops into game folder, loads our DLL; never modifies game files on disk).
- **HarmonyX** (bundled with BepInEx) — runtime method patching of game code.
- **ilspycmd / ILSpy** — decompile `Assembly-CSharp.dll` to study game code. Decompiled sources go in `./decompiled/` (gitignored) for searching.
- **UnityExplorer** (BepInEx plugin) — live in-game scene inspection to map out the game's object hierarchy.
- **Networking:** reference the game's own `Steamworks.NET.dll` for Steam P2P instead of adding Facepunch.Steamworks — the game already links `steam_api64.dll` itself, so a second wrapper would risk a duplicate P/Invoke binding. Fallback: LiteNetLib + direct connect.
- Project is a C# class library targeting `net472` (matches the game's Mono runtime era). Reference the game's `Managed/` DLLs locally via `HintPath` with `Private=false` (never copied into build output or committed).

## Architecture decisions
- **Host-authoritative physics.** The host runs the real simulation. On the client, remote-synced rigidbodies are set kinematic and interpolate toward host-reported transforms. Only sync objects that are awake / recently interacted with — never all objects at once.
- **Player 2 avatar:** the game has no second-player concept. Build a simple puppet (floating hands + head (maybe just simple oval body), VR-style) driven by the remote player's camera + hand/held-item transforms.
- **Ownership handoff:** when a client grabs an object, request ownership from the host; while owned by client, client simulates it and streams transforms back.

## Milestones (in order — do not skip ahead)
1. **Hello world:** BepInEx installed, our plugin loads, logs to console, can Harmony-patch one trivial game method to prove hooking works.
2. **Networking:** Steam P2P connection between two machines via friend ID; send/receive a chat message. Define a small message protocol (message type byte + payload) early.
3. **Ghost player:** render remote player as floating hands/head mirroring their movement in the same kitchen level.
4. **One synced object:** a single tomato both players can pick up, move, and throw. Solves ownership handoff — the hardest single problem. Get this rock-solid before generalizing.
5. **General object sync:** extend to all interactables with the awake-objects-only strategy.
6. **Game state sync:** orders, timers, oven/stove states, score/money, level start/end.

## Working style
- Verify assumptions against the actual decompiled game code before writing sync logic — never guess method/class names.
- Small increments; each milestone should run in-game before moving on.
- Keep a `NOTES.md` log of discovered game internals (class names, key methods, object hierarchy) as we reverse-engineer.
