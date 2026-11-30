using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;
using UnityEngine;

namespace KeeviFixes.Patches
{
    /// <summary>Routes the pointer's look ray through <see cref="Raycast"/>.</summary>
    [HarmonyPatch(typeof(GoPointer), "DoRaycast")]
    internal static class LookRayPatch
    {
        private static readonly MethodInfo VanillaRaycast = AccessTools.Method(
            typeof(Physics),
            nameof(Physics.Raycast),
            new[] { typeof(Ray), typeof(RaycastHit).MakeByRefType(), typeof(float), typeof(int) });

        private static GoPointer castingHolder;

        /// <summary>
        /// Skips this patch, with a warning, when the game lacks the look raycast; warns when the boat wall members
        /// are missing.
        /// </summary>
        private static bool Prepare(MethodBase original)
        {
            if (VanillaRaycast == null)
            {
                Plugin.Log.LogWarning(
                    "Could not find the look raycast - the game may have updated. " +
                    "Items behind boat walls may still be reachable, items you place on furniture may jitter, " +
                    "and the look may miss items on a moving boat.");
                return false;
            }

            if (original != null)
                return true;

            if (!BoatWalls.IsSupported)
                Plugin.Log.LogWarning(
                    "Could not find the WalkCols layer - the game may have updated. " +
                    "Items behind boat walls may still be reachable.");

            return true;
        }

        private static void Prefix(GoPointer __instance)
        {
            castingHolder = __instance;
        }

        private static void Finalizer()
        {
            castingHolder = null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo replacement = AccessTools.Method(typeof(LookRayPatch), nameof(Raycast));
            var codes = new List<CodeInstruction>(instructions);
            int index = codes.FindIndex(code => code.Calls(VanillaRaycast));
            if (index >= 0)
            {
                codes[index].operand = replacement;
                return codes;
            }

            Plugin.Log.LogError(
                "Could not find the look raycast to patch in GoPointer.DoRaycast - the game may have updated. " +
                "Items behind boat walls may still be reachable, items you place on furniture may jitter, " +
                "and the look may miss items on a moving boat.");
            return codes;
        }

        /// <summary>
        /// Casts the look ray of the pointer whose look ray is being cast, past the item it holds, against colliders
        /// where they are drawn on a moving boat and stopping at boat walls, while those settings are on. Returns
        /// whether the ray hit anything.
        /// </summary>
        private static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance, int layerMask)
        {
            bool found = LookRay.Cast(ray, out hit, maxDistance, layerMask, castingHolder);
            if (!found || !BoatWalls.IsSupported || !FixGuard.IsOn(ModConfig.FixReachingThroughWalls))
                return found;

            try
            {
                ShipItem item = BoatWalls.ItemFrom(hit.collider);
                RaycastHit wall;
                if (item != null && BoatWalls.FindWall(ray.origin, hit.point, item, out wall))
                    hit = wall;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixReachingThroughWalls, ex);
            }

            return found;
        }
    }

    /// <summary>Clears an item target behind a boat wall that other patches chose after the game's look ray.</summary>
    [HarmonyPatch(typeof(GoPointer), "DoRaycast")]
    internal static class WallTargetCheckPatch
    {
        private const float MaxLookDistance = 1.8f;

        /// <summary>Skips this patch, with a warning, when the game lacks the pointer fields it relies on.</summary>
        private static bool Prepare()
        {
            bool supported = BoatWalls.IsSupported
                && HasField("raycastRay", typeof(Ray))
                && HasField("hit", typeof(RaycastHit))
                && HasField("pointedAtButton", typeof(GoPointerButton))
                && HasField("currentLookDistance", typeof(float));
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the GoPointer look fields - the game may have updated. " +
                    "Other mods' look fixes may still reach items behind boat walls.");
            }

            return supported;
        }

        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("com.dizzy.sailwind.fixes", "com.dizzy.sailwind.firewoodbundle")]
        private static void Postfix(
            Ray ___raycastRay,
            RaycastHit ___hit,
            ref GoPointerButton ___pointedAtButton,
            ref float ___currentLookDistance)
        {
            try
            {
                ShipItem item = ___pointedAtButton as ShipItem;
                if (item == null || !FixGuard.IsOn(ModConfig.FixReachingThroughWalls)
                    || item == BoatWalls.ItemFrom(___hit.collider))
                    return;

                Vector3 point;
                RaycastHit itemHit;
                Collider collider = item.GetComponent<Collider>();
                if (collider != null && MovingBoatLook.Raycast(collider, ___raycastRay, MaxLookDistance, out itemHit))
                    point = itemHit.point;
                else if (___currentLookDistance > 0f)
                    point = ___raycastRay.origin + ___raycastRay.direction.normalized * ___currentLookDistance;
                else
                    return;

                RaycastHit wall;
                if (!BoatWalls.FindWall(___raycastRay.origin, point, item, out wall))
                    return;

                ___pointedAtButton.ForceUnlook();
                ___pointedAtButton = null;
                ___currentLookDistance = 0f;
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixReachingThroughWalls, ex);
            }
        }

        private static bool HasField(string name, Type type)
        {
            FieldInfo field = AccessTools.Field(typeof(GoPointer), name);
            return field != null && field.FieldType == type;
        }
    }
}
