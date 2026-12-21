using System.Collections.Generic;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps the length a mooring line was tied or set to when its boat wakes up, unless the boat lies farther away,
    /// and takes in the slack as the boat comes closer. Gives a line loaded as tied the length it was saved with when
    /// it is tied back to the cleat under its saved end.
    /// </summary>
    internal static class MooringLineLength
    {
        private const float Tolerance = 0.01f;

        /// <summary>Longest length, in metres, a saved line length is accepted at.</summary>
        private const float LongestSavedLength = 50f;

        private static readonly Dictionary<PickupableBoatMooringRope, float> KeptLengths =
            new Dictionary<PickupableBoatMooringRope, float>();

        private static readonly HashSet<PickupableBoatMooringRope> LoadedTies =
            new HashSet<PickupableBoatMooringRope>();

        private static readonly Dictionary<PickupableBoatMooringRope, LoadedLine> LoadedLines =
            new Dictionary<PickupableBoatMooringRope, LoadedLine>();

        private static bool isLoading;

        /// <summary>Marks the start of loading a save; must run before the game loads any line.</summary>
        public static void BeforeLoadGame()
        {
            isLoading = true;
        }

        /// <summary>
        /// Remembers a line the game has just loaded as tied, with where its end was saved, unless it was tied before
        /// the save loaded.
        /// </summary>
        public static void OnLoaded(SaveableObject saveable, SaveObjectData data)
        {
            if (data == null || !data.extraSetting)
                return;

            PickupableBoatMooringRope line = saveable.GetComponent<PickupableBoatMooringRope>();
            if (line == null || (line.IsMoored() && !LoadedTies.Contains(line)))
                return;

            Vector3 savedEnd = (Vector3)data.position + FloatingOriginManager.instance.outCurrentOffset;
            LoadedLines[line] = new LoadedLine(saveable.sceneIndex, ToShiftingWorld(savedEnd));
        }

        /// <summary>
        /// Remembers the length of a line just tied. A line loaded as tied and first tied to the cleat under its
        /// saved end gets the length it was saved with, applied on its boat's next awake update; a line tied while
        /// the save loads gets its length from <see cref="AfterLoadGame"/>.
        /// </summary>
        public static void OnTied(PickupableBoatMooringRope line)
        {
            SpringJoint spring = MooringLineFields.MooredSpring(line);
            if (spring == null)
                return;

            if (isLoading)
            {
                LoadedTies.Add(line);
                return;
            }

            if (!TryKeepSavedLength(line, spring))
                SetKeptLength(line, spring.maxDistance);
        }

        /// <summary>
        /// Looks up the saved length of every line loaded as tied, and gives each line tied while the save loaded
        /// its saved length, or no kept length when it has none, applied on its boat's next awake update. Must run at
        /// the end of loading, after every line the load ties is tied.
        /// </summary>
        public static void AfterLoadGame()
        {
            try
            {
                Dictionary<int, float> savedLengths = MooringLineSave.IsSupported ? MooringLineSave.Read() : null;
                foreach (PickupableBoatMooringRope line in new List<PickupableBoatMooringRope>(LoadedLines.Keys))
                    LoadedLines[line] = LoadedLines[line].WithLength(SavedLength(LoadedLines[line], savedLengths));

                foreach (PickupableBoatMooringRope line in LoadedTies)
                {
                    SpringJoint spring = line != null ? MooringLineFields.MooredSpring(line) : null;
                    if (spring == null || TryKeepSavedLength(line, spring))
                        continue;

                    KeptLengths.Remove(line);
                    MooringLineFields.IsLengthDue(line) = true;
                }
            }
            finally
            {
                LoadedTies.Clear();
                isLoading = false;
            }
        }

        /// <summary>
        /// Remembers the length the player just gave a tied line.
        /// </summary>
        public static void Remember(PickupableBoatMooringRope line)
        {
            SpringJoint spring = MooringLineFields.MooredSpring(line);
            if (spring != null)
                SetKeptLength(line, spring.maxDistance);
        }

        /// <summary>
        /// Gives a tied line whose boat has just woken up its kept length, or the boat's distance when that is longer
        /// or no length is kept. Must run before the line's own update.
        /// </summary>
        public static void OnBoatWoken(PickupableBoatMooringRope line, SpringJoint spring)
        {
            float distance = MooringLineFields.MeasureDistance(line, spring);
            if (!FixGuard.IsOn(ModConfig.FixMooringLineLength))
            {
                SetKeptLength(line, distance);
                return;
            }

            float kept = KeptLength(line) > 0f ? KeptLength(line) : distance;
            SetKeptLength(line, kept);
            MooringLineFields.IsLengthDue(line) = false;
            MooringLineFields.SetLength(line, spring, Mathf.Max(kept, distance));
        }

        /// <summary>
        /// Shortens a tied line that is longer than its kept length as its boat comes closer, never below the kept
        /// length or the boat's distance.
        /// </summary>
        public static void TakeInSlack(PickupableBoatMooringRope line, SpringJoint spring)
        {
            float kept = KeptLength(line);
            if (!FixGuard.IsOn(ModConfig.FixMooringLineLength) || kept <= 0f || spring.maxDistance <= kept + Tolerance)
                return;

            float distance = MooringLineFields.MeasureDistance(line, spring);
            if (distance < spring.maxDistance)
                MooringLineFields.SetLength(line, spring, Mathf.Max(kept, distance));
        }

        /// <summary>
        /// Returns the length kept for <paramref name="line"/>, or 0 when none is kept.
        /// </summary>
        public static float KeptLength(PickupableBoatMooringRope line)
        {
            float length;
            return KeptLengths.TryGetValue(line, out length) ? length : 0f;
        }

        private static void SetKeptLength(PickupableBoatMooringRope line, float length)
        {
            KeptLengths[line] = length;
        }

        /// <summary>
        /// Gives a line loaded as tied, on its first tie since, the length it was saved with when it is tied to the
        /// cleat under its saved end and a saved length is known, applied on its boat's next awake update.
        /// </summary>
        /// <returns>Whether the line got its saved length.</returns>
        private static bool TryKeepSavedLength(PickupableBoatMooringRope line, SpringJoint spring)
        {
            LoadedLine loaded;
            if (!LoadedLines.TryGetValue(line, out loaded))
                return false;

            LoadedLines.Remove(line);
            if (loaded.SavedLength <= 0f || !loaded.IsUnder(ToShiftingWorld(spring.transform.position)))
                return false;

            SetKeptLength(line, loaded.SavedLength);
            MooringLineFields.IsLengthDue(line) = true;
            return true;
        }

        /// <summary>
        /// Returns the length <paramref name="savedLengths"/> holds for a loaded line, or 0 when it holds none or one
        /// above <see cref="LongestSavedLength"/>.
        /// </summary>
        private static float SavedLength(LoadedLine loaded, Dictionary<int, float> savedLengths)
        {
            float length;
            if (savedLengths == null || !savedLengths.TryGetValue(loaded.SceneIndex, out length))
                return 0f;

            return length <= LongestSavedLength ? length : 0f;
        }

        private static Vector3 ToShiftingWorld(Vector3 worldPoint)
        {
            return Refs.shiftingWorld != null ? Refs.shiftingWorld.InverseTransformPoint(worldPoint) : worldPoint;
        }

        private struct LoadedLine
        {
            public readonly int SceneIndex;

            /// <summary>Holds where the line's end was saved, in the space of the shifting world.</summary>
            public readonly Vector3 SavedEnd;

            /// <summary>Holds the length the line was saved with, or 0 when none is known.</summary>
            public readonly float SavedLength;

            public LoadedLine(int sceneIndex, Vector3 savedEnd)
                : this(sceneIndex, savedEnd, 0f)
            {
            }

            private LoadedLine(int sceneIndex, Vector3 savedEnd, float savedLength)
            {
                SceneIndex = sceneIndex;
                SavedEnd = savedEnd;
                SavedLength = savedLength;
            }

            public LoadedLine WithLength(float savedLength)
            {
                return new LoadedLine(SceneIndex, SavedEnd, savedLength);
            }

            /// <summary>
            /// Returns whether <paramref name="cleat"/>, in the space of the shifting world, lies under the saved end
            /// seen from above, within <see cref="MooringRetie.MatchDistance"/>.
            /// </summary>
            public bool IsUnder(Vector3 cleat)
            {
                return new Vector2(cleat.x - SavedEnd.x, cleat.z - SavedEnd.z).magnitude <= MooringRetie.MatchDistance;
            }
        }
    }
}
