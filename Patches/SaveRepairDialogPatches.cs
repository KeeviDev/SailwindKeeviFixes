using HarmonyLib;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Keeps the pause menu closed while <see cref="SaveRepairDialog"/> is open, and skips every save while
    /// <see cref="SaveSuppression"/> is on.
    /// </summary>
    [HarmonyPatch]
    internal static class SaveRepairDialogPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(StartMenu), "LateUpdate")]
        private static bool BeforePauseKeys()
        {
            return !SaveRepairDialog.IsOpen;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.SaveGame))]
        private static bool BeforeSave()
        {
            if (!SaveSuppression.IsOn)
                return true;

            SaveSuppression.NotifySkippedSave();
            return false;
        }
    }
}
