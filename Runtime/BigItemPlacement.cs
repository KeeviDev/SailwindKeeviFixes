using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Tells which held item its holder placed the way it places big items in the current frame.</summary>
    internal static class BigItemPlacement
    {
        private static PickupableItemCollisionChecker placedChecker;

        private static int placedFrame = -1;

        /// <summary>
        /// Records that the item <paramref name="checker"/> belongs to is placed as a big item in the current frame.
        /// Must be called only when the holder reads the push out of colliders of the item it places.
        /// </summary>
        public static void OnPushOutRead(PickupableItemCollisionChecker checker)
        {
            placedChecker = checker;
            placedFrame = Time.frameCount;
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is big or was placed as a big item by its holder in the current
        /// frame.
        /// </summary>
        public static bool IsPlacedAsBig(PickupableItem item)
        {
            return item.big
                || (placedFrame == Time.frameCount && item.colChecker != null && item.colChecker == placedChecker);
        }
    }
}
