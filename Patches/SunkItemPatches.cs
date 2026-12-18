using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Keeps the copies a sunk boat leaves sunk when they enter a boat or house, and salvages the ones the player picks
    /// up; see <see cref="SunkItems"/>.
    /// </summary>
    [HarmonyPatch]
    internal static class SunkItemPatches
    {
        private const string EnterBoatMethod = "EnterBoat";
        private const string EnterHouseMethod = "EnterHouse";
        private const string Part = "sunk boat items";

        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(ShipItem), EnterBoatMethod, new[] { typeof(Collider) }) != null
                && AccessTools.Method(typeof(ShipItem), EnterHouseMethod, new[] { typeof(Collider) }) != null
                && AccessTools.Method(
                    typeof(GoPointer),
                    nameof(GoPointer.PickUpItem),
                    new[] { typeof(PickupableItem) }) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the boat and house entering members - the game may have updated. " +
                    "Items of a sunk boat that drift into another boat may be lost or duplicated when you recover it.");
            }

            return supported;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ShipItem), EnterBoatMethod)]
        private static void BeforeEnterBoat(ShipItem __instance, out bool __state)
        {
            __state = WasSunk(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipItem), EnterBoatMethod)]
        private static void AfterEnterBoat(ShipItem __instance, bool __state)
        {
            KeepSunk(__instance, __state);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ShipItem), EnterHouseMethod)]
        private static void BeforeEnterHouse(ShipItem __instance, out bool __state)
        {
            __state = WasSunk(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipItem), EnterHouseMethod)]
        private static void AfterEnterHouse(ShipItem __instance, bool __state)
        {
            KeepSunk(__instance, __state);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GoPointer), nameof(GoPointer.PickUpItem))]
        private static void AfterPickUp(GoPointer __instance, PickupableItem item)
        {
            try
            {
                ShipItem shipItem = item as ShipItem;
                if (shipItem != null && shipItem.held == __instance && FixGuard.IsOn(ModConfig.FixFailedLoads, Part))
                    SunkItems.Salvage(shipItem);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixFailedLoads, Part, ex);
            }
        }

        private static bool WasSunk(ShipItem item)
        {
            try
            {
                return FixGuard.IsOn(ModConfig.FixFailedLoads, Part) && SunkItems.IsSunkCopy(item);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixFailedLoads, Part, ex);
                return false;
            }
        }

        private static void KeepSunk(ShipItem item, bool wasSunk)
        {
            try
            {
                if (wasSunk && FixGuard.IsOn(ModConfig.FixFailedLoads, Part))
                    SunkItems.MarkSunk(item);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixFailedLoads, Part, ex);
            }
        }
    }
}
