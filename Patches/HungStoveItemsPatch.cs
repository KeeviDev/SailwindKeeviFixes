using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Keeps stoves and smokers from taking items that hang on a hook or line, while
    /// <see cref="ModConfig.FixStovesTakingHungItems"/> is on.
    /// </summary>
    [HarmonyPatch(typeof(StoveCookTrigger), nameof(StoveCookTrigger.OnTriggerEnter))]
    internal static class HungStoveItemsPatch
    {
        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            bool supported =
                AccessTools.Method(typeof(StoveCookTrigger), nameof(StoveCookTrigger.OnTriggerEnter)) != null
                && AccessTools.Method(typeof(HangableItem), nameof(HangableItem.IsHanging)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the stove cook trigger or hung items - the game may have updated. " +
                    "Stoves may still take pots and kettles hanging above them.");
            }

            return supported;
        }

        /// <summary>Skips the game's cooking of an item that hangs.</summary>
        private static bool Prefix(StoveCookTrigger __instance, Collider other)
        {
            if (__instance.currentFood != null || !FixGuard.IsOn(ModConfig.FixStovesTakingHungItems))
                return true;

            try
            {
                HangableItem hangable = other.GetComponent<HangableItem>();
                return hangable == null || !hangable.IsHanging();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixStovesTakingHungItems, ex);
                return true;
            }
        }
    }
}
