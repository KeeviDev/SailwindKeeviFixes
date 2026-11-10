using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Takes goods out of the warehouse yard when they go into the cart; see <see cref="WarehouseYardGoods"/>.
    /// </summary>
    [HarmonyPatch]
    internal static class WarehouseYardExitPatches
    {
        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            bool supported = WarehouseYardGoods.IsSupported
                && AccessTools.Method(
                    typeof(IslandMarketWarehouseArea),
                    "OnTriggerEnter",
                    new[] { typeof(Collider) }) != null
                && AccessTools.Method(typeof(ShipItem), nameof(ShipItem.InsertIntoCargoCarrier)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the warehouse yard triggers - the game may have updated. " +
                    "Goods put into the cart may still be counted in the warehouse yard.");
            }

            return supported;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(IslandMarketWarehouseArea), "OnTriggerEnter")]
        private static void AfterTriggerEnter(IslandMarketWarehouseArea __instance, Collider other)
        {
            try
            {
                WarehouseYardGoods.OnEnteredYard(__instance, other);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixWarehouseYard, ex);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(IslandMarketWarehouseArea), "OnTriggerExit")]
        private static void AfterTriggerExit(IslandMarketWarehouseArea __instance, Collider other)
        {
            try
            {
                WarehouseYardGoods.OnLeftYard(__instance, other);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixWarehouseYard, ex);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipItem), nameof(ShipItem.InsertIntoCargoCarrier))]
        private static void AfterInsertIntoCargoCarrier(ShipItem __instance)
        {
            try
            {
                WarehouseYardGoods.OnEnteredCart(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixWarehouseYard, ex);
            }
        }
    }
}
