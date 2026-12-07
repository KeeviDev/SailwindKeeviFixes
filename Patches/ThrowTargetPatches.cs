using System;
using HarmonyLib;
using KeeviFixes.Configuration;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Lets the throw key throw the held item whatever the player looks at, while <see cref="ModConfig.FixThrowing"/>
    /// is on.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer))]
    internal static class ThrowTargetPatches
    {
        private const string Part = "throws while you look at something";

        private static readonly AccessTools.FieldRef<GoPointer, GoPointerButton> PointedAtButton =
            Find<GoPointerButton>("pointedAtButton");

        private static readonly AccessTools.FieldRef<GoPointer, GoPointerButton> StickyClickedButton =
            Find<GoPointerButton>("stickyClickedButton");

        private static readonly AccessTools.FieldRef<GoPointer, float> CurrentLookDistance =
            Find<float>("currentLookDistance");

        /// <summary>Skips these patches, with a warning, when the game lacks the pointer members they rely on.</summary>
        private static bool Prepare()
        {
            bool supported = AccessTools.Method(typeof(GoPointer), "FixedUpdate") != null
                && AccessTools.Method(typeof(GoPointer), "LateUpdate") != null
                && PointedAtButton != null
                && StickyClickedButton != null
                && CurrentLookDistance != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the GoPointer look target - the game may have updated. " +
                    "The throw button may still do nothing while you look at something you can use.");
            }

            return supported;
        }

        /// <summary>Makes the pointer target nothing after its look ray while the throw key is held.</summary>
        [HarmonyPostfix]
        [HarmonyPatch("FixedUpdate")]
        [HarmonyPriority(Priority.Last)]
        private static void AfterLook(GoPointer __instance)
        {
            try
            {
                if (GameInput.GetKey(InputName.Throw) && IsAimingThrow(__instance))
                    ClearTarget(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixThrowing, Part, ex);
            }
        }

        /// <summary>
        /// Makes the pointer target nothing for the frame while the throw key is held or was just released, so the
        /// frame handles the held item as when looking at nothing.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch("LateUpdate")]
        [HarmonyPriority(Priority.First)]
        private static void BeforeThrow(GoPointer __instance)
        {
            try
            {
                if ((GameInput.GetKey(InputName.Throw) || GameInput.GetKeyUp(InputName.Throw))
                    && IsAimingThrow(__instance))
                    ClearTarget(__instance);
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixThrowing, Part, ex);
            }
        }

        /// <summary>
        /// Returns whether the crosshair <paramref name="pointer"/> targets something while it holds an item it can
        /// throw, outside menus with a cursor, sticky clicks, the pick-up key and a hammer aimed at a nailed item.
        /// </summary>
        private static bool IsAimingThrow(GoPointer pointer)
        {
            GoPointerButton target = PointedAtButton(pointer);
            return pointer.type == GoPointer.PointerType.crosshairMouse
                && target != null
                && pointer.GetHeldItem() is ShipItem held
                && !(held is ShipItemHammer && target is ShipItem item && item.nailed)
                && StickyClickedButton(pointer) == null
                && !GameState.inCursorMenu
                && !GameInput.GetKey(InputName.PickUp)
                && !GameInput.GetKeyUp(InputName.PickUp)
                && FixGuard.IsOn(ModConfig.FixThrowing, Part);
        }

        /// <summary>
        /// Makes <paramref name="pointer"/> target nothing and stops outlining what it targeted, unless that is clicked.
        /// </summary>
        private static void ClearTarget(GoPointer pointer)
        {
            GoPointerButton target = PointedAtButton(pointer);
            if (!target.IsCliked())
                target.ForceUnlook();

            PointedAtButton(pointer) = null;
            CurrentLookDistance(pointer) = 0f;
        }

        private static AccessTools.FieldRef<GoPointer, TField> Find<TField>(string name)
        {
            var field = AccessTools.Field(typeof(GoPointer), name);
            return field != null && field.FieldType == typeof(TField)
                ? AccessTools.FieldRefAccess<GoPointer, TField>(field)
                : null;
        }
    }
}
