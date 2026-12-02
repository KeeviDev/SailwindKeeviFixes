using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>Gives every notification the letters <see cref="NotificationFit"/> made smaller back.</summary>
    [HarmonyPatch(
        typeof(NotificationUi),
        nameof(NotificationUi.ShowNotification),
        new[] { typeof(string), typeof(float) })]
    internal static class NotificationFitPatch
    {
        [HarmonyPrefix]
        private static void BeforeShowing(NotificationUi __instance)
        {
            try
            {
                NotificationFit.BeforeNotification(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixFailedLoads, ex);
            }
        }
    }
}
