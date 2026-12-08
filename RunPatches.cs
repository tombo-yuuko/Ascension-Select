using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;

namespace AscensionSelect;

/// <summary>
/// RunManager builds the run's AscensionManager from the ascension number in InitializeShared, for new and
/// loaded runs alike. Every ascension check in the game reads that list, so adding the ticked levels here makes
/// them behave exactly like normal ascension. It's a list check, so a level already covered isn't applied twice.
/// </summary>
[HarmonyPatch(typeof(RunManager), "InitializeShared")]
internal static class AddTickedAscensionsToRun
{
    private static readonly AccessTools.FieldRef<AscensionManager, List<AscensionLevel>> Ascensions =
        AccessTools.FieldRefAccess<AscensionManager, List<AscensionLevel>>("_ascensions");

    private static void Postfix(RunManager __instance)
    {
        RunState? state = Traverse.Create(__instance).Property("State").GetValue<RunState>();
        if (state == null || __instance.AscensionManager == null)
        {
            return;
        }

        List<AscensionLevel> levels = Ascensions(__instance.AscensionManager);
        List<AscensionLevel> added = new();
        foreach (AscensionModifier modifier in state.Modifiers.OfType<AscensionModifier>())
        {
            if (!levels.Contains(modifier.Level))
            {
                levels.Add(modifier.Level);
                added.Add(modifier.Level);
            }
        }

        if (added.Count > 0)
        {
            Log.Info($"[{ModEntry.Id}] Ascension {state.AscensionLevel} plus ticked levels: {string.Join(", ", added)}");
        }
    }
}
