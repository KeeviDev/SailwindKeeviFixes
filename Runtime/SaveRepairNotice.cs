using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Tells the player what Keevi Fixes removed from or repaired in the loaded save.</summary>
    internal static class SaveRepairNotice
    {
        private const float ShownSeconds = 10f;
        private const float MaxWaitSeconds = 10f;

        private static readonly AccessTools.FieldRef<NotificationUi, float> NotificationTimer =
            AccessTools.FieldRefAccess<NotificationUi, float>("timer");

        /// <summary>
        /// Logs <paramref name="report"/> in full, then, when it has anything to tell the player, waits until the
        /// game's notification is free, for at most <see cref="MaxWaitSeconds"/> of real time, and until no menu with
        /// a cursor is open when it asks for <see cref="SaveRepairDialog"/>, and shows it as <see cref="Present"/>
        /// does.
        /// </summary>
        public static IEnumerator Show(SaveRepairReport report)
        {
            if (report.IsEmpty)
                yield break;

            Plugin.Log.LogWarning(SaveRepairText.Details(report));
            if (!report.HasSummary)
                yield break;

            float giveUpAt = Time.realtimeSinceStartup + MaxWaitSeconds;
            while (IsNotificationShown() && Time.realtimeSinceStartup < giveUpAt)
                yield return null;

            while (AsksForDialog(report) && GameState.inCursorMenu)
                yield return null;

            try
            {
                Present(report);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("Could not show what was repaired in the save: " + ex);
            }
        }

        /// <summary>
        /// Shows the summary of <paramref name="report"/> in <see cref="SaveRepairDialog"/> when a boat, an item or a
        /// saved object was removed for good and <see cref="ModConfig.SkipRepairDialog"/> is off, and in the game's
        /// notification otherwise or when the dialog can't open.
        /// </summary>
        public static void Present(SaveRepairReport report)
        {
            if (AsksForDialog(report) && SaveRepairDialog.Open(report))
                return;

            NotificationFit.Show(SaveRepairText.NoticeChoices(report), ShownSeconds);
        }

        /// <summary>
        /// Logs <paramref name="report"/>, what was removed when the items of <paramref name="owner"/> loaded after the
        /// save's report was shown, then, when an item was removed, waits until the game's notification is free, for
        /// at most <see cref="MaxWaitSeconds"/> of real time, and tells the player in it how many items were removed
        /// and why.
        /// </summary>
        public static IEnumerator ShowLate(SaveRepairReport report, SaveableObject owner)
        {
            Plugin.Log.LogWarning(SaveRepairText.LateDetails(report));
            if (!report.HasLosses)
                yield break;

            float giveUpAt = Time.realtimeSinceStartup + MaxWaitSeconds;
            while (IsNotificationShown() && Time.realtimeSinceStartup < giveUpAt)
                yield return null;

            try
            {
                var notice = new List<IList<string>> { SaveRepairText.LateNotice(report, owner) };
                NotificationFit.Show(notice, ShownSeconds);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("Could not show what was removed when the items loaded: " + ex);
            }
        }

        private static bool AsksForDialog(SaveRepairReport report)
        {
            return report.HasLosses && !ModConfig.SkipRepairDialog.Value;
        }

        private static bool IsNotificationShown()
        {
            return NotificationUi.instance != null && NotificationTimer(NotificationUi.instance) > 0f;
        }
    }
}
