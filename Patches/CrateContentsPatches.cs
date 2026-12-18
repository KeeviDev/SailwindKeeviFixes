using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Keeps stored items with their crate when the game saves, loads and caches items; see
    /// <see cref="CrateContents"/>.
    /// </summary>
    [HarmonyPatch]
    internal static class CrateContentsPatches
    {
        private const string ReadSaveMethod = "LoadNeeds";
        private const string CacheMethod = "CacheCurrentItems";
        private const string SpawnCacheMethod = "SpawnCachedItems";

        /// <summary>Skips these patches, with a warning, when the game lacks the members they rely on.</summary>
        private static bool Prepare()
        {
            FieldInfo cache = AccessTools.Field(typeof(BoatLocalItems), "cachedItems");
            bool supported = AccessTools.Method(typeof(SaveLoadManager), ReadSaveMethod) != null
                && AccessTools.Method(typeof(SaveLoadManager), nameof(SaveLoadManager.SaveGame)) != null
                && AccessTools.Method(typeof(BoatLocalItems), CacheMethod) != null
                && AccessTools.Method(typeof(BoatLocalItems), nameof(BoatLocalItems.CacheItemsOnSinking)) != null
                && AccessTools.Method(typeof(BoatLocalItems), SpawnCacheMethod) != null
                && cache != null && cache.FieldType == typeof(List<SavePrefabData>);
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the save loading or boat caching members - the game may have updated. " +
                    "Items stored in crates may still fall out of them after loading.");
            }

            return supported;
        }

        /// <summary>Repairs the saved items after the game has read the save and before it places them.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SaveLoadManager), ReadSaveMethod)]
        private static void AfterSaveRead(SaveContainer save)
        {
            try
            {
                CrateContents.RepairSave(save.savedPrefabs);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixItemsFallingOutOfCrates, ex);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.SaveGame))]
        private static void BeforeSaving()
        {
            try
            {
                CrateContents.MatchCrateParents();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixItemsFallingOutOfCrates, ex);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BoatLocalItems), CacheMethod)]
        private static void BeforeCaching()
        {
            try
            {
                CrateContents.MatchCrateParents();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixItemsFallingOutOfCrates, ex);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BoatLocalItems), nameof(BoatLocalItems.CacheItemsOnSinking))]
        private static void BeforeSinking()
        {
            try
            {
                CrateContents.MatchCrateParents();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixItemsFallingOutOfCrates, ex);
            }
        }

        /// <summary>
        /// Frees the cached items whose crate no longer exists before the cache spawns, after the other prefixes on the
        /// spawn have changed the cache.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BoatLocalItems), SpawnCacheMethod)]
        [HarmonyPriority(Priority.Low)]
        private static void BeforeSpawnCache(BoatLocalItems __instance, List<SavePrefabData> ___cachedItems)
        {
            try
            {
                CrateContents.FreeItemsOfMissingCrates(__instance, ___cachedItems);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixItemsFallingOutOfCrates, ex);
            }
        }
    }
}
