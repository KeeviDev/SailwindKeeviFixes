using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Corrects the controls hints shown while the player holds an item; see <see cref="HeldItemHints"/>.</summary>
    [HarmonyPatch]
    internal static class HeldItemHintsPatches
    {
        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            if (!HeldItemHints.IsSupported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the look text members - the game may have updated. " +
                    "Controls hints may still name the wrong action while you hold an item.");
            }

            return HeldItemHints.IsSupported;
        }

        /// <summary>Corrects the game's text before the other postfixes on it run.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowLookText))]
        [HarmonyPriority(Priority.First)]
        private static void AfterShowLookText(LookUI __instance, GoPointerButton button)
        {
            try
            {
                if (FixGuard.IsOn(ModConfig.FixHeldItemHints))
                    HeldItemHints.MatchLookText(__instance, button);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixHeldItemHints, ex);
            }
        }

        /// <summary>Corrects the game's text before the other postfixes on it run.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowHoldText))]
        [HarmonyPriority(Priority.First)]
        private static void AfterShowHoldText(LookUI __instance, PickupableItem item)
        {
            try
            {
                if (FixGuard.IsOn(ModConfig.FixHeldItemHints))
                    HeldItemHints.MatchHoldText(__instance, item);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixHeldItemHints, ex);
            }
        }
    }
}
