using BepInEx;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using HarmonyLib;
using Mono.Cecil;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.LowLevel;
using UnityEngine.UIElements;

namespace MemorialScreen
{
    internal class Patches
    {
        /// <summary>
        /// Console command injection
        /// </summary>
        [HarmonyPatch(typeof(ConsoleScript))]
        internal static class ConsolePatch
        {
            [HarmonyPatch(nameof(ConsoleScript.Start))]
            [HarmonyPostfix]
            private static void StartPatch()
            {
                ConsoleScript.instance.LogToConsole($"Loaded {MemorialScreenPlugin.ModName} (v{MemorialScreenPlugin.ModVersion})");
                CUCoreLib.Registries.ConsoleCommandRegistry.Register("showmemorial", "Show the memorial hall for the previous runs.", (var) => {MemorialMenu.Instance.Open();});

#if DEBUG
                //REMOVEME after release
                CUCoreLib.Registries.ConsoleCommandRegistry.Register("ss", "DEBUG Take a screenshot of the character sprite for testing.", (var) => { MemorialUtilities.GenerateCharacterPic(WorldGeneration.world.body); });
#endif
            }
        }

        /// <summary>
        /// Hooks for the End of run stuff. Ensure the end of run stuff gets saved into the memorial json.
        /// </summary>
        [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.EndSequence))]
        internal static class PlayerCameraPatch
        {
            [HarmonyPrefix]
            private static void HookPlayerEndRun(PlayerCamera __instance, int type)
            {
                ConsoleScript.instance.LogToConsole($"End run hook triggered. Run end type: {type}.");
                try 
                {
                    MemorialUtilities.HookEndSequence(type, __instance.body);
                }
                catch(Exception ex)
                {
                    //Must catch anything coming in here because otherwise it'll softlock the game and prevent from quitting to main menu.
                    Debug.LogException(ex);
                    ConsoleScript.instance.LogToConsole($"Caught an exception during end run hook: {ex.ToString()}");
                }
                ConsoleScript.instance.LogToConsole($"End run hook completed.");
            }
        }

        /// <summary>
        /// Patch the overlayActive property in the adaptiveButton class so that we can't click through the memorial menu on the main menu anymore.
        /// </summary>
        [HarmonyPatch(typeof(AdaptiveButton), nameof(AdaptiveButton.overlayActive), MethodType.Getter)]
        internal static class AdaptiveButtonPatch
        {
            [HarmonyPostfix]
            private static void HookOverlayActive(ref bool __result)
            {
                __result = __result || MemorialMenu.Instance.IsOpen;
            }
        }

        //[HarmonyPatch(typeof(PreRunScript), "Start")]
        //internal static class PreRunScriptPatch
        //{
        //    [HarmonyPostfix]
        //    private static void HookMainMenuStart(PreRunScript __instance)
        //    {

        //    }
        //}

        [HarmonyPatch(typeof(MenuParallax), nameof(MenuParallax.Start))]
        internal static class MenuParallaxPatch
        {
            [HarmonyPostfix]
            private static void HookMainMenuParallaxStart(MenuParallax __instance)
            {
                //This should be fine, since if we deactivate the plugin, CUCoreLib will delete the panel anyways.
                CUCoreLib.Helpers.CUCoreUtils.StartCoroutine(MemorialButtonOverlay.Instance.Attach());
            }
        }
    }
}
