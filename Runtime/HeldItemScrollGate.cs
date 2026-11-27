using System;
using KeeviFixes.Configuration;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps the scroll wheel away from the held item while a menu or the map view is open, while
    /// <see cref="ModConfig.FixHeldItemTurningInMenus"/> is on.
    /// </summary>
    internal static class HeldItemScrollGate
    {
        /// <summary>
        /// Returns the scroll input <paramref name="holder"/> passes to its held item: none for the mouse pointer while
        /// a menu or the map view is open, and the game's scroll input otherwise.
        /// </summary>
        public static float ReadScroll(GoPointer holder)
        {
            float input = GameInput.GetScrollAxis();
            if (input == 0f)
                return input;

            try
            {
                return IsInMenu(holder) && FixGuard.IsOn(ModConfig.FixHeldItemTurningInMenus) ? 0f : input;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixHeldItemTurningInMenus, ex);
                return input;
            }
        }

        private static bool IsInMenu(GoPointer holder)
        {
            return holder.type == GoPointer.PointerType.crosshairMouse && GameState.inCursorMenu;
        }
    }
}
