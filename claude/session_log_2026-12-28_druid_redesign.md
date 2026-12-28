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
2. Is 3 max HP a turn the right strength for poison?

## Later the same day: rulings by Magos

- **Fire destroys living growth.** Built: at once, for any stage, from Fire and Magma.
  It used to burn at the next growth tick only.
- **Finish Nettle Bed.** Built, with upgrades. It can be drafted.
- **Poison lasts turns, not the rest of the fight.** Built for every source: 3 max HP a
  turn for the turns the card names. Hexweed, Spores, Leaf-Fall, Samhain, Deadwood and
  the Grave-Caller use it. This is the rework of Hexweed and Spores.
- **Ríastrad keeps its armor.** No change.

To verify in the game: light a Thicket with an Elementalist in the party and with an
enemy that throws fire, and hover a Fire tile to read the new line.
