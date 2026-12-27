using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Newtonsoft.Json.Linq;

using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

// Use the below namespaces if you want to use CUCoreLib features. You can remove them if you don't need them.
using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using UnityEngine.SceneManagement;


namespace MemorialScreen
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    [BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)] 
    public class MemorialScreenPlugin : BaseUnityPlugin
    {
        public const string ModGUID = "com.psy_commando.memorialscreen";
        public const string ModName = "Memorial Screen"; // To change .dll name, change the name in vars.targets
        public const string ModVersion = "1.1.0";

        internal static new ManualLogSource Logger;
        private readonly Harmony _harmony = new(ModGUID);
        
        //Instance Handling
        private static Lazy<MemorialScreenPlugin> _instance = new Lazy<MemorialScreenPlugin>();
        public static MemorialScreenPlugin Instance => _instance.Value;

        private static ModOptionCategory ModSettingsCategory { get; set; }

        public void Awake()
        {
            Logger = base.Logger;
            _harmony.PatchAll();
            Logger.LogInfo($"Plugin {ModName} is loaded!");

            RegisterSettings();
        }

        private void OnDestroy()
        {
            Logger.LogInfo($"Plugin {ModName} is unloading!");
            _harmony?.UnpatchSelf();
        }

        private void RegisterSettings()
        {
            //Create our categories first
            ModSettingsCategory = ModOptionCategory.Localized($"{ModGUID}.settings.misc", "Memorial Menu");

            int maxwidth = UnityEngine.Screen.GetMainWindowDisplayInfo().width - MemorialButtonOverlay.ButtonPanelWidth;
            int maxheight = UnityEngine.Screen.GetMainWindowDisplayInfo().height - MemorialButtonOverlay.ButtonPanelHeight;

            ModOptionsRegistry.Register(ModOptionDefinition.Float($"{ModGUID}.mainmenubtnxpos", MemorialButtonOverlay.PreferredPositionX, 0.0f, maxwidth, formatValue: value => $"{Mathf.RoundToInt(value)}")
                .WithCategory(ModSettingsCategory)
                .OnApply(value => MemorialButtonOverlay.PreferredPositionX = Mathf.RoundToInt(value))
                .LocalOnly()
                );

            ModOptionsRegistry.Register(ModOptionDefinition.Float($"{ModGUID}.mainmenubtnypos", MemorialButtonOverlay.PreferredPositionY, 0.0f, maxheight, formatValue: value => $"{Mathf.RoundToInt(value)}" )
                .WithCategory(ModSettingsCategory)
                .OnApply(value => MemorialButtonOverlay.PreferredPositionY = Mathf.RoundToInt(value))
                .LocalOnly()
                );
        }

    }
}
