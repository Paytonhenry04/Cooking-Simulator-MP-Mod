using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using CookingSimMP.Networking;
using CS.GUI;
using HarmonyLib;
using UnityEngine;

namespace CookingSimMP
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.henry.cookingsimmp";
        public const string PluginName = "CookingSimMP";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> TargetFriendSteamId64;

        private Harmony _harmony;
        private P2PManager _p2p;
        private bool _p2pInitialized;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();
            Log.LogInfo("Harmony patches applied.");

            TargetFriendSteamId64 = Config.Bind(
                "Networking",
                "TargetFriendSteamId64",
                "",
                "SteamID64 of the friend to connect to. Leave empty to just listen.");

            _p2p = new P2PManager();
        }

        private void Update()
        {
            // Exceptions thrown here are routed through Unity's own logger, not BepInEx's -
            // and per the Milestone 1 finding, that path doesn't reach LogOutput.log unless
            // WriteUnityLog is on. Catch explicitly so failures are never silently invisible.
            try
            {
                UpdateInternal();
            }
            catch (Exception e)
            {
                Log.LogError($"Update() threw: {e}");
            }
        }

        private void UpdateInternal()
        {
            // SteamManager (Unity.BC.GamingPlatform.dll) lazily initializes itself on first
            // access to SteamManager.Initialized - our plugin's Awake() runs before the game's
            // own bootstrap gets a chance to do that, so we wait for it here instead of racing it.
            if (!_p2pInitialized)
            {
                if (SteamManager.Initialized)
                {
                    _p2p.Initialize(Log);
                    _p2pInitialized = true;
                }
                return;
            }

            _p2p.Update();

            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (ulong.TryParse(TargetFriendSteamId64.Value, out ulong target) && target != 0)
                {
                    string localName = Steamworks.SteamFriends.GetPersonaName();
                    _p2p.SendChat(target, $"Hello from {localName}!");
                }
                else
                {
                    Log.LogWarning("TargetFriendSteamId64 is not set (or invalid) in the config - nothing to send to.");
                }
            }
        }

        private void OnDestroy()
        {
            _p2p?.Shutdown();
        }
    }

    [HarmonyPatch(typeof(GUIMainMenu), "Awake")]
    public static class GUIMainMenuAwakePatch
    {
        [HarmonyPostfix]
        static void Postfix()
        {
            Plugin.Log.LogInfo("Hello from Harmony postfix!");
        }
    }
}
