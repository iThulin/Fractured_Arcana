# Session log 2026-12-28: the Druid redesign

Spec: `docs/class_identity_druid_v1.md`. Section 7 is the as-built record.
Branch `claude/project-thread-0hdl74`, for `combat/c3-posts`.
Compiled with `tools/build-check.sh`: exit code 0. Run headless, and the tile marks
were looked at in still pictures. Nobody has played it with a mouse yet.

## Built

- **13 new cards** with upgrades: Witness the Land, Permitted to Close, Scent of
  Blood, Pack Tactics, Alpha's Call, Woad, Golden Sickle, Warband's Blessing,
  Ríastrad, Leaf-Fall, Samhain, Imbolc, The River Goes Where It Wants.
- **Six rewordings** from section 4, with the upgrades that repeated the old text.
- **Deadwood**, with a brown tile mark. All harvests take it.
- **Woad**, the **hunted mark**, the **Alpha**, free strikes and moves for wildlife,
  the Druid's own strike, and **Steer Growth** on the action bar.
- **Register notes** for the first Riot, the first Deadwood and the first Woad.
- **Test suite** `druid` in the headless player: one staged case and six ordinary
  fights.

## Already done before this session

- The 2026-12 audit said the Druid Legendaries could not be earned and that
  wildlife left no carcass. Current code does both.

## Not done

- Nettle Bed has its new effects but stays `wip`, as ruled, and has no upgrades.
- No balance pass. The headless player fights with the starter deck after its
  staged case, so it says nothing about how strong the new cards are.
- No new sounds or spell visuals.
- The new rules texts are at most 155 characters, the length measured to fit a card
  half for the Elementalist cards. The cards were not rendered to confirm it. Deadwood
  is explained by its Register note, not on the cards. The Wild Wakes at tier 4 is
  189 characters and was not touched.

## To verify in the game

- Read the cards at every tier in the library.
- Cast The River, press Steer Growth, choose a tile, end the turn and see the growth
  go there. Do it on a forest map too, where trees can cover the marks.
- Paint a companion and a Wolf with Woad. Check that the blue is visible but not garish.
- Cast Ríastrad and use the Strike button.
- Cast Pack Tactics and spend each beast's free move and strike.
- Make a Wolf the Alpha and move a Bear out of its range.

## Rulings needed

1. Do the upgrade steps suit you?
2. Should Nettle Bed be finished now that it has its new text?
3. Hexweed and Spores say "Poisoned for N turns", but poison lasts the whole fight and
   N is the max HP lost each turn. Fix the text, or make poison run out?
4. Should Ríastrad's armor leave when the fury ends?
5. Does Fire destroy growth? (Section 5 of the spec left it for when both schools are
   built.)
