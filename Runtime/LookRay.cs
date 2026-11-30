using System;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Casts the pointer's look ray past the item it holds, as <see cref="HeldItemLook"/> picks it, and against
    /// colliders where they are drawn on a moving boat, as <see cref="MovingBoatLook"/> casts it.
    /// </summary>
    internal static class LookRay
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[128];
        private static readonly Collider[] Nearby = new Collider[128];

        /// <summary>
        /// Casts <paramref name="ray"/> like <see cref="Physics.Raycast(Ray, out RaycastHit, float, int)"/> for the
        /// pointer <paramref name="holder"/>, with the fixes that change its look ray applied.
        /// </summary>
        /// <returns>Whether the ray hit anything.</returns>
        public static bool Cast(Ray ray, out RaycastHit hit, float maxDistance, int layerMask, GoPointer holder)
        {
            Transform skipped = HeldItemLook.SkippedItem(holder);
            float radius = MovingBoatLook.SearchRadius(ray, maxDistance);
            bool drawnOnly = radius <= 0f && AimingPlacement.ChecksDrawnHits(ray);
            if (skipped == null && radius <= 0f && !drawnOnly)
                return Physics.Raycast(ray, out hit, maxDistance, layerMask);

            try
            {
                int count = Collect(ray, maxDistance, layerMask, radius, Hits);
                if (drawnOnly)
                    count = KeepDrawn(ray, maxDistance, Hits, count);

                return Nearest(count, skipped, out hit);
            }
            catch (Exception ex)
            {
                if (skipped != null)
                    FixGuard.Stop(ModConfig.FixPlacementJitter, ex);
                if (radius > 0f || drawnOnly)
                    FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);

                return Physics.Raycast(ray, out hit, maxDistance, layerMask);
            }
        }

        /// <summary>
        /// Casts <paramref name="ray"/> like <see cref="Physics.RaycastNonAlloc(Ray, RaycastHit[], float, int)"/>,
        /// against colliders where they are drawn on a moving boat while
        /// <see cref="ModConfig.FixAimingOnMovingBoats"/> is on. Call it from a physics step.
        /// </summary>
        /// <returns>The number of hits written to <paramref name="results"/>, in no particular order.</returns>
        public static int CastAll(Ray ray, float maxDistance, int layerMask, RaycastHit[] results)
        {
            float radius = MovingBoatLook.SearchRadius(ray, maxDistance);
            bool drawnOnly = radius <= 0f && AimingPlacement.ChecksDrawnHits(ray);
            if (radius <= 0f && !drawnOnly)
                return Physics.RaycastNonAlloc(ray, results, maxDistance, layerMask);

            try
            {
                int count = Collect(ray, maxDistance, layerMask, radius, results);
                return drawnOnly ? KeepDrawn(ray, maxDistance, results, count) : count;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixAimingOnMovingBoats, ex);
                return Physics.RaycastNonAlloc(ray, results, maxDistance, layerMask);
            }
        }

        private static int Collect(Ray ray, float maxDistance, int layerMask, float radius, RaycastHit[] results)
        {
            if (radius <= 0f)
                return CastPlain(ray, maxDistance, layerMask, results);

            int nearby = Physics.OverlapCapsuleNonAlloc(
                ray.origin,
                ray.GetPoint(maxDistance),
                radius,
                Nearby,
                layerMask);
            if (nearby >= Nearby.Length)
            {
                Array.Clear(Nearby, 0, nearby);
                return CastPlain(ray, maxDistance, layerMask, results);
            }

            int count = 0;
            for (int i = 0; i < nearby && count < results.Length; i++)
            {
                if (MovingBoatLook.Raycast(Nearby[i], ray, maxDistance, out RaycastHit hit))
                    results[count++] = hit;
            }

            Array.Clear(Nearby, 0, nearby);
            return count;
        }

        private static int CastPlain(Ray ray, float maxDistance, int layerMask, RaycastHit[] results)
        {
            int count = Physics.RaycastNonAlloc(ray, results, maxDistance, layerMask);
            if (count < results.Length)
                return count;

            Array.Clear(results, 0, count);
            return Physics.Raycast(ray, out results[0], maxDistance, layerMask) ? 1 : 0;
        }

        private static int KeepDrawn(Ray ray, float maxDistance, RaycastHit[] results, int count)
        {
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                if (MovingBoatLook.RaycastWhereDrawn(results[i].collider, ray, maxDistance, out RaycastHit drawn))
                    results[kept++] = drawn;
            }

            Array.Clear(results, kept, count - kept);
            return kept;
        }

        private static bool Nearest(int count, Transform skipped, out RaycastHit hit)
        {
            hit = default(RaycastHit);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if ((skipped != null && Hits[i].collider.transform.IsChildOf(skipped))
                    || (found && Hits[i].distance >= hit.distance))
                    continue;

                hit = Hits[i];
                found = true;
            }

            Array.Clear(Hits, 0, count);
            return found;
        }
    }
}
