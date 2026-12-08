using System;
using HarmonyLib;
using KeeviFixes.Configuration;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Makes an inventory slot refuse a held big item, and a held item that is not a <see cref="ShipItem"/>, while
    /// <see cref="ModConfig.FixDroppingInMenus"/> is on.
    /// </summary>
    [HarmonyPatch(typeof(GPButtonInventorySlot), nameof(GPButtonInventorySlot.OnItemClick))]
    internal static class InventorySlotRefusalPatch
    {
        private const string Part = "inventory slots";

        /// <summary>Skips this patch, with a warning, when the game lacks the slot's item click.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(
                typeof(GPButtonInventorySlot),
                nameof(GPButtonInventorySlot.OnItemClick),
                new[] { typeof(PickupableItem) }) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the inventory slot item click - the game may have updated. " +
                    "Putting a big item into an inventory slot may still drop it.");
            }

            return supported;
        }

        /// <summary>Reports a <paramref name="heldItem"/> the slot cannot store as not taken.</summary>
        [HarmonyPrefix]
        private static bool BeforeItemClick(PickupableItem heldItem, ref bool __result)
        {
            try
            {
                ShipItem item = heldItem.GetComponent<ShipItem>();
                if ((item != null && !item.big) || !FixGuard.IsOn(ModConfig.FixDroppingInMenus, Part))
                    return true;

                __result = false;
                return false;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixDroppingInMenus, Part, ex);
                return true;
            }
        }
    }
}
