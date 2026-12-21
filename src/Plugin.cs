using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKBoneSteed
{
    [BepInPlugin("gkbonesteed.mount", "GK Bone Steed", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin I;
        public static ManualLogSource Log;

        public static ConfigEntry<KeyCode> CfgMountKey, CfgProbeKey;
        public static ConfigEntry<float> CfgSpeed, CfgGroundY, CfgHipHeight, CfgScale;
        public static ConfigEntry<string> CfgIndoorZones;

        /// <summary>0 = on foot, 3 = riding (the gallop look).</summary>
        public static int Gear;
        public const int Riding = 3;

        void Awake()
        {
            I = this;
            Log = Logger;
            CfgMountKey = Config.Bind("Keys", "Mount", KeyCode.H, "Gets on or off the bone steed.");
            CfgProbeKey = Config.Bind("Keys", "Probe", KeyCode.None, "Development: log the player's sprite layout.");
            CfgSpeed = Config.Bind("Speed", "Riding", 2f, "Speed multiplier while riding.");
            CfgIndoorZones = Config.Bind("Riding", "IndoorZones", "home,cellar,morgue,church,alchemy,tavern_inside,storage_inside,dungeon",
                "Zone ids where you can't ride (comma separated). Any zone whose id contains 'inside' or 'dungeon' also counts.");
            CfgGroundY = Config.Bind("Look", "GroundY", -0.21f, "Where the steed's hooves sit, in the character's units.");
            CfgScale = Config.Bind("Look", "SteedSize", 1.3f, "How big the steed is drawn compared to the game's own pixel size.");
            CfgHipHeight = Config.Bind("Look", "RiderSeat", 0.05f, "How far below the Keeper's origin his hips are. Lower = he sits higher on the steed.");
            new Harmony("gkbonesteed.mount").PatchAll();
            gameObject.AddComponent<Rider>();
            Log.LogInfo("GK Bone Steed 0.2.0 loaded.");
        }

        public static float Multiplier => Gear != 0 ? CfgSpeed.Value : 1f;

        public static bool IsIndoorZone(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return false;
            var z = zone.ToLowerInvariant();
            if (z.Contains("inside") || z.Contains("dungeon")) return true;
            return CfgIndoorZones.Value.Split(',').Any(s => s.Trim().ToLowerInvariant() == z);
        }

        public static void Mount()
        {
            if (Gear != 0) return;
            if (Rider.Indoors) { Say("Can't ride indoors"); return; }
            Gear = Riding;
        }

        public static void Dismount() => Gear = 0;

        /// <summary>A short line over the Keeper's head, in the game's own speech bubble.</summary>
        public static void Say(string text)
        {
            try { var p = MainGame.me.player; EffectBubblesManager.ShowImmediately(p.bubble_pos, text); } catch { }
        }

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null;

        readonly Bank _slot = new Bank();

        /// <summary>True while the pointer is over the steed slot: the game ignores clicks then.</summary>
        public static bool BlockGameInput;

        void Update()
        {
            if (!InGame) { BlockGameInput = false; return; }
            if (CfgProbeKey.Value != KeyCode.None && Input.GetKeyDown(CfgProbeKey.Value)) Probe.DumpPlayer();
            if (BaseGUI.all_guis_closed && Input.GetKeyDown(CfgMountKey.Value))
            {
                if (Gear == 0) Mount(); else Dismount();
            }
            // working, interacting or attacking puts the Keeper on foot; he stays there until the mount key again
            if (Gear != 0 && BaseGUI.all_guis_closed &&
                (LazyInput.GetKey(GameKey.Work) || LazyInput.GetKeyDown(GameKey.Interaction) || LazyInput.GetKeyDown(GameKey.Attack)))
                Dismount();            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            BlockGameInput = BaseGUI.all_guis_closed && _slot.SlotRect.Contains(m);
        }

        void OnGUI()
        {
            if (!InGame || !BaseGUI.all_guis_closed) return;
            GUI.depth = -50;
            _slot.Draw();
        }
    }

    /// <summary>Clicks on the steed slot don't swing tools or walk the Keeper.</summary>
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

    /// <summary>Any tool use (mouse or key) also gets the Keeper off before the swing starts.</summary>
    [HarmonyPatch(typeof(ToolComponent), nameof(ToolComponent.UseTool))]
    static class ToolDismount
    {
        static void Prefix(ToolComponent __instance)
        {
            if (Plugin.Gear != 0 && __instance.wgo != null && __instance.wgo.is_player) Plugin.Dismount();
        }
    }
    /// <summary>Talking, gathering, using a workbench or anything else the Keeper interacts with gets him off the steed.</summary>
    [HarmonyPatch(typeof(WorldGameObject), nameof(WorldGameObject.Interact))]
    static class InteractDismount
    {
        static void Prefix(WorldGameObject other_obj)
        {
            if (Plugin.Gear != 0 && other_obj != null && other_obj.is_player) Plugin.Dismount();
        }
    }
}
