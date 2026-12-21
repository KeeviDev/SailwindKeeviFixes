using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Checks the cleat a loaded mooring line is saved as tied to; see <see cref="MooringNumbers"/>.
    /// </summary>
    [HarmonyPatch(typeof(SaveableObject), nameof(SaveableObject.Load))]
    internal static class MooringNumberPatch
    {
        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            if (!MooringNumbers.IsSupported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the game's cleat numbers - the game may have updated. " +
                    "A loaded mooring line may be tied to a cleat far from its boat.");
            }

            return MooringNumbers.IsSupported;
        }

        private static void Prefix(SaveableObject __instance, SaveObjectData data)
        {
            try
            {
                MooringNumbers.Check(__instance, data);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixMoorings, ex);
            }
        }
    }
}
