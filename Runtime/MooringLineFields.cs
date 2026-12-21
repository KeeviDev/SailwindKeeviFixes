using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Accessors for the private <see cref="PickupableBoatMooringRope"/> members that hold a tied line's spring and
    /// length.
    /// </summary>
    internal static class MooringLineFields
    {
        /// <summary>The cleat's spring the line is tied with, or null while it is untied.</summary>
        public static readonly AccessTools.FieldRef<PickupableBoatMooringRope, SpringJoint> MooredSpring =
            Find<SpringJoint>("mooredToSpring");

        /// <summary>The line's parent aboard its boat.</summary>
        public static readonly AccessTools.FieldRef<PickupableBoatMooringRope, Transform> HomeParent =
            Find<Transform>("initialParent");

        /// <summary>The line's place aboard, in the space of <see cref="HomeParent"/>.</summary>
        public static readonly AccessTools.FieldRef<PickupableBoatMooringRope, Vector3> HomePosition =
            Find<Vector3>("initialPos");

        /// <summary>
        /// Whether the line's boat was asleep when the line last updated; the line measures its length again on the
        /// boat's first awake update while this is set.
        /// </summary>
        public static readonly AccessTools.FieldRef<PickupableBoatMooringRope, bool> IsLengthDue =
            Find<bool>("wasKinematic");

        /// <summary>Whether the game has every one of these members.</summary>
        public static bool AreFound
        {
            get { return MooredSpring != null && HomeParent != null && HomePosition != null && IsLengthDue != null; }
        }

        /// <summary>
        /// Returns the spring of a tied line whose boat is awake, or null when the line is untied or its boat sleeps.
        /// </summary>
        public static SpringJoint AwakeSpring(PickupableBoatMooringRope line)
        {
            SpringJoint spring = MooredSpring(line);
            Rigidbody boat = spring != null ? line.GetBoatRigidbody() : null;
            return boat != null && !boat.isKinematic ? spring : null;
        }

        /// <summary>Returns how far the cleat of <paramref name="spring"/> is from the line's place aboard.</summary>
        public static float MeasureDistance(PickupableBoatMooringRope line, SpringJoint spring)
        {
            Vector3 home = HomeParent(line).TransformPoint(HomePosition(line));
            return Vector3.Distance(spring.transform.position, home);
        }

        /// <summary>
        /// Sets the length of a tied line, for its spring and for the rope the game draws.
        /// </summary>
        public static void SetLength(PickupableBoatMooringRope line, SpringJoint spring, float length)
        {
            spring.maxDistance = length;
            line.currentRopeLengthSquared = length * length;
        }

        /// <summary>
        /// Returns an accessor for a private <see cref="PickupableBoatMooringRope"/> field, or null when the game has
        /// no field of that name and type.
        /// </summary>
        private static AccessTools.FieldRef<PickupableBoatMooringRope, T> Find<T>(string name)
        {
            FieldInfo field = AccessTools.Field(typeof(PickupableBoatMooringRope), name);
            return field != null && field.FieldType == typeof(T)
                ? AccessTools.FieldRefAccess<PickupableBoatMooringRope, T>(field)
                : null;
        }
    }
}
