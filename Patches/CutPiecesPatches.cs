using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Places the pieces of items cut with a knife; see <see cref="CutPieces"/>.</summary>
    [HarmonyPatch]
    internal static class CutPiecesPatches
    {
        private const string Part = "the knife";

        private static readonly CutPieces Pieces = new CutPieces();

        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(ShipItemKnife), nameof(ShipItemKnife.OnAltActivate)) != null
                && AccessTools.Method(typeof(SaveablePrefab), nameof(SaveablePrefab.RegisterToSave)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the knife cut - the game may have updated. " +
                    "Cut pieces may still appear at one end of the item.");
            }

            return supported;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ShipItemKnife), nameof(ShipItemKnife.OnAltActivate))]
        [HarmonyPriority(Priority.First)]
        private static void BeforeCut(ShipItemKnife __instance)
        {
            try
            {
                bool handled = __instance.held != null && FixGuard.IsOn(ModConfig.FixPiecePlacement, Part);
                Pieces.BeforeCut(__instance, handled ? __instance.held.GetPointedAtItem() : null);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixPiecePlacement, Part, ex);
            }
        }

        /// <summary>Leaves the pieces to the mod that cut the item in place of the game.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipItemKnife), nameof(ShipItemKnife.OnAltActivate))]
        private static void AfterGameCut(bool __runOriginal)
        {
            if (!__runOriginal)
                Pieces.LeavePieces();
        }

        /// <summary>
        /// Places the pieces registered during the cut, including pieces cut by other patches on the same method.
        /// </summary>
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ShipItemKnife), nameof(ShipItemKnife.OnAltActivate))]
        private static Exception AfterCut(Exception __exception)
        {
            try
            {
                if (FixGuard.IsOn(ModConfig.FixPiecePlacement, Part))
                    Pieces.AfterCut();
                else
                    Pieces.LeavePieces();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixPiecePlacement, Part, ex);
            }

            return __exception;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SaveablePrefab), nameof(SaveablePrefab.RegisterToSave))]
        private static void AfterRegisterToSave(SaveablePrefab __instance)
        {
            try
            {
                Pieces.OnRegistered(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixPiecePlacement, Part, ex);
            }
        }
    }
}
