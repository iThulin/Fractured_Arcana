using Godot;

// ============================================================
// StrategicView.Notices.cs  (partial of StrategicView)
//
// Purpose:        Section 7j of the provinces spec
//                 (docs/provinces_v1_7j_test_fixes.md): the notices and
//                 the hint line, from the first play of the provinces
//                 build-out.
//                 The dialogs' colours are the whole game's now
//                 (DialogFit and ProjectThemeInstaller).
//                 A notice wraps its text at a fixed width, so a long one
//                 no longer stretches the dialog past the screen's edges.
//                 Arming March, or a party's move, no longer opens a notice
//                 at all: the rules go to the hint line at the foot of the
//                 screen while the mode is armed, and the map stays clear.
// Layer:          UI (strategic view)
// Collaborators:  StrategicView.cs (ShowStrategicNotice wraps at NoticeTextWidth; RefreshHint
//                 reads MarchHintLine and PartyMoveHintLine;
//                 OnMarchModeToggled calls RefreshHint), DialogFit, UITheme
// See:            docs/provinces_v1_7j_test_fixes.md
// ============================================================

public partial class StrategicView
{
    /// <summary>The width a notice's text wraps at.</summary>
    private const float NoticeTextWidth = 460f;

    /// <summary>The hint line's separator, as the line's other entries have it.</summary>
    private const string HintSeparator = "  \u00B7  ";

    // ── The hint line while a move is armed ──────────────────────────────

    /// <summary>The hint line while March is armed for the castle: the march's rules in one
    /// line, short enough to sit between the corner cards, and how to stand down. The fuel is
    /// on the castle's card, and what is armed is on the confirm.</summary>
    private static string MarchHintLine(CycleState cycle)
    {
        string rules = cycle == null || CastleHops.CastleProvince(cycle) < 0
            ? $"{CastleMarch.FuelPerTile} fuel a tile"
            : $"{CastleHops.HopBase} fuel a hop, more for rough ground, fords and ridges"
              + HintSeparator + "the readout gives each province's cost";
        return "March: click charted ground" + HintSeparator + rules
               + HintSeparator + "press March castle to stand down.";
    }

    /// <summary>The hint line while a party's move is armed.</summary>
    private static string PartyMoveHintLine()
        => "Move: click any land" + HintSeparator
           + $"{FieldMarch.OpenDays} to {FieldMarch.MountainDays} days a tile by terrain, {CastleReach.RoadDaysPerTile} within the castle's reach"
           + HintSeparator + "click the castle, its forward camp or a waystone to step through"
           + HintSeparator + "press Move party to stand down.";
}
