using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace JacketLooter
{
    /// <summary>
    /// Opening a jacket that hangs next to other jackets shows all of them in the one loot panel,
    /// and searches them one after another.
    ///
    /// Nothing about the loot changes. Each jacket stays its own container with its own items and
    /// its own search state; the panel just shows more than one of them. See
    /// <see cref="JacketSession"/> for the panel and the search chain, and <see cref="Jackets"/>
    /// for how the neighbouring jackets are found.
    ///
    /// Built from Cabinet Looter (same author), whose loot panel this shares.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class JacketLooterPlugin : BasePlugin
    {
        public const string PluginGuid = "com.mybutthasarash.jacketlooter";
        public const string PluginName = "Jacket Looter";

        /// <summary>Must match the csproj's Version. Two places, and they have to agree.</summary>
        public const string PluginVersion = "2.0.0";

        internal static ManualLogSource Logger;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> AutoSearch;
        internal static ConfigEntry<bool> ResumePartial;
        internal static ConfigEntry<float> Radius;
        internal static ConfigEntry<int> MaxJackets;
        internal static ConfigEntry<bool> DebugLogging;

        public override void Load()
        {
            Logger = Log;

            Enabled = Config.Bind(
                "1. General",
                "Show neighbouring jackets",
                true,
                "Opening a jacket that hangs next to other jackets shows all of them in the loot "
                + "panel. A jacket hanging on its own opens as vanilla. Off restores vanilla for the "
                + "next jacket you open.");

            AutoSearch = Config.Bind(
                "1. General",
                "Search every jacket automatically",
                true,
                "After the jacket you opened, search the others one after another, at normal search "
                + "speed. Off: the other jackets are shown, and you click a jacket's heading to search it.");

            ResumePartial = Config.Bind(
                "1. General",
                "Resume half-searched jackets",
                true,
                "A jacket whose search was interrupted (you closed the window, or stopped it) is "
                + "searched again automatically when you reopen the group. Vanilla makes you press "
                + "Search yourself. Items already found stay found either way.");

            Radius = Config.Bind(
                "2. Grouping",
                "Distance between jackets (metres)",
                1.25f,
                new ConfigDescription(
                    "How far apart two jackets may hang, centre to centre, and still be looted together. "
                    + "Jackets that hang together on the maps are 0.25 to 1.2 m apart, and almost none "
                    + "are 1.3 to 3 m apart, so the default takes in every pair and no strangers. "
                    + "Jackets on the other side of a wall are never included.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            MaxJackets = Config.Bind(
                "2. Grouping",
                "Most jackets in a group",
                4,
                new ConfigDescription(
                    "The group stops growing at this many jackets, the one you opened included. "
                    + "The nearest ones are kept.",
                    new AcceptableValueRange<int>(2, 8)));

            DebugLogging = Config.Bind(
                "3. Debug",
                "Log jacket details",
                false,
                "Write each jacket group found, and each search started, to LogOutput.log.");

            Harmony harmony = new Harmony(PluginGuid);
            try
            {
                Patches.Apply(harmony);
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Log.LogError(PluginName + " " + PluginVersion
                                + " could not apply its patches, so the game is unmodified: " + e);
                return;
            }

            // BasePlugin is not a MonoBehaviour on IL2CPP, so the per-frame tick lives on a small
            // injected component instead of on the plugin itself.
            Il2CppInjection.RegisterAll(typeof(JacketLooterPlugin).Assembly, Log);
            AddComponent<JacketLooterRunner>();

            Log.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        internal static void Debug(string message)
        {
            if (DebugLogging != null && DebugLogging.Value)
            {
                Logger.LogInfo(message);
            }
        }
    }

    /// <summary>Drives <see cref="JacketSession.TickCurrent"/> once a frame.</summary>
    public class JacketLooterRunner : MonoBehaviour
    {
        public JacketLooterRunner(System.IntPtr pointer) : base(pointer) { }

        private void Update()
        {
            JacketSession.TickCurrent();
        }
    }
}
