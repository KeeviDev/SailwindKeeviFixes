using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Picks the item whose parts the pointer's look ray passes through, while
    /// <see cref="ModConfig.FixPlacementJitter"/> is on.
    /// </summary>
    internal static class HeldItemLook
    {
        /// <summary>
        /// Returns the item <paramref name="holder"/> holds while the fix is on, or null when the look ray hits
        /// everything.
        /// </summary>
        public static Transform SkippedItem(GoPointer holder)
        {
            PickupableItem heldItem = holder != null ? holder.GetHeldItem() : null;
            return heldItem != null && FixGuard.IsOn(ModConfig.FixPlacementJitter) ? heldItem.transform : null;
        }
    }
}
