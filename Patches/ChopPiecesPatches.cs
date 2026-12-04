using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Places the firewood of items chopped with a hatchet; see <see cref="CutPieces"/>.</summary>
    [HarmonyPatch]
    internal static class ChopPiecesPatches
    {
        private const string ChopMethod = "ChopItem";

        private const string Part = "the hatchet";

        private static readonly CutPieces Pieces = new CutPieces();

        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(ShipItemAxe), ChopMethod, new[] { typeof(ShipItem) }) != null
                && AccessTools.Method(typeof(SaveablePrefab), nameof(SaveablePrefab.RegisterToSave)) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the hatchet chop - the game may have updated. " +
                    "Chopped firewood may still fall through the floor.");
            }

            return supported;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ShipItemAxe), ChopMethod)]
        [HarmonyPriority(Priority.First)]
        private static void BeforeChop(ShipItemAxe __instance, ShipItem item)
        {
            try
            {
                Pieces.BeforeCut(__instance, FixGuard.IsOn(ModConfig.FixPiecePlacement, Part) ? item : null);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixPiecePlacement, Part, ex);
            }
        }

        /// <summary>Leaves the pieces to the mod that chopped the item in place of the game.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipItemAxe), ChopMethod)]
        private static void AfterGameChop(bool __runOriginal)
        {
            if (!__runOriginal)
                Pieces.LeavePieces();
        }

        /// <summary>
        /// Places the firewood registered during the chop, including pieces made by other patches on the same method.
        /// </summary>
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ShipItemAxe), ChopMethod)]
        private static Exception AfterChop(Exception __exception)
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
