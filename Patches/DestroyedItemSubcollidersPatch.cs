using System;
using System.Collections.Generic;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Moves the subcolliders of a removed item's physics twin to the layer the game moves the twin to, while
    /// <see cref="ModConfig.FixBoatShaking"/> is on.
    /// </summary>
    [HarmonyPatch(typeof(ItemRigidbody), nameof(ItemRigidbody.DisableColliders))]
    internal static class DestroyedItemSubcollidersPatch
    {
        private const string SubcollidersField = "subcolliders";

        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(ItemRigidbody), nameof(ItemRigidbody.DisableColliders)) != null
                && AccessTools.Field(typeof(ItemRigidbody), SubcollidersField) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the item removal colliders - the game may have updated. " +
                    "Chopping shelves and drying racks on a boat may still shake it.");
            }

            return supported;
        }

        /// <summary>Puts every subcollider of <paramref name="__instance"/> on its layer.</summary>
        [HarmonyPostfix]
        private static void AfterDisableColliders(ItemRigidbody __instance, List<Collider> ___subcolliders)
        {
            try
            {
                if (___subcolliders == null || !FixGuard.IsOn(ModConfig.FixBoatShaking))
                    return;

                int layer = __instance.gameObject.layer;
                foreach (Collider subcollider in ___subcolliders)
                {
                    if (subcollider != null)
                        subcollider.gameObject.layer = layer;
                }
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixBoatShaking, ex);
            }
        }
    }
}
