using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace KeeviFixes.Configuration
{
    /// <summary>
    /// Carries the values of settings the mod no longer has over to the settings that replace them, and removes those
    /// settings from the config file.
    /// </summary>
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
            if (!TryTake(config, oldDefinition, out string value))
                return;

            if (bool.TryParse(value, out bool enabled))
                target.Value = enabled;

            config.Save();
        }

        /// <summary>
        /// Removes <paramref name="oldDefinition"/>, a setting no longer bound, from <paramref name="config"/>'s file.
        /// </summary>
        public static void Remove(ConfigFile config, ConfigDefinition oldDefinition)
        {
            if (TryTake(config, oldDefinition, out _))
                config.Save();
        }

        /// <summary>
        /// Takes <paramref name="oldDefinition"/> out of the settings <paramref name="config"/> read from its file
        /// without binding them.
        /// </summary>
        /// <returns>False when the file has no such setting.</returns>
        private static bool TryTake(ConfigFile config, ConfigDefinition oldDefinition, out string value)
        {
            value = null;
            var orphaned = OrphanedEntries?.GetValue(config, null) as Dictionary<ConfigDefinition, string>;
            if (orphaned == null)
            {
                Plugin.Log.LogWarning(string.Format(
                    "Could not read the old settings in the settings file - BepInEx may have updated. \"{0}\" stays " +
                    "in the file unused.",
                    oldDefinition.Key));
                return false;
            }

            if (!orphaned.TryGetValue(oldDefinition, out value))
                return false;

            orphaned.Remove(oldDefinition);
            return true;
        }
    }
}
