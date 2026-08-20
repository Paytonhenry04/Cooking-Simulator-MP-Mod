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

## Dev machine tooling
- .NET SDK: 10.0.400, installed via winget (`Microsoft.DotNet.SDK.10`)
- Visual Studio / MSBuild: not installed (not needed — SDK-style csproj + reference-assemblies package)
- Decompiler: `ilspycmd` (dotnet global tool)
- git: installed (2.54.0)
- GitHub CLI (`gh`): installed via winget, authenticated as `Paytonhenry04`

## BepInEx
- Installed: v5.4.23.5, extracted directly into the game folder.
- Confirmed via `BepInEx\LogOutput.log` on first launch: `Running under Unity v2022.3.62.9860879`, CLR runtime `4.0.30319.42000` (Mono), preloader + chainloader started cleanly, "0 plugins to load", no errors.
- `[Logging.Console] Enabled` defaults to `false` in the generated `BepInEx.cfg` (disk logging to `LogOutput.log` defaults to `true`, which is what we verified against). Flipped `Enabled = true` in `BepInEx\config\BepInEx.cfg` for a live console window during dev iteration.
- Reminder: if Steam's "verify integrity of game files" is ever run, BepInEx will need reinstalling (re-extract the same zip).

## Decompiled code findings
- Decompiled via `ilspycmd -p` into `./decompiled/Assembly-CSharp/` (6004 .cs files, project-mode/per-type output).
- Hello-world Harmony patch target: `CS.GUI.GUIMainMenu.Awake()` (`decompiled/Assembly-CSharp/CS/GUI/GUIMainMenu.cs`). `private void Awake()`, no params, MonoBehaviour on the main menu screen. Chosen because it's a one-shot init (not per-frame), low-stakes UI code (not physics/save data), and guaranteed to run on every normal launch when the main menu appears — makes a safe, observable postfix target.

## Milestone 1 — DONE
- Plugin `com.henry.cookingsimmp` (`src/CookingSimMP/`) builds clean against `net472` using `Microsoft.NETFramework.ReferenceAssemblies` (no Framework targeting pack install needed).
- Confirmed end-to-end in `BepInEx\LogOutput.log`: `Loading [CookingSimMP 0.1.0]` → `CookingSimMP v0.1.0 loaded.` → `Harmony patches applied.` → `Hello from Harmony postfix!` (fires from the `GUIMainMenu.Awake()` postfix once the main menu becomes active).
- **Logging gotcha:** `UnityEngine.Debug.Log` messages do NOT reach `LogOutput.log` by default — `[Logging.Disk] WriteUnityLog = false` in `BepInEx.cfg`. Use BepInEx's own `ManualLogSource` (`Logger` inside `BaseUnityPlugin`, exposed as `Plugin.Log`) for anything that needs to show up in the disk log reliably, not `Debug.Log`.
- **Direct-launch quirk:** launching `CookingSim.exe` directly (bypassing Steam) sometimes crashes on the very first attempt (a `UnityCrashHandler64` process appears), then a second automatic launch succeeds normally and the plugin loads fine. Root cause not yet investigated (likely a Steamworks/Steam-client-detection hiccup from skipping the normal Steam launch path) — not a blocker, just expect it and check for a second successful log rotation (`LogOutput.log.1`, `.2`, etc.) if the first `LogOutput.log` looks incomplete.
- Deployment: build output copied manually to `BepInEx\plugins\CookingSimMP\CookingSimMP.dll` after each build (no automated post-build copy step yet).
