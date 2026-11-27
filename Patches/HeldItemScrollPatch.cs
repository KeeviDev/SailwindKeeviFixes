using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KeeviFixes.Configuration;
using KeeviFixes.Runtime;

namespace KeeviFixes.Patches
{
    /// <summary>
    /// Routes the scroll input the pointer passes to its held item through <see cref="HeldItemScrollGate"/>.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    internal static class HeldItemScrollPatch
    {
        private static readonly MethodInfo VanillaScroll =
            AccessTools.Method(typeof(GameInput), nameof(GameInput.GetScrollAxis), Type.EmptyTypes);

        /// <summary>Skips this patch, with a warning, when the game lacks the scroll input.</summary>
        private static bool Prepare()
        {
            if (VanillaScroll == null)
            {
                Plugin.Log.LogWarning(
                    "Could not find the scroll input - the game may have updated. " +
                    "The item you hold may still turn when you scroll in a menu or the map view.");
            }

            return VanillaScroll != null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo replacement =
                AccessTools.Method(typeof(HeldItemScrollGate), nameof(HeldItemScrollGate.ReadScroll));
            var codes = new List<CodeInstruction>(instructions);
            int index = codes.FindIndex(code => code.Calls(VanillaScroll));
            if (index < 0)
            {
                Plugin.Log.LogError(
                    "Could not find the held item's scroll input in GoPointer.LateUpdate - the game may have updated. " +
                    "The item you hold may still turn when you scroll in a menu or the map view.");
                return codes;
            }

            CodeInstruction call = codes[index];
            var loadHolder = new CodeInstruction(OpCodes.Ldarg_0);
            loadHolder.labels.AddRange(call.labels);
            loadHolder.blocks.AddRange(call.blocks);
            call.labels.Clear();
            call.blocks.Clear();
            call.opcode = OpCodes.Call;
            call.operand = replacement;
            codes.Insert(index, loadHolder);
            return codes;
        }
    }
}
