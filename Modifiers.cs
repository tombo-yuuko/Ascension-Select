using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace AscensionSelect;

/// <summary>
/// A Custom Run modifier that switches on one ascension level. It has no behaviour of its own:
/// RunPatches adds its level to the run's AscensionManager, so the game applies it like normal ascension.
/// The game finds these classes itself (ModelDb scans mod assemblies), which gives them save and network IDs.
/// </summary>
public abstract class AscensionModifier : ModifierModel
{
    public abstract AscensionLevel Level { get; }

    // Reuse the game's own ascension text, so every language is covered.
    public override LocString Title => AscensionHelper.GetTitle((int)Level, GameMode.Standard);

    public override LocString Description => AscensionHelper.GetDescription((int)Level, GameMode.Standard);

    protected override string IconPath => "res://images/packed/common_ui/top_bar/top_bar_ascension.png";

    /// <summary>The canonical modifiers, in ascension order.</summary>
    public static IReadOnlyList<AscensionModifier> All => new AscensionModifier[]
    {
        ModelDb.Modifier<AscensionSelectSwarmingElites>(),
        ModelDb.Modifier<AscensionSelectWearyTraveler>(),
        ModelDb.Modifier<AscensionSelectPoverty>(),
        ModelDb.Modifier<AscensionSelectTightBelt>(),
        ModelDb.Modifier<AscensionSelectAscendersBane>(),
        ModelDb.Modifier<AscensionSelectInflation>(),
        ModelDb.Modifier<AscensionSelectScarcity>(),
        ModelDb.Modifier<AscensionSelectToughEnemies>(),
        ModelDb.Modifier<AscensionSelectDeadlyEnemies>(),
        ModelDb.Modifier<AscensionSelectDoubleBoss>(),
    };
}

// Class names become save/network IDs (e.g. ASCENSION_SELECT_DOUBLE_BOSS): never rename them.
public sealed class AscensionSelectSwarmingElites : AscensionModifier { public override AscensionLevel Level => AscensionLevel.SwarmingElites; }
public sealed class AscensionSelectWearyTraveler : AscensionModifier { public override AscensionLevel Level => AscensionLevel.WearyTraveler; }
public sealed class AscensionSelectPoverty : AscensionModifier { public override AscensionLevel Level => AscensionLevel.Poverty; }
public sealed class AscensionSelectTightBelt : AscensionModifier { public override AscensionLevel Level => AscensionLevel.TightBelt; }
public sealed class AscensionSelectAscendersBane : AscensionModifier { public override AscensionLevel Level => AscensionLevel.AscendersBane; }
public sealed class AscensionSelectInflation : AscensionModifier { public override AscensionLevel Level => AscensionLevel.Inflation; }
public sealed class AscensionSelectScarcity : AscensionModifier { public override AscensionLevel Level => AscensionLevel.Scarcity; }
public sealed class AscensionSelectToughEnemies : AscensionModifier { public override AscensionLevel Level => AscensionLevel.ToughEnemies; }
public sealed class AscensionSelectDeadlyEnemies : AscensionModifier { public override AscensionLevel Level => AscensionLevel.DeadlyEnemies; }
public sealed class AscensionSelectDoubleBoss : AscensionModifier { public override AscensionLevel Level => AscensionLevel.DoubleBoss; }
