# Session log, 2027-01-02: thirteen small fixes from the audit recheck

Asked by Magos: "go ahead and work on the small fixes you mentioned". Branch
`claude/project-thread-q3kn0e`, on top of `combat/c3-posts` at dbd0a40. Compiled (build gate 0)
and run headless. Not played by hand.

## Built

1. Shard descent (ARCH-07). A party setting out no longer resets the descent of another party that
   is still out. `ShardZone.DescentPartyId` (one new field, no new struct) says whose descent it is.
   A different party that enters the same gate begins at the outer wards.
2. Odile Vantrec (CAMPUS-61). `qe_siege_fell` is raised when a realm takes a province from another
   realm, so Odile Vantrec can reach the hiring halls. The unlock text says so. Nine unused event
   names and the unused `PushToasts` are gone from `QuestEvents`.
3. A companion who left the guild can no longer turn up as a rescue (NEW-EXPED-1).
4. Political favors (NEGOT-33). In the petition dialog a willing Chancellor is listed twice: for a
   Passage favor, or for a Political one. Same price and gates. At a city gate it is an envoy
   posting of its own, "Petition for a Charter". Mission id `petition_charter`.
5. Loyal and Curious companions bring their parley card (NEGOT-40). The table named two traits that
   no companion has.
6. Courtier envoys (NEGOT-39) cost a third and go a moon faster from the council screen too. The
   price, the length and the Master's contact now live in `CouncilMissions`, for both ways of
   sending an envoy.
7. Frontier Wilds (STRAT-SIM-15) takes part in the region match, as cold, wet, high ground.
   Measured on 80 new worlds: it is in 41. Before: in none. Worlds already made do not change.
8. Field Supplies (COMBAT-B-43) stand in six battlefields, 6 times in 10: courtyard, causeway, ford,
   warren, terraces and overgrown ruins. Checked on 72 generated maps: every one asked for had a free
   tile.
9. A realm taking back its own supply cache no longer shows as fortifying against itself
   (STRAT-SIM-10).
10. An archmage's first anniversary gift is announced in the map news (CAMPUS-21).
11. Building effects (CAMPUS-15, CAMPUS-26). The build list shows what the first tier does. A
    building's card shows what its tier does, and what blighted ground changes. The texts of the
    Grand Hall, the Courier Station and the Library now name the effects they left out.
12. Embassy (CAMPUS-31). Its text says you meet the archmages there, and that button reads "Meet the
    archmage". "Seek audience" is now only the field table.
13. Greyed buttons (UI-50, COMBAT-A-50) say why in visible text: market Buy, deck disenchant and
    transmute, the unit action bar, the stance row, Respond. End Turn is off while you cannot act
    and says "Turn ending", "Enemy turn", "Time is stopped" or "Fight over". Dropping a card during
    deployment now says why nothing happens. The top bar already showed its reasons.

## Checks run

Build gate; `--verify-saves` (with new checks for petitions, Courtier prices and the descent
fields), `--verify-cards`, `--verify-maps`, `--verify-cipher`, `--verify-enemy-field`,
`--verify-moments`, campus walks `first` and `seats`, `verify_finale.py`, `verify_content.py`,
`verify_negotiations.py`, and the playtest suites circuit (12 of 12), regional (22 of 22) and
expedition (3 of 3), all completed without errors. Campaign: 4 of 4 completed without errors, but
case 4 (seed 11, Miro Fletch) now loses its first fight at the ford and its timeline, where it used to
finish. Cause: the supplies at the ford draw one more random number, which moves what is placed after
them. Checked on 52 paired fights on the ford at difficulty 1.5: 17 wins with the supplies, 17 with
only the extra draw, 21 of 53 without either. The supplies themselves change nothing for the headless
player, which never opens them. The gap of 4 wins is within chance.

## To verify in the game

- Two parties out at once, one of them part way down a shard vault: the other sets out, and the
  first keeps its progress.
- The petition dialog with a willing Chancellor: both favors listed, the right one in the ledger.
- A fight: the reasons under the action bar and beside the stances, and End Turn through an enemy
  turn and back.
- A building's card with long text on a small window.

## Rulings needed

- Three other regions almost never appear. Obsidian Waste, Jade Coast and Verdant Deep were each in
  1 of 120 worlds, because a region that asks for a dominant terrain is scored about a whole point
  worse than one that does not. Scoring each region against its own average brings them into most
  worlds, but takes Ashfeld Crossing out of nearly all of them. Left alone: it reshapes every new world.
- Choices made here, all easy to change: Odile Vantrec unlocks when a province falls to another
  realm, not a whole realm; Frontier Wilds in about half of new worlds; Field Supplies 6 times in 10.
