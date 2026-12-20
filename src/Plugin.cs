using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKBoneSteed
{
    [BepInPlugin("gkbonesteed.mount", "GK Bone Steed", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin I;
        public static ManualLogSource Log;

        public static ConfigEntry<KeyCode> CfgMountKey, CfgProbeKey;
        public static ConfigEntry<float> CfgSpeed2, CfgSpeed3, CfgGroundY, CfgHipHeight, CfgScale;
        public static ConfigEntry<string> CfgIndoorZones;

        /// <summary>0 = on foot, 2 = trot, 3 = gallop.</summary>
        public static int Gear;

        Bank _bank = new Bank();
        static string _toast;
        static float _toastUntil;

        void Awake()
        {
            I = this;
            Log = Logger;
            CfgMountKey = Config.Bind("Keys", "MountBank", KeyCode.H, "Opens the mount bank. Shift + this key gets off at once.");
            CfgProbeKey = Config.Bind("Keys", "Probe", KeyCode.None, "Development: log the player's sprite layout.");
            CfgSpeed2 = Config.Bind("Speed", "Trot", 1f, "Speed multiplier for the trot (normal walking speed by default).");
            CfgSpeed3 = Config.Bind("Speed", "Gallop", 3f, "Speed multiplier for the gallop.");
            CfgIndoorZones = Config.Bind("Riding", "IndoorZones", "home,cellar,morgue,church,alchemy,tavern_inside,storage_inside,dungeon",
                "Zone ids where you can't ride (comma separated). Any zone whose id contains 'inside' or 'dungeon' also counts.");
            CfgGroundY = Config.Bind("Look", "GroundY", -0.21f, "Where the steed's hooves sit, in the character's units.");
            CfgScale = Config.Bind("Look", "SteedSize", 1.3f, "How big the steed is drawn compared to the game's own pixel size.");
            CfgHipHeight = Config.Bind("Look", "RiderSeat", 0.05f, "How far below the Keeper's origin his hips are. Lower = he sits higher on the steed.");
            new Harmony("gkbonesteed.mount").PatchAll();
            gameObject.AddComponent<Rider>();
            Log.LogInfo("GK Bone Steed 0.1.0 loaded.");
        }

        public static float Multiplier => Gear == 3 ? CfgSpeed3.Value : Gear == 2 ? CfgSpeed2.Value : 1f;

        public static bool IsIndoorZone(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return false;
            var z = zone.ToLowerInvariant();
            if (z.Contains("inside") || z.Contains("dungeon")) return true;
            return CfgIndoorZones.Value.Split(',').Any(s => s.Trim().ToLowerInvariant() == z);
        }

        public static void SetGear(int g)
        {
            if (g != 0 && Rider.Indoors) { Toast("You can't ride indoors."); return; }
            if (g == Gear) return;
            Gear = g;
            Toast(g == 0 ? "You get off the bone steed." : "Bone steed: " + Bank.GaitName(g));
        }

        public static void Toast(string text) { _toast = text; _toastUntil = Time.unscaledTime + 2.5f; }

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null;

        /// <summary>True while the pointer is over our slot or open panel: the game ignores clicks then.</summary>
        public static bool BlockGameInput;

        void Update()
        {
            if (!InGame) { _bank.Open = false; BlockGameInput = false; return; }
            if (CfgProbeKey.Value != KeyCode.None && Input.GetKeyDown(CfgProbeKey.Value)) Probe.DumpPlayer();
            bool menus = !BaseGUI.all_guis_closed;
            if (menus) _bank.Open = false;
            if (!menus && Input.GetKeyDown(CfgMountKey.Value))
            {
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (shift) { SetGear(0); _bank.Open = false; }
                else _bank.Open = !_bank.Open;
            }
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            BlockGameInput = _bank.SlotRect.Contains(m) || (_bank.Open && _bank.PanelRect.Contains(m));
        }

        void OnGUI()
        {
            if (!InGame || !BaseGUI.all_guis_closed) return;
            GUI.depth = -50;
            _bank.Draw();
            if (_toast != null && Time.unscaledTime < _toastUntil)
            {
                float k = Screen.height / 1080f;
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * k), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                st.normal.textColor = new Color(0.96f, 0.92f, 0.84f);
                var size = st.CalcSize(new GUIContent(_toast));
                var r = new Rect(Screen.width / 2f - size.x / 2f - 14 * k, _bank.SlotRect.y - 150 * k, size.x + 28 * k, 32 * k);
                if (_bank.Open) r.y = _bank.PanelRect.y - 44 * k;
                GUI.color = new Color(0.1f, 0.08f, 0.06f, 0.85f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(r, _toast, st);
            }
        }
    }

    /// <summary>Player-only: stretch the frame time the game moves by, so distance per second scales.</summary>
    [HarmonyPatch(typeof(MovementComponent), "UpdateMovement")]
    static class SpeedPatch
    {
        static void Prefix(MovementComponent __instance, ref float delta_time)
        {
            if (Plugin.Gear == 0) return;
            if (!__instance.wgo.is_player) return;
            delta_time *= Plugin.Multiplier;
        }
    }

    /// <summary>Clicks on the mount slot or bank don't swing tools or walk the Keeper.</summary>
    [HarmonyPatch]
    static class InputBlock
    {
        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown)), HarmonyPrefix]
        static bool KeyDown(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKey)), HarmonyPrefix]
        static bool Key(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyClick)), HarmonyPrefix]
        static bool Click(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }
    }
}
