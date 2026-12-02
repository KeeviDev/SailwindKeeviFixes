using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Feeds <see cref="ModOrigins"/> the game's own items and the boats mods create.</summary>
    [HarmonyPatch]
    internal static class ModOriginsPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
        [HarmonyPriority(Priority.First)]
        private static void BeforeDirectoryStart(PrefabsDirectory __instance)
        {
            ModOrigins.RememberGameItems(__instance.directory);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.AddObject))]
        private static void BeforeObjectAdded(SaveableObject obj)
        {
            if (FixGuard.IsOn(ModConfig.FixFailedLoads))
                ModOrigins.OnObjectAdded(obj);
        }
    }
}
