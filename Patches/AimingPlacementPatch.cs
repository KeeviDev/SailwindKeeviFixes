using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Puts the physics body of an item held in place on the player's moving boat where the item is drawn in every
    /// physics step, while <see cref="ModConfig.FixAimingOnMovingBoats"/> is set to
    /// <see cref="AimingFixMode.BodyCorrection"/>.
    /// </summary>
    [HarmonyPatch(typeof(ItemRigidbody), "FixedUpdate")]
    internal static class AimingPlacementPatch
    {
        private const string ItemField = "item";
        private const string OnBoatField = "onBoat";

        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(ItemRigidbody), "FixedUpdate") != null
                && AccessTools.Field(typeof(ItemRigidbody), ItemField) != null
                && AccessTools.Field(typeof(ItemRigidbody), OnBoatField) != null
                && AccessTools.Field(typeof(ItemRigidbody), nameof(ItemRigidbody.inStove)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the item physics update - the game may have updated. " +
                    "With \"Body correction\" of \"Fix aiming on moving boats\", aiming at items on hooks, lines and " +
                    "stoves on a moving boat may still miss them.");
            }

            return supported;
        }

        /// <summary>Places the item of <paramref name="__instance"/> when something else holds it in place.</summary>
        [HarmonyPostfix]
        private static void AfterFixedUpdate(ItemRigidbody __instance, ShipItem ___item, bool ___onBoat)
        {
            if (!__instance.inStove || !___onBoat || !AimingPlacement.IsActive)
                return;

            try
            {
                if (___item)
                    AimingPlacement.Place(___item);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);
            }
        }
    }
}
