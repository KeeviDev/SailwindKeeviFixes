using System.Collections.Generic;

namespace KeeviFixes.Runtime
{
    /// <summary>Keeps the game from saving until it restarts, once the player chooses that.</summary>
    internal static class SaveSuppression
    {
        private const float NoticeSeconds = 5f;

        /// <summary>Gets whether saving is suppressed.</summary>
        public static bool IsOn { get; private set; }

        /// <summary>Suppresses saving until the game restarts.</summary>
        public static void TurnOn()
        {
            IsOn = true;
            Plugin.Log.LogWarning("Saving is suppressed until the game restarts.");
        }

        /// <summary>Tells the player that a save was skipped because saving is suppressed.</summary>
        public static void NotifySkippedSave()
        {
            Plugin.Log.LogInfo("Skipped a save: saving is suppressed until the game restarts.");
            var notice = new List<IList<string>>
            {
                new[] { Plugin.PLUGIN_NAME, "Saving is suppressed until you restart the game" },
            };
            NotificationFit.Show(notice, NoticeSeconds);
        }
    }
}
