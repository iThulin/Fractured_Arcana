# Session log 2026-12-27: combat, card and terrain fixes

Source: the codebase audit of 2026-12-27 (areas COMBAT-A, COMBAT-B, CARDS,
TERRAIN, SPEC-COMBAT). Branch `claude/project-thread-w09eph`, from
`combat/c3-posts` at 958e980. Compiled with `tools/build-check.sh`: exit code 0.
Run headless only. Nobody has played it with a mouse yet.

## Rulings by Magos this session

- "For 1 turn" on a status lasts through the target's next turn, for both sides.
- +1 Speed on gear is one more tile per move, not another action.
- Shield gained on your own turn lasts until your next turn starts.
- A card that promises something never built gets it built. Only unclear texts
  are reworded.
- Worldshaper and Cataclysm count the enemy's own tile plus the changed tiles
  that touch it.
- Hallowing an area makes one memorial for everything that counts or lists them,
  not one per tile. A card aimed at a single tile of the area can still use it,
  and a death there leaves its own memorial.

## Built

- **Combat**: status timing, shields, armor, taunts and summons follow their
  rules on both sides. The unit bar rebuilds once per frame. About 90 spirits
  dying together used to crash the game.
- **Cards**: every school's cards were compared with their text, at every
  upgrade tier, and the code or the data fixed.
- **Card checker** (`Scripts/Dev/CardVerifier.Tiers.cs`): it now builds both
  halves at every tier. It reports keys no effect reads, empty or repeated
  upgrade steps, a changed effect under unchanged text, and text numbers that
  do not match. On the card data as it was: 114 errors, 167 warnings. Now: 0
  errors, 8 warnings. Seven say a shared step changes nothing on this half. One
  is Unmoved, whose text says 10 armor for what the data stores as 6 and 4.
- **Terrain**: ground turned to an element is drawn. Raised and sunk ground
  carries its props, borders and units. Rubble keeps the plain move cost. The
  same expedition site keeps the same battlefield.
- **Stalled fights**: rain has the tide's two caps, and both now leave the
  sides a way to each other. An enemy whose only way on is burning waits one
  turn, then walks through.
- **Adepts** draft a card after a win like every school. Their doubled splinters
  are gone (docs/class_identity_adept_v1.md, section 3).

## Choices made where the text left room

- Enemies pay no mana, so "their spells cost N more" delays the spell N turns.
- Copied and free casts aim themselves. Time Lord picks its card itself.
- Convergence favours the half that costs more.
- Time Walk (bottom) and Gathering Hour (top) let you pick a centre within 6.
- Empty Chronomancer tiers, Elegy tier 3 and Unrest tier 3 got small upgrades.
- Temporal Sovereign's "cheaper freeze" costs 2 mana.
- Memorial Ground's discount became "gain 2 mana when you summon there".
- "Spend Grief" spends all of it. Protecting memorials gives 2 armor near the
  elder. Hallowed ground deals its 8 damage when it is consumed.
- Extra Enchanter pillars go to the closest open tiles. A linked network fires
  each glyph once. Rearm restores every glyph spent this fight.
- Three groves grant the Druid Legendaries. Class capstones stay held back by
  docs/class_capstones_v1.md.

## Audit findings that were not bugs

SPEC-COMBAT-04 is false: the second spell counter sits in a method nothing
calls. CARDS-16, CARDS-29 and the double damage in CARDS-17 were already fixed.

## Not done

- Cuts (COMBAT-A-20 and A-26, CARDS-19, 33 and 34) are left for the cut pass.
- The ground beyond the board's edge does not follow an edge tile that rises.
- A casting circle used up inside a Mana Vortex unmarks that tile.
- Etched runes have no marker you can see.

- The Necromancer redesign (13 cards, the tether). Magos said to build it now, as
  its own piece of work.
- The Adept off-school draft slot and the 10 Adept-only cards. Magos has these in
  process.

## Checks run

- Card checker: PASS. Schema: 0 violations (37 before).
- Every card at every tier cast against several kinds of target: no exception.
- Headless circuit: 12 of 12 won. All 8 schools with 2 shuffles: 16 of 16 won.
- Six expedition plans on the seeds that stalled: none reached the round limit.
  After PR 5 merged the plans met other fights, and one did: a village assault
  where reinforcements keep coming and the automatic player holds its ground
  instead of pushing on. Both sides still fight there, so it is not a stall.
- `tools/verify_content.py`: 0 errors. Glyph self-test: 0 failures.
- `--verify-saves`: passed.
- The build, card checker, circuit and schools were run again after merging
  PRs 3, 4, 5 and 6 into this branch, with the same results.

## To verify in the game

- Sand looks brighter: its lighting was upside down and the colours were tuned
  around that.
- Raise and lower ground beside trees, rocks and a unit.
- Stun and freeze from both sides, now that they last a whole turn.
- Shields through the enemy turn, and what armor and weapon upgrades add.
- A long Necromancer fight. Grief builds from deaths for the first time.

## Rulings needed

1. The Grief tier bonuses (Kindled, Burning, Flooding) are named and do nothing.
   What should each give? Magos is unsure. The redesign brings options.
2. Control and shields are stronger now. The balance pass has to be scheduled.
