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

## Milestone 2 — Steam init & P2P API (decompiled findings)
- Decompiled two more assemblies: `./decompiled/Assembly-CSharp-firstpass/` (259 files) and `./decompiled/Steamworks.NET/` (450 files). Neither `SteamAPI.Init()` nor `RunCallbacks()` appears in `Assembly-CSharp` or `Assembly-CSharp-firstpass` — the real Steam bootstrap lives in a **third** managed assembly, `CookingSim_Data\Managed\Unity.BC.GamingPlatform.dll` (referenced by `Assembly-CSharp.csproj` but easy to miss — it wasn't in the original DLL inventory because a filter accidentally excluded anything starting with "Unity."). Decompiled to `./decompiled/Unity.BC.GamingPlatform/` (also gitignored, same as other `decompiled/*` output).
- **Steam init call site**: `SteamManager` (global namespace, `Unity.BC.GamingPlatform.dll`) — a `MonoBehaviour` singleton. `SteamManager.Awake()` calls `SteamAPI.RestartAppIfNecessary(new AppId_t(641320))` then `SteamAPI.Init()`. `SteamManager.Update()` calls `SteamAPI.RunCallbacks()` every frame — **confirmed the game already pumps callbacks every frame; our plugin must NOT call `RunCallbacks()` itself** (would double-pump).
- The singleton is lazily created via the public static property `SteamManager.Initialized` (`=> Instance.m_bInitialized`) — first access to this property creates a `"SteamManager"` GameObject + component, which synchronously runs `Awake()` (Unity calls `Awake()` synchronously inside `AddComponent<T>()`). First real caller is `BC.GamingPlatforms.Steam.SteamGamingPlatform.Initialize()`, itself invoked from a `GamingPlatformManager`/`GamingPlatformManagerRunner` chain kicked off by `Initialization.GameInitializer.Initialize()` (`[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`) → `Game.Initialize()`'s `InitializeAfterGamingPlatformsInitialized()` coroutine.
- It's safe for our plugin to read/poll `SteamManager.Initialized` from our own `Update()` loop — even if our code happened to touch it before the game does, the singleton guard (`s_instance` set synchronously inside `Awake()`, `s_EverInitialized` flag) makes it idempotent and harmless; whoever touches it first just triggers the one-time init, everyone else sees `Initialized == true` afterward. No conflict risk either way.
- **New csproj reference needed**: `Unity.BC.GamingPlatform.dll` (for the `SteamManager` type), same `HintPath` + `Private=false` pattern as other game DLL references.
- **P2P API decision — changed from the plan's default preference**: `SteamNetworkingMessages` does **not** have a usable public wrapper class in this Steamworks.NET build (v20.1.0) — only its native P/Invoke plumbing exists inside `NativeMethods` (which is `internal` to the Steamworks.NET assembly, so unreachable from our own project without reflection). **Using `SteamNetworkingSockets` instead** — it has a complete `public static class SteamNetworkingSockets` wrapper (`CreateListenSocketP2P`, `ConnectP2P`, `AcceptConnection`, `CloseConnection`, `SendMessageToConnection`, `ReceiveMessagesOnConnection`), plus `SteamNetworkingIdentity.SetSteamID64(ulong)` (public) for building an identity from a plain SteamID64, and the standard `Callback<T>` class for registering a handler on `SteamNetConnectionStatusChangedCallback_t` (fires on incoming connection requests and state changes — this is what we accept new connections through, no separate session-request struct needed since `SteamNetworkingSockets` is connection-oriented, unlike the message-oriented API this project's CLAUDE.md originally anticipated).

- **CRITICAL gotcha — `Update()`/`Start()` silently never fire without this fix**: with default BepInEx settings (`[Chainloader] HideManagerGameObject = false`), this game's own scene-sanitization logic finds and destroys/disables the `BepInEx_Manager` GameObject shortly after it's created — our plugin's `Awake()` and `OnEnable()` run fine, but `Start()`/`Update()` never fire afterward, with **no error or exception logged anywhere** (this matches a known upstream BepInEx issue, [BepInEx/BepInEx#420](https://github.com/BepInEx/BepInEx/issues/420)). Confirmed via targeted diagnostic logging in `Plugin.cs` (temporary, since removed) that `OnEnable()` fired once with healthy state (`isPlaying=True`, `activeInHierarchy=True`, `frame=0`) but `Start()` never followed.
  **Fix**: set `[Chainloader] HideManagerGameObject = true` in `BepInEx\config\BepInEx.cfg` — this applies `HideFlags` to the manager GameObject so the game's scan doesn't find it. Confirmed this fully resolves it: `Start()`/`Update()` fire normally afterward. **This setting must stay `true` for this game** — without it, any BepInEx plugin here that relies on `Update()` (which is virtually all of them, including all of our post-Milestone-1 work) will silently break with zero diagnostic trace. Worth calling out prominently since it's a config file outside the project repo (regenerated fresh by each BepInEx install) — if BepInEx is ever reinstalled/reconfigured, this needs to be re-applied.
  Also note: `Application.runInBackground` is `true` for this game and window focus made no difference either way — this is not a focus-related issue, purely the manager-GameObject-destruction one above.

## Milestone 2 — solo verification DONE
- With `HideManagerGameObject = true` applied, confirmed clean end-to-end in `BepInEx\LogOutput.log` (no diagnostics, no errors): `CookingSimMP v0.1.0 loaded.` → `Harmony patches applied.` → `P2PManager initialized, listening (socket=...).` → `Hello from Harmony postfix!` (main menu reached). Idle host/listener-only running produced no exceptions.
- Message protocol round-trip (`ChatMessage.Encode` → `MessageSerializer.ReadType` → `ChatMessage.Decode`) verified correct via a temporary check in `Awake()` (since removed).
- For testing, launch via `Start-Process "steam://run/641320"` rather than the exe directly — gives the process a proper Steam launch context. A `UnityCrashHandler64` companion process is normal/expected for this game (it's a permanent Unity crash-reporting watcher process, not evidence of an actual crash) and doesn't indicate a problem by itself.
- Remaining step: two-player verification (needs a second live Steam session — see README's playtester package for how a second player gets set up).
- **Playtest bundle gotcha (caught before anyone downloaded it — fixed same day):** the base BepInEx zip does NOT include a `BepInEx\config\` folder — it's generated fresh on first launch with all defaults, including `HideManagerGameObject = false`. A release bundle built by just extracting the base zip + dropping in the plugin DLL would silently hit the exact same Update()-never-fires bug on the friend's machine, indistinguishable from "it's just not working" with zero errors to debug from. Fixed by pre-seeding `BepInEx\config\BepInEx.cfg` with `HideManagerGameObject = true` directly in the release zip. **Any future release bundle must include this pre-seeded config too** — don't rebuild the zip from a bare BepInEx extract without it.
- `Application.runInBackground = true` for this game (confirmed via diagnostic logging) — tabbing out of the game window should not pause Update()/physics/networking. Not yet confirmed under an actual live two-player connection, but nothing in the engine config suggests it would behave differently than idle solo testing did.
