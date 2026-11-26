using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace KeeviFixes.Configuration
{
    /// <summary>Carries the values of settings the mod no longer has over to the settings that replace them.</summary>
    internal static class LegacyConfig
    {
        private static readonly PropertyInfo OrphanedEntries =
            AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");

        /// <summary>
        /// Gives <paramref name="target"/> the value <paramref name="config"/>'s file holds under
        /// <paramref name="oldDefinition"/>, a setting no longer bound, and removes that setting from the file. Leaves
        /// <paramref name="target"/> as it is when the file has no such setting or its value is not true or false.
        /// </summary>
        public static void CarryOver(ConfigFile config, ConfigDefinition oldDefinition, ConfigEntry<bool> target)
        {
            var orphaned = OrphanedEntries?.GetValue(config, null) as Dictionary<ConfigDefinition, string>;
            if (orphaned == null)
            {
                Plugin.Log.LogWarning(string.Format(
                    "Could not read the settings file's old settings - BepInEx may have updated. \"{0}\" starts at " +
                    "its default instead of the value of \"{1}\".",
                    target.Definition.Key,
                    oldDefinition.Key));
                return;
            }

            if (!orphaned.TryGetValue(oldDefinition, out string value))
                return;

            orphaned.Remove(oldDefinition);
            if (bool.TryParse(value, out bool enabled))
                target.Value = enabled;

            config.Save();
        }
    }
}
