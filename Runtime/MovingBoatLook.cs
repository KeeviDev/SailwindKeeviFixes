using System;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Casts look rays against colliders where they are drawn rather than where physics has them, while
    /// <see cref="ModConfig.FixAimingOnMovingBoats"/> is on.
    /// </summary>
    internal static class MovingBoatLook
    {
        private const float MinLag = 0.01f;
        private const float MaxLag = 1f;
        private const float Margin = 0.01f;

        private static Transform cachedHull;
        private static Rigidbody cachedBoat;
        private static int countedFrame = -1;
        private static float countedStepTime = -1f;
        private static int stepsThisFrame;

        /// <summary>
        /// Returns the radius, in metres, around <paramref name="ray"/> within which a collider drawn on its path can
        /// stand in physics, or 0 when the fix is off, the game ignores the look ray or the player's boat moves too
        /// little for that to matter. Call it from a physics step.
        /// </summary>
        public static float SearchRadius(Ray ray, float maxDistance)
        {
            if (!FixGuard.IsOn(ModConfig.FixAimingOnMovingBoats, AimingFixMode.RayCorrection))
                return 0f;

            try
            {
                int steps = CountStep();
                Rigidbody boat = PlayerBoat();
                if (boat == null || GameState.sleeping || GameState.inBed || BoatCamera.on)
                    return 0f;

                float speed = Mathf.Max(
                    boat.GetPointVelocity(ray.origin).magnitude,
                    boat.GetPointVelocity(ray.GetPoint(maxDistance)).magnitude);
                float lag = speed * Time.fixedDeltaTime * steps;
                return lag >= MinLag ? Mathf.Min(lag, MaxLag) + Margin : 0f;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);
                return 0f;
            }
        }

        /// <summary>
        /// Casts <paramref name="ray"/> against <paramref name="collider"/> where it is drawn while the fix is on, and
        /// where physics has it otherwise. The hit's point and normal are where the collider is drawn.
        /// </summary>
        /// <returns>Whether the ray hit the collider within <paramref name="maxDistance"/>.</returns>
        public static bool Raycast(Collider collider, Ray ray, float maxDistance, out RaycastHit hit)
        {
            if (!ShiftsToDrawn())
                return collider.Raycast(ray, out hit, maxDistance);

            try
            {
                return RaycastWhereDrawn(collider, ray, maxDistance, out hit);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);
                return collider.Raycast(ray, out hit, maxDistance);
            }
        }

        /// <summary>
        /// Casts <paramref name="ray"/> against <paramref name="collider"/> where it is drawn. The hit's point and
        /// normal are where the collider is drawn.
        /// </summary>
        /// <returns>Whether the ray hit the collider within <paramref name="maxDistance"/>.</returns>
        public static bool RaycastWhereDrawn(Collider collider, Ray ray, float maxDistance, out RaycastHit hit)
        {
            PhysicsShift shift = PhysicsShift.Of(collider);
            if (!collider.Raycast(shift.ToPhysics(ray), out hit, maxDistance))
                return false;

            hit.point = shift.PointToDrawn(hit.point);
            hit.normal = shift.DirectionToDrawn(hit.normal);
            return true;
        }

        /// <summary>
        /// Returns where <paramref name="physicsPoint"/>, a point on <paramref name="collider"/> as physics has it,
        /// is drawn while the fix is on, and the point itself otherwise.
        /// </summary>
        public static Vector3 ToDrawn(Collider collider, Vector3 physicsPoint)
        {
            if (!ShiftsToDrawn())
                return physicsPoint;

            try
            {
                return PhysicsShift.Of(collider).PointToDrawn(physicsPoint);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);
                return physicsPoint;
            }
        }

        private static bool ShiftsToDrawn()
        {
            return FixGuard.IsOn(ModConfig.FixAimingOnMovingBoats, AimingFixMode.RayCorrection)
                || AimingPlacement.IsActive;
        }

        /// <summary>Returns how many physics steps the current frame has run, this one included.</summary>
        private static int CountStep()
        {
            if (Time.frameCount != countedFrame)
            {
                countedFrame = Time.frameCount;
                stepsThisFrame = 0;
            }

            if (stepsThisFrame == 0 || Time.fixedUnscaledTime != countedStepTime)
            {
                countedStepTime = Time.fixedUnscaledTime;
                stepsThisFrame++;
            }

            return stepsThisFrame;
        }

        /// <summary>Returns the body of the boat the player is on, or null when the player is on none.</summary>
        public static Rigidbody PlayerBoat()
        {
            Transform hull = GameState.currentBoat;
            if (hull != cachedHull)
            {
                cachedHull = hull;
                cachedBoat = hull != null ? hull.GetComponentInParent<Rigidbody>() : null;
            }

            return cachedBoat;
        }

        /// <summary>The rigid motion that takes a collider's drawn pose to its pose in physics.</summary>
        public struct PhysicsShift
        {
            private Quaternion rotation;
            private Vector3 offset;

            /// <summary>
            /// Returns the shift of the kinematic body <paramref name="collider"/> belongs to, or no shift for a
            /// collider of a dynamic body or of none.
            /// </summary>
            public static PhysicsShift Of(Collider collider)
            {
                Rigidbody body = collider.attachedRigidbody;
                if (body == null || !body.isKinematic)
                    return new PhysicsShift { rotation = Quaternion.identity, offset = Vector3.zero };

                Transform drawn = body.transform;
                Quaternion rotation = body.rotation * Quaternion.Inverse(drawn.rotation);
                return new PhysicsShift { rotation = rotation, offset = body.position - rotation * drawn.position };
            }

            public Ray ToPhysics(Ray ray)
            {
                return new Ray(rotation * ray.origin + offset, rotation * ray.direction);
            }

            public Vector3 PointToDrawn(Vector3 point)
            {
                return Quaternion.Inverse(rotation) * (point - offset);
            }

            public Vector3 DirectionToDrawn(Vector3 direction)
            {
                return Quaternion.Inverse(rotation) * direction;
            }
        }
    }
}
