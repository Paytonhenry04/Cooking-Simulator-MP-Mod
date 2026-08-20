# NOTES.md — discovered game internals

## Environment
- Game: Cooking Simulator, Steam app 641320
- Install path: `D:\SteamLibrary\steamapps\common\CookingSimulator`
- Exe: `CookingSim.exe` (PE32+, x86-64)
- Data folder: `CookingSim_Data`
- Managed assemblies: `CookingSim_Data\Managed\` (~90 DLLs)
- Scripting backend: Mono (confirmed — `Assembly-CSharp.dll` present, no `GameAssembly.dll`)
- Unity version: 2022.3.62f3
- `MonoBleedingEdge\` present alongside the exe

## Key managed DLLs
- `Assembly-CSharp.dll` (~9.7MB) — main game code, our mod target
- `Assembly-CSharp-firstpass.dll`
- `Steamworks.NET.dll` — game's own Steam P2P binding; reuse this in Milestone 2 instead of adding Facepunch.Steamworks
- `Newtonsoft.Json.dll`, `DOTween*.dll`, `UniTask*.dll`, `Unity.InputSystem.dll`
- Full `UnityEngine.*Module.dll` set

## Dev machine tooling (as of project start)
- .NET SDK: not installed (planned: `Microsoft.DotNet.SDK.10` via winget, fallback SDK 8)
- Visual Studio / MSBuild: not installed
- Decompiler: not installed (planned: `ilspycmd` dotnet global tool)
- git: installed (2.54.0)
- GitHub CLI (`gh`): not installed at project start; being installed to set up the repo

## BepInEx
- Not installed yet. Planned version: v5.4.23.5 (release notes confirm Unity 2022.3.62f3 compatibility).
- (fill in after install: doorstop version, console behavior, LogOutput.log findings)

## Decompiled code findings
- (fill in as classes/methods are identified)
