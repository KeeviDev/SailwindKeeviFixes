using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Notes each held item its holder places as a big item; see <see cref="BigItemPlacement"/>.</summary>
    [HarmonyPatch(typeof(PickupableItemCollisionChecker), nameof(PickupableItemCollisionChecker.GetDecollision))]
    internal static class BigItemPlacementPatch
    {
        /// <summary>Skips this patch, with a warning, when the game lacks the push out of colliders.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(
                typeof(PickupableItemCollisionChecker),
                nameof(PickupableItemCollisionChecker.GetDecollision)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the held item push - the game may have updated. " +
                    "Small items other mods hold like big items will keep rotating around their pivot.");
            }

            return supported;
        }

        private static void Postfix(PickupableItemCollisionChecker __instance)
        {
            try
            {
                BigItemPlacement.OnPushOutRead(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixRotationCenter, ex);
            }
        }
    }
}
