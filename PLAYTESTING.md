# Playtesting CookingSimMP (Milestone 2)

Thanks for helping test this! Here's what you need to do — should take about 2 minutes.

## What this test does

We're just checking that two computers can connect to each other through Steam and send a message. There's no actual multiplayer gameplay yet — you won't see me in your game or anything like that. You'll just leave the game running while I try to connect and send a test message.

## Setup

1. Make sure you own **Cooking Simulator** on Steam and it's installed.
2. Download the bundle from the latest release: **[github.com/Paytonhenry04/Cooking-Simulator-MP-Mod/releases/latest](https://github.com/Paytonhenry04/Cooking-Simulator-MP-Mod/releases/latest)** — grab the `.zip` file attached to it (`CookingSimMP-BepInEx-bundle-v0.2.0.zip`).
3. Extract the zip directly into your Cooking Simulator install folder — the same folder that contains `CookingSim.exe`.
   - To find that folder: right-click Cooking Simulator in your Steam library → **Manage** → **Browse local files**.
   - After extracting, that folder should now also contain a `BepInEx` folder, a `winhttp.dll` file, and a `doorstop_config.ini` file alongside `CookingSim.exe`.
4. Launch Cooking Simulator normally through Steam.
5. If Windows Firewall pops up asking whether to allow the game to communicate on networks — click **Allow**. This is expected the first time, since this test involves actual network connections.
6. Just leave it sitting at the main menu. That's it — nothing else to do on your end.

## What I need from you

Just your **SteamID64** (a long number), so the mod knows who to connect to. Easiest way to get it: open your Steam profile → copy the profile URL, or use a site like steamid.io with your profile link. Send me that number once.

## Afterward

Let me know once it's installed and you're sitting at the main menu, and I'll try connecting. I'll tell you if it worked from the logs on my end — you shouldn't need to do anything else or watch for anything in particular.

To remove it afterward: just delete the `BepInEx` folder, `winhttp.dll`, and `doorstop_config.ini` from the game folder — the game is untouched otherwise.
