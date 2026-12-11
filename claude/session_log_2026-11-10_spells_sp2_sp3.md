# Session log 2026-11-10: overworld spells SP2 and SP3 (the rewrite)

Applied to the Mac checkout over `923f96c` plus P4, P5, P5a, R1, R2, SP1 (all uncommitted).
Not compiled on Claude's side.

## Rulings (Magos, 13:06 to 13:22)

- Field spells beyond the castle's reach cost 1 more Essence.
- The castle must be within range of a warfront to siege there.
- The first rewrite (15 scouting variants) was rejected: "all of these spells are just
  scouting options". Accepted instead: seven kinds of edge (Know, Move, Patrols, Sites,
  Fight, Sustain, Deny), each school leaning on two or three, at most one cast scouting
  spell a school.

## SP2 (`Claude outputs/spells_sp1/apply_sp2.py`)

- `OverworldSpellManager.ReachSurcharge` (+1 when `ExpeditionManager.SpellBeyondCastleReach`),
  inside `CastCostOf`, shown by `GrimoirePanel`.
- `StrategicView.CommitWarfrontIntervention` refuses Seize unless
  `CastleReach.InReach` holds for the front. Defend and Aid are not gated.
- `ProvinceField.KindHidden`: both strategic map renderers draw a wild place of unknown
  kind grey.
- Not done: `CastleReach.Survey` still marks the places of the castle's province as found.
  With SP1 that shows where they are, not what they are.

## SP3 (`Claude outputs/spells_sp3/apply_sp3.py`)

Field runs only (`ExpeditionManager.SpellFieldRules`). Castle runs keep the old effects until
P7 removes them. `Dispatch` and `CollectValidTargets` try `DispatchField` and `FieldTarget`
first; `ApplyAttunement` returns early in the field.

| Spell | Effect in the field |
|---|---|
| wildsense | sites on forest and swamp known on arrival |
| beast_envoy | Tile, 6: nearest patrol follows the lure 6 steps (`PatrolToken.Lure`) |
| verdant_passage | data only: 12 tiles |
| arcane_literacy | sight radius 5 |
| scrying_lens | untargeted: every unknown site within 8 known |
| ley_tap | 2 steps (half a day) for 2 Essence |
| true_names | patrol word carries the realm and its plan |
| elemental_sense | `OverworldSpellEffects.ElementalWard`: no volcanic, snow or tundra damage |
| tremorsense | Tile, 6: `WorldPoi.GuardShaken`, the guard holds only its own tile |
| ember_ward | `ClearSkiesArmed`: next fight's weather is Clear |
| deathsight | sites on ruins known on arrival |
| speak_fallen | every unknown fight within 8 known |
| bone_scout | untargeted: `NextFightMult` 0.85, spent by the next fight |
| foreboding | hunting patrol shows steps left |
| retrace | undoes the last march (`NoteMarchStart`, `RetraceMarch`) |
| surveyors_eye | unknown site says fight or not |
| clockwork_skimmer | Tile, 6: takes a known stash or shrine from range |
| attuned_recall | party returns to the arrival tile, no days |
| wayfarers_beacon | Tile, 8: patrols will not raid the marked site this outing |
| purifying_rite | data only: 12 tiles |
| minor_working | option 2: one unknown site within 4 becomes known |

## Known limits

- Bone Scout's 15% only reaches fights drawn from the region pool. Archmage groups carry
  their own authored strength.
- Verdant Passage and Purifying Rite are "next 12 tiles", not "next march". Fords are not
  made free.
- Speak with the Fallen makes fights known. It does not show rosters.
- In a castle run the retargeted spells (Beast Envoy, Tremorsense, Wayfarer's Beacon,
  Bone Scout) may find no target. Castle sorties are due to be cut in P7.
- The castle's maneuvers (the strategic second use of eleven spells) were not touched.

## Next

Build and play. Then the castle's maneuvers and rival-facing spells as a second pass, the
field's P6 and P7, and R3 and R4.
