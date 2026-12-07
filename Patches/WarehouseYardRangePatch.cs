using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Lets a warehouse yard sell a good only while the good is inside the yard, wherever in the yard it stands,
    /// instead of while it is within the game's distance of the market, while
    /// <see cref="ModConfig.FixWarehouseYard"/> is on.
    /// </summary>
    [HarmonyPatch(typeof(IslandMarketWarehouseArea), ValidityMethod)]
    internal static class WarehouseYardRangePatch
    {
        private const string ValidityMethod = "IsGoodValid";

        private const string Part = "the yard's bounds";

        private static readonly MethodInfo VanillaDistance =
            AccessTools.Method(typeof(Vector3), nameof(Vector3.Distance), new[] { typeof(Vector3), typeof(Vector3) });

        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            bool supported = VanillaDistance != null
                && AccessTools.Method(
                    typeof(IslandMarketWarehouseArea),
                    ValidityMethod,
                    new[] { typeof(Good) }) != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the warehouse yard sale check - the game may have updated. " +
                    "Goods in the far part of a big warehouse yard may still not sell, and goods just outside a yard " +
                    "may still sell.");
            }

            return supported;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int index = codes.FindIndex(code => code.Calls(VanillaDistance));
            if (index < 0)
            {
                Plugin.Log.LogError(
                    "Could not find the market distance check in IslandMarketWarehouseArea.IsGoodValid - the game " +
                    "may have updated. Goods in the far part of a big warehouse yard may still not sell.");
                return codes;
            }

            codes.InsertRange(index + 1, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(
                    OpCodes.Call,
                    AccessTools.Method(typeof(WarehouseYardRangePatch), nameof(SaleDistance))),
            });
            return codes;
        }

        /// <summary>
        /// Returns <paramref name="distance"/>, the good's distance from the market, while the fix is off; otherwise
        /// returns no distance for a good inside <paramref name="yard"/> and an endless one for a good outside it.
        /// </summary>
        private static float SaleDistance(float distance, IslandMarketWarehouseArea yard, Good good)
        {
            if (!FixGuard.IsOn(ModConfig.FixWarehouseYard, Part))
                return distance;

            try
            {
                return WarehouseYardGoods.IsInYard(yard, good) ? 0f : float.PositiveInfinity;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixWarehouseYard, Part, ex);
                return distance;
            }
        }
    }
}
