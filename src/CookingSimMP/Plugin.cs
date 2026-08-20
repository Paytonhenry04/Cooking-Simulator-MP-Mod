using BepInEx;
using BepInEx.Logging;
using CS.GUI;
using HarmonyLib;

namespace CookingSimMP
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.henry.cookingsimmp";
        public const string PluginName = "CookingSimMP";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();

            Log.LogInfo("Harmony patches applied.");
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
