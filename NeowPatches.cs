using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;

namespace AscensionSelect;

/// <summary>
/// Neow offers the normal blessings only when a run has no modifiers; otherwise it offers just the modifiers' own
/// Neow options. Ascension modifiers have none, so on their own they left Neow with nothing to offer. This makes
/// Neow leave them out of its count, so a run with only ascension ticks gets the normal blessings, exactly like the
/// same levels set on the ascension selector. Runs that also have the game's own modifiers behave as before.
/// </summary>
[HarmonyPatch]
internal static class NeowIgnoresAscensionModifiers
{
    private static readonly MethodInfo CountGetter =
        AccessTools.PropertyGetter(typeof(IReadOnlyCollection<ModifierModel>), nameof(IReadOnlyCollection<ModifierModel>.Count));

    private static readonly MethodInfo CountForNeow =
        AccessTools.Method(typeof(NeowIgnoresAscensionModifiers), nameof(CountWithoutAscensions));

    // Both places Neow reads the run's modifier count: the options, and the opening text that goes with them.
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Neow), "GenerateInitialOptions");
        yield return AccessTools.PropertyGetter(typeof(Neow), nameof(Neow.InitialDescription));
    }

    private static int CountWithoutAscensions(IReadOnlyCollection<ModifierModel> modifiers) =>
        modifiers.Count(m => m is not AscensionModifier);

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        int replaced = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(CountGetter))
            {
                // Same stack shape: takes the modifier list, returns an int.
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call, CountForNeow)
                {
                    labels = instruction.labels,
                    blocks = instruction.blocks,
                };
                replaced++;
            }
            else
            {
                yield return instruction;
            }
        }

        if (replaced != 1)
        {
            Log.Warn($"[{ModEntry.Id}] Expected 1 modifier count in Neow.{original.Name}, found {replaced}. A game update may have changed Neow.");
        }
    }
}
