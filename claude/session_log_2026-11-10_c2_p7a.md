# Session log 2026-11-10: Maneuvers panel C2 and removals Tier A

`8ce2fb1 [feat] Castle spells visual rework` holds C1 and C2 (confirmed working). Tier A is
applied over it and is uncommitted. Not compiled on Claude's side.

## C2: the Maneuvers panel (in `8ce2fb1`)

Magos: the dialog asked for a province by name and hid the map. Now a docked panel
(`StrategicView.Bastion.ShowManeuvers`, `CloseManeuvers`, `_maneuverPick`). The aimed province
is lit, the others in reach lit faintly, the rest dimmed, with a line from the castle
(`WorldAtlas3D.SetAim`, `ClearAim`, `ApplyAimOverlay`). A click on a lit province aims there.

## Rulings (Magos, 14:54 and 15:46)

- PR1: Tier A now. PR2: the opening's step becomes "Take the field". PR3: the rival verbs
  come before Tier D.
- The stretch of the opening that taught the overworld needs a new tutorial: the strategic
  map, play in the open world, the courts, the castle and field parties, overworld spells,
  the campus. To be drafted as an outline first. This replaces Tier B.
- Leaving the field from anywhere in the province is an exit, not an emergency. The
  emergency extraction was meant for escaping an imminently dangerous place by teleport.
  Keep or remove was left open. Built: kept, for one case (a hunt close by).

## Tier A (`Claude outputs/field_p7a/apply_p7a.py`, `_p7a2.py`, `_p7a3.py`)

- A field run always opens in 3D. The 2D button is hidden and M does nothing.
- The left panel, the damage notices and the march's notices speak of the party, days and
  health on a field run.
- "Elsewhere" names the castle's province. `DebugResolveFromCamp` is removed.
- The 3D readout flips to stay on screen and puts each sentence on its own line.
- Ruling RA3 enforced: `OverworldFactionManager.HuntsParty`, `PatrolToken.HuntsParty`. A
  realm's patrols hunt the party only when its court is Hostile (posture Hunter). Land no
  realm rules is raider ground and its patrols hunt. Others never commit and never capture.
- `ExpeditionManager.CanLeaveFreely`: a field party leaves at no cost from anywhere unless a
  hunting patrol is within 4 tiles (`OverworldFactionManager.HunterNear`). Button: "Leave the
  Field" or "Emergency Escape". Running out of days uses the same test.
- Top bar: `HudManager.TryCentreGap` and `StrategicView.FitTimeBar`. The strategic map's
  clock sits in the room between the readouts and the buttons. Short of room, the year line
  hides, then the date is cut short with its full text on hover.

## Next

1. Rival verbs R3. 2. The tutorial outline. 3. Tiers C and D.
