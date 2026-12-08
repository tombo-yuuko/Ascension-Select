using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace AscensionSelect;

[ModInitializer(nameof(Init))]
public static class ModEntry
{
    public const string Id = "AscensionSelect";

    public static void Init()
    {
        new Harmony(Id).PatchAll(typeof(ModEntry).Assembly);
        Log.Info($"[{Id}] Loaded.");
    }
}
