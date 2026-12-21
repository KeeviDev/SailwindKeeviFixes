using System;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps the game from tying a loaded mooring line to a cleat that is not under the line's saved end.
    /// </summary>
    internal static class MooringNumbers
    {
        private static readonly Type MooringsType = AccessTools.TypeByName("Moorings");

        /// <summary>Whether the game numbers its cleats and ties loaded lines by those numbers.</summary>
        public static readonly bool IsSupported =
            MooringsType != null
            && AccessTools.Field(MooringsType, "instance") != null
            && AccessTools.Field(MooringsType, "moorings") != null;

        /// <summary>
        /// Clears the cleat number in <paramref name="data"/> when it saves a tied mooring line and the cleat with
        /// that number is missing or not under the line's saved end, seen from above, so the game loads the line
        /// without tying it.
        /// </summary>
        public static void Check(SaveableObject saveable, SaveObjectData data)
        {
            if (data == null || !data.extraSetting || data.extraValue == 0f || !FixGuard.IsOn(ModConfig.FixMoorings))
                return;

            PickupableBoatMooringRope line = saveable.GetComponent<PickupableBoatMooringRope>();
            if (line == null || IsUnderSavedEnd(CleatNumbered(data.extraValue), data))
                return;

            Plugin.Log.LogWarning(string.Format(
                "The mooring line {0} of {1} was saved as tied to cleat {2}, which is not under its end, so it " +
                "loads as tied to the cleat under its end instead.",
                line.name,
                line.GetBoatRigidbody().name,
                data.extraValue));
            data.extraValue = 0f;
        }

        private static GPButtonDockMooring CleatNumbered(float number)
        {
            GPButtonDockMooring[] cleats = Moorings.instance != null ? Moorings.instance.moorings : null;
            if (cleats == null || float.IsNaN(number) || number < 0f || number >= cleats.Length)
                return null;

            return cleats[(int)number];
        }

        private static bool IsUnderSavedEnd(GPButtonDockMooring cleat, SaveObjectData data)
        {
            if (cleat == null)
                return false;

            Vector3 end = (Vector3)data.position + FloatingOriginManager.instance.outCurrentOffset;
            Vector3 offset = cleat.transform.position - end;
            return new Vector2(offset.x, offset.z).magnitude <= MooringRetie.MatchDistance;
        }
    }
}
