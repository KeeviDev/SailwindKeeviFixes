using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KeeviFixes.Configuration;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Lets a click on a menu button drop the held item only when the button takes the item, while
    /// <see cref="ModConfig.FixDroppingInMenus"/> is on.
    /// </summary>
    [HarmonyPatch(typeof(MouseButtonPointer), "LateUpdate")]
    internal static class MenuClickDropPatch
    {
        private const string Part = "menu buttons";

        private static readonly MethodInfo VanillaItemClick =
            AccessTools.Method(typeof(GoPointerButton), nameof(GoPointerButton.OnItemClick));

        private static readonly MethodInfo VanillaDrop =
            AccessTools.Method(typeof(GoPointer), nameof(GoPointer.DropItem));

        /// <summary>Skips this patch, with a warning, when the game lacks the members it relies on.</summary>
        private static bool Prepare()
        {
            bool supported = VanillaItemClick != null && VanillaDrop != null;
            if (!supported)
            {
                Plugin.Log.LogWarning(
                    "Could not find the menu click members - the game may have updated. " +
                    "Clicking a button in a menu may still drop the item you hold.");
            }

            return supported;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions,
            ILGenerator generator)
        {
            var codes = new List<CodeInstruction>(instructions);
            int click = codes.FindIndex(code => code.Calls(VanillaItemClick));
            int drop = click < 0 ? -1 : codes.FindIndex(click, code => code.Calls(VanillaDrop));
            if (drop < 0 || codes[click + 1].opcode != OpCodes.Pop || drop + 1 >= codes.Count)
            {
                Plugin.Log.LogError(
                    "Could not find the held item drop in MouseButtonPointer.LateUpdate - the game may have " +
                    "updated. Clicking a button in a menu may still drop the item you hold.");
                return codes;
            }

            Label afterDrop = generator.DefineLabel();
            codes[drop + 1].labels.Add(afterDrop);
            CodeInstruction discard = codes[click + 1];
            discard.opcode = OpCodes.Call;
            discard.operand = AccessTools.Method(typeof(MenuClickDropPatch), nameof(DropsHeldItem));
            codes.Insert(click + 2, new CodeInstruction(OpCodes.Brfalse, afterDrop));
            return codes;
        }

        /// <summary>
        /// Returns whether a menu click drops the held item: when the clicked button took the item, as
        /// <paramref name="taken"/> tells, or always while the fix is off.
        /// </summary>
        private static bool DropsHeldItem(bool taken)
        {
            return taken || !FixGuard.IsOn(ModConfig.FixDroppingInMenus, Part);
        }
    }
}
