using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps the physics bodies of items held in place on the player's moving boat where the items are drawn, and
    /// keeps the look ray to the colliders it hits where they are drawn, while
    /// <see cref="ModConfig.FixAimingOnMovingBoats"/> is set to <see cref="AimingFixMode.BodyCorrection"/>.
    /// </summary>
    internal static class AimingPlacement
    {
        private const float MinLag = 0.01f;
        private const int ItemInCrateLayer = 26;
        private static readonly Vector3 SyncNudge = new Vector3(0f, 0.001f, 0f);

        /// <summary>Gets whether the fix is on and the game aims the look ray.</summary>
        public static bool IsActive
        {
            get
            {
                return FixGuard.IsOn(ModConfig.FixAimingOnMovingBoats, AimingFixMode.BodyCorrection)
                    && !GameState.sleeping && !GameState.inBed && !BoatCamera.on;
            }
        }

        /// <summary>
        /// Moves the physics body of <paramref name="item"/> to where the item is drawn, leaving its pose unchanged,
        /// when the item is not held, not in a crate and stands on the player's boat, which moves it by 1 cm or more
        /// in a physics step.
        /// </summary>
        public static void Place(ShipItem item)
        {
            if (item.held || item.gameObject.layer == ItemInCrateLayer
                || !ReferenceEquals(item.currentActualBoat, GameState.currentBoat))
                return;

            Transform drawn = item.transform;
            if (!MovesInStep(drawn.position))
                return;

            Vector3 local = drawn.localPosition;
            drawn.localPosition = local + SyncNudge;
            drawn.localPosition = local;
        }

        /// <summary>
        /// Gets whether the look ray <paramref name="ray"/> should keep only the hits on colliders where they are
        /// drawn: the fix is active and the player's boat moves the ray's origin by 1 cm or more in a physics step.
        /// </summary>
        public static bool ChecksDrawnHits(Ray ray)
        {
            return IsActive && MovesInStep(ray.origin);
        }

        private static bool MovesInStep(Vector3 point)
        {
            Rigidbody boat = MovingBoatLook.PlayerBoat();
            return boat != null && boat.GetPointVelocity(point).magnitude * Time.fixedDeltaTime >= MinLag;
        }
    }
}
