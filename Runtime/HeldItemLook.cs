using System;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Casts the pointer's look ray past every part of the item the pointer holds, while
    /// <see cref="ModConfig.FixPlacementJitter"/> is on.
    /// </summary>
    internal static class HeldItemLook
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>
        /// Casts <paramref name="ray"/> like <see cref="Physics.Raycast(Ray, out RaycastHit, float, int)"/>, leaving
        /// out the colliders of the item <paramref name="holder"/> holds and of every object under it.
        /// </summary>
        /// <returns>Whether the ray hit anything else.</returns>
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance, int layerMask, GoPointer holder)
        {
            PickupableItem heldItem = holder != null ? holder.GetHeldItem() : null;
            if (heldItem == null || !FixGuard.IsOn(ModConfig.FixPlacementJitter))
                return Physics.Raycast(ray, out hit, maxDistance, layerMask);

            try
            {
                return RaycastPast(ray, out hit, maxDistance, layerMask, heldItem.transform);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixPlacementJitter, ex);
                return Physics.Raycast(ray, out hit, maxDistance, layerMask);
            }
        }

        private static bool RaycastPast(
            Ray ray,
            out RaycastHit hit,
            float maxDistance,
            int layerMask,
            Transform heldItem)
        {
            int count = Physics.RaycastNonAlloc(ray, Hits, maxDistance, layerMask);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].collider.transform.IsChildOf(heldItem))
                    continue;

                if (nearest < 0 || Hits[i].distance < Hits[nearest].distance)
                    nearest = i;
            }

            hit = nearest >= 0 ? Hits[nearest] : default(RaycastHit);
            Array.Clear(Hits, 0, count);
            return nearest >= 0;
        }
    }
}
