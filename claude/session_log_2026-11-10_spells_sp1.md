# Session log 2026-11-10: overworld spells, direction and SP1

R2 confirmed working by Magos. SP1 applied to the Mac checkout by
`Claude outputs/spells_sp1/apply_sp1.py`, over `923f96c` plus P4, P5, P5a, R1, R2
(uncommitted). Not compiled on Claude's side.

## Direction (Magos, 12:53 and 12:59)

Overworld spells take the information load off the castle's movement. Most of the 36 spells
need changing anyway. The castle is the show of force:

1. the focal point spells are cast from, in the field and on the strategic map;
2. a place the party deploys to freely by teleport, to push a claim;
3. the main siege equipment the army has;
4. passive influence in its province and the ones around it.

Already built: 1 on the strategic map (`CastleManeuvers`, 11 spells with a second use at the
castle and the font's own Essence), 2 (`FieldMarch.Teleport` to the parked castle is free;
`CastleReach` roads at a day a tile), 4 (`ProvinceInfluence` drift, castle here or beside).
Not verified: 3 as an attack role. Not built: 1 in the field.

Correction: Claude told Magos nothing let him choose an outing's province. Marching the
castle and teleporting the party to it does. The separate reach picker is dropped.

## Spell audit (36 spells, `Data/OverworldSpells`)

- Dead, chart tiles or thin fog (11): wildsense, beast_envoy, scrying_lens, elemental_sense,
  tremorsense, deathsight, bone_scout, clockwork_skimmer, surveyors_eye, attuned_recall,
  wayfarers_beacon.
- Redundant, shown free now (4): foreboding, true_names, arcane_literacy, speak_fallen.
- Priced per step (5): verdant_passage, ley_tap, retrace, ember_ward, purifying_rite.
- Still good (16): identify, thornwall, veil, parley_compulsion, beguile, stasis_snare,
  fulminant_charge, force_path, mending_cant, campward, deploy_waystation, pallid_bargain,
  emulate, versatility, minor_working, auspice.

## Rulings

- SP1 (default, not contested): sites are unknown on arrival until seen within 3 tiles or
  revealed by a spell.
- SP2: scrying from the strategic map. The maneuvers already do this from the castle.
- SP3: the castle's force is the four roles above.

## SP1, built

`ExpeditionManager`: `SiteKnownWorld`, `SiteKnownLocal`, `KnowSitesNear` (radius 3, sets
`WorldPoi.Known`), called at deploy and after every step. Guards, outposts, settlements,
seats and supply caches are always known. An unknown site's tooltip reads "Unknown site. Come
within 3 tiles to see what it is." and shows no card. `ExpeditionWindow3D.SiteHidden` draws
it grey. Field runs only, never in the interval.

## Next

1. Remove the castle's free sighting of sites (`CastleReach.Survey`), keep its charting.
2. Rewrite the 15 dead and redundant spells onto revealing sites, rosters, guards and plans.
3. Convert the 5 per-step spells to days or one march.
4. Spells in the field cast at full strength only within the castle's reach.
5. Check the castle's siege role in an attack.
