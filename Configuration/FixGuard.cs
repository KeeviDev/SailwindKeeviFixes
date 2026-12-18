using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace KeeviFixes.Configuration
{
    /// <summary>
    /// Turns a fix, or one part of it, off until the game restarts once it throws, or once it keeps throwing for
    /// <see cref="StreakToStop"/> seconds.
    /// </summary>
    internal static class FixGuard
    {
        private const float StreakToStop = 5f;

        private const float MaxStreakGap = 1f;

        private static readonly HashSet<ConfigEntryBase> Stopped = new HashSet<ConfigEntryBase>();

        private static readonly Dictionary<ConfigEntryBase, HashSet<string>> StoppedParts =
            new Dictionary<ConfigEntryBase, HashSet<string>>();

        private static readonly Dictionary<ConfigEntryBase, ErrorStreak> Streaks =
            new Dictionary<ConfigEntryBase, ErrorStreak>();

        /// <summary>Gets whether <paramref name="fix"/> is turned on and has not been stopped by an error.</summary>
        public static bool IsOn(ConfigEntry<bool> fix)
        {
            return fix.Value && (Stopped.Count == 0 || !Stopped.Contains(fix));
        }

        /// <summary>
        /// Gets whether <paramref name="fix"/> is set to <paramref name="mode"/> and has not been stopped by an error.
        /// </summary>
        public static bool IsOn<T>(ConfigEntry<T> fix, T mode)
        {
            return EqualityComparer<T>.Default.Equals(fix.Value, mode)
                && (Stopped.Count == 0 || !Stopped.Contains(fix));
        }

        /// <summary>
        /// Gets whether <paramref name="fix"/> is turned on and neither it nor its <paramref name="part"/> has been
        /// stopped by an error.
        /// </summary>
        public static bool IsOn(ConfigEntry<bool> fix, string part)
        {
            HashSet<string> parts;
            return IsOn(fix)
                && (StoppedParts.Count == 0 || !StoppedParts.TryGetValue(fix, out parts) || !parts.Contains(part));
        }

        /// <summary>
        /// Turns <paramref name="fix"/> off until the game restarts and logs <paramref name="error"/>.
        /// </summary>
        public static void Stop(ConfigEntryBase fix, Exception error)
        {
            if (Stopped.Add(fix))
            {
                Plugin.Log.LogError(string.Format(
                    "\"{0}\" ran into an error and is off until the game restarts: {1}",
                    fix.Definition.Key,
                    error));
            }
        }

        /// <summary>
        /// Turns <paramref name="part"/> of <paramref name="fix"/> off until the game restarts and logs
        /// <paramref name="error"/>.
        /// </summary>
        public static void Stop(ConfigEntryBase fix, string part, Exception error)
        {
            HashSet<string> parts;
            if (!StoppedParts.TryGetValue(fix, out parts))
            {
                parts = new HashSet<string>();
                StoppedParts.Add(fix, parts);
            }

            if (parts.Add(part))
            {
                Plugin.Log.LogError(string.Format(
                    "\"{0}\" ran into an error and is off for {1} until the game restarts: {2}",
                    fix.Definition.Key,
                    part,
                    error));
            }
        }

        /// <summary>
        /// Records that <paramref name="fix"/> threw <paramref name="error"/> and logs the first error of each streak.
        /// Once the fix's errors have gone on for <see cref="StreakToStop"/> seconds, with no gap longer than
        /// <see cref="MaxStreakGap"/> seconds, turns the fix off until the game restarts.
        /// </summary>
        public static void ReportError(ConfigEntryBase fix, Exception error)
        {
            if (Stopped.Contains(fix))
                return;

            float now = Time.unscaledTime;
            ErrorStreak streak;
            if (!Streaks.TryGetValue(fix, out streak) || now - streak.Last > MaxStreakGap)
            {
                streak = new ErrorStreak { Start = now };
                Streaks[fix] = streak;
                Plugin.Log.LogError(string.Format(
                    "\"{0}\" ran into an error and keeps running; it is turned off if errors go on for {1} seconds: {2}",
                    fix.Definition.Key,
                    StreakToStop,
                    error));
            }

            streak.Last = now;
            if (now - streak.Start < StreakToStop)
                return;

            Streaks.Remove(fix);
            Stopped.Add(fix);
            Plugin.Log.LogError(string.Format(
                "\"{0}\" is off until the game restarts after {1} seconds of errors. The last one: {2}",
                fix.Definition.Key,
                StreakToStop,
                error));
        }

        /// <summary>
        /// Holds the <see cref="Time.unscaledTime"/> of the first and of the latest of a fix's errors that follow each
        /// other closely.
        /// </summary>
        private sealed class ErrorStreak
        {
            public float Start;

            public float Last;
        }
    }
}
