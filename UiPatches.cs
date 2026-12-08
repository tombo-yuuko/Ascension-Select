using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace AscensionSelect;

/// <summary>Adds one tickbox per ascension level to the bottom of the Custom Run modifier list.</summary>
[HarmonyPatch(typeof(NCustomRunModifiersList), "GetAllModifiers")]
internal static class AppendAscensionTickboxes
{
    private static IEnumerable<ModifierModel> Postfix(IEnumerable<ModifierModel> __result)
    {
        foreach (ModifierModel modifier in __result)
        {
            yield return modifier;
        }
        foreach (AscensionModifier modifier in AscensionModifier.All)
        {
            yield return modifier.ToMutable();
        }
    }
}

/// <summary>Labels the tickbox "Ascension 10 - Double Boss: ..." in red, like the game's bad modifiers.</summary>
[HarmonyPatch(typeof(NRunModifierTickbox), nameof(NRunModifierTickbox._Ready))]
internal static class LabelAscensionTickbox
{
    private static void Postfix(NRunModifierTickbox __instance)
    {
        if (__instance.Modifier is not AscensionModifier modifier)
        {
            return;
        }

        LocString header = new("ascension", "PORTRAIT_ASCENSION_HEADER");
        header.Add("ascension", (int)modifier.Level);

        LocString label = new("main_menu_ui", "CUSTOM_RUN_SCREEN.MODIFIER_LABEL");
        label.Add("color", "red");
        label.Add("modifier_title", header.GetFormattedText() + " - " + modifier.Title.GetFormattedText());
        label.Add("modifier_description", modifier.Description.GetFormattedText());

        Traverse.Create(__instance).Field("_label").GetValue<MegaRichTextLabel>().Text = label.GetFormattedText();
    }
}

/// <summary>
/// Keeps the ascension tickboxes in step with the ascension selector. Levels the selector already includes are
/// shown ticked and greyed out, and left out of the lobby's modifier list. What the player had ticked comes back
/// when the selector goes down again. In Dread (always A10) the tickboxes are hidden.
/// </summary>
internal static class AscensionTickboxes
{
    private sealed class State
    {
        public HashSet<AscensionLevel> Covered = new();
        public bool Hidden;
        public readonly Dictionary<NRunModifierTickbox, bool> PlayerTicked = new();
    }

    private static readonly ConditionalWeakTable<NCustomRunModifiersList, State> States = new();

    private static State For(NCustomRunModifiersList list) => States.GetValue(list, _ => new State());

    private static IEnumerable<NRunModifierTickbox> Tickboxes(NCustomRunModifiersList list) =>
        Traverse.Create(list).Field("_modifierTickboxes").GetValue<List<NRunModifierTickbox>>()
            .Where(t => t.Modifier is AscensionModifier);

    /// <summary>The ascension and game mode of the screen holding this list, or null before its lobby exists.</summary>
    private static (int ascension, GameMode mode)? Context(NCustomRunModifiersList list)
    {
        for (Node? node = list.GetParent(); node != null; node = node.GetParent())
        {
            if (node is NCustomRunScreen screen)
            {
                StartRunLobby? lobby = screen.Lobby;
                return lobby == null ? null : (lobby.Ascension, lobby.GameMode);
            }
            if (node is NCustomRunLoadScreen loadScreen)
            {
                LoadRunLobby? lobby = Traverse.Create(loadScreen).Field("_lobby").GetValue<LoadRunLobby>();
                return lobby?.Run == null ? null : (lobby.Run.Ascension, lobby.Run.GameMode);
            }
        }
        return null;
    }

    private static HashSet<AscensionLevel> CoveredBy(int ascension, GameMode mode)
    {
        if (mode == GameMode.Dread)
        {
            return AscensionModifier.All.Select(m => m.Level).ToHashSet();
        }
        HashSet<AscensionLevel> covered = new();
        int top = System.Math.Clamp(ascension, 0, AscensionManager.GetMaxAllowed(mode));
        for (int i = 1; i <= top; i++)
        {
            covered.Add(mode == GameMode.Blitz ? AscensionHelper.GetLevelForBlitz(i) : (AscensionLevel)i);
        }
        return covered;
    }

    /// <param name="list">The modifier list.</param>
    /// <param name="ticksAreFresh">
    /// True when the game has just set every tick itself (Randomize, or a sync from the host or a save), so those
    /// ticks replace what the player had. Otherwise only the tickboxes the player can currently use are read.
    /// </param>
    public static void Refresh(NCustomRunModifiersList list, bool ticksAreFresh)
    {
        if (Context(list) is not var (ascension, mode))
        {
            return;
        }

        State state = For(list);
        HashSet<AscensionLevel> covered = CoveredBy(ascension, mode);
        bool hidden = mode == GameMode.Dread;
        MultiplayerUiMode uiMode = Traverse.Create(list).Field("_mode").GetValue<MultiplayerUiMode>();
        bool canEdit = uiMode is MultiplayerUiMode.Singleplayer or MultiplayerUiMode.Host;

        foreach (NRunModifierTickbox tickbox in Tickboxes(list))
        {
            AscensionLevel level = ((AscensionModifier)tickbox.Modifier!).Level;
            if (ticksAreFresh || !state.Covered.Contains(level))
            {
                state.PlayerTicked[tickbox] = tickbox.IsTicked;
            }

            tickbox.Visible = !hidden;
            if (covered.Contains(level))
            {
                tickbox.IsTicked = true;
                if (tickbox.IsEnabled)
                {
                    tickbox.Disable();
                }
            }
            else
            {
                tickbox.IsTicked = state.PlayerTicked.GetValueOrDefault(tickbox);
                if (canEdit && !tickbox.IsEnabled)
                {
                    tickbox.Enable();
                }
            }
        }

        bool changed = !covered.SetEquals(state.Covered);
        state.Covered = covered;
        state.Hidden = hidden;

        // Tell the lobby (and so the other players) about the new effective list.
        if (changed && canEdit)
        {
            list.EmitSignal(NCustomRunModifiersList.SignalName.ModifiersChanged);
        }
    }

    /// <summary>True if this modifier is an ascension level the selector already includes.</summary>
    public static bool IsCovered(NCustomRunModifiersList list, ModifierModel modifier) =>
        modifier is AscensionModifier a && States.TryGetValue(list, out State? state) &&
        (state.Hidden || state.Covered.Contains(a.Level));

    public static void RefreshScreen(NCustomRunScreen screen) =>
        Refresh(Traverse.Create(screen).Field("_modifiersList").GetValue<NCustomRunModifiersList>(), ticksAreFresh: false);
}

[HarmonyPatch(typeof(NCustomRunScreen), "OnAscensionPanelLevelChanged")]
internal static class RefreshOnAscensionChange
{
    private static void Postfix(NCustomRunScreen __instance) => AscensionTickboxes.RefreshScreen(__instance);
}

[HarmonyPatch(typeof(NCustomRunScreen), nameof(NCustomRunScreen.GameModeChanged))]
internal static class RefreshOnGameModeChange
{
    private static void Postfix(NCustomRunScreen __instance) => AscensionTickboxes.RefreshScreen(__instance);
}

[HarmonyPatch(typeof(NCustomRunScreen), "OnGameModeDropdownChanged")]
internal static class RefreshOnGameModeDropdown
{
    private static void Postfix(NCustomRunScreen __instance) => AscensionTickboxes.RefreshScreen(__instance);
}

/// <summary>Client and load screens: the host's list (or the save's) has just set every tick.</summary>
[HarmonyPatch(typeof(NCustomRunModifiersList), nameof(NCustomRunModifiersList.SyncModifierList))]
internal static class RefreshAfterSync
{
    private static void Postfix(NCustomRunModifiersList __instance) => AscensionTickboxes.Refresh(__instance, ticksAreFresh: true);
}

/// <summary>Randomize: it never picks ascension levels, and clears them like every other modifier.</summary>
[HarmonyPatch(typeof(NCustomRunModifiersList), nameof(NCustomRunModifiersList.SetTickedModifiers))]
internal static class RefreshAfterRandomize
{
    private static void Postfix(NCustomRunModifiersList __instance) => AscensionTickboxes.Refresh(__instance, ticksAreFresh: true);
}

/// <summary>Levels the selector already includes aren't sent to the lobby, so they don't show twice in the run.</summary>
[HarmonyPatch(typeof(NCustomRunModifiersList), nameof(NCustomRunModifiersList.GetModifiersTickedOn))]
internal static class LeaveOutCoveredLevels
{
    private static void Postfix(NCustomRunModifiersList __instance, List<ModifierModel> __result) =>
        __result.RemoveAll(m => AscensionTickboxes.IsCovered(__instance, m));
}
