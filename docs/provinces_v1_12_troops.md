# Provinces 12: slice PV7, troops

Status: built 2026-11-05 on its defaults (PR86 to PR95) and applied at 18:11, uncommitted, on top of PV5. Built without a ruling pass or a gate, as Magos asked at 16:53. Section 12 of docs/provinces_v1.md set the direction (P5, P6, T1). Its gate, "one line in one siege, before six lines anywhere", is honoured on the battle side: the lines fight in one siege only, the castle defence. All six lines exist, because the army is mostly strategic data and the six differ in battle only by numbers and one rule each.

## 1. The case against, first

- **It reaches into the combat engine with no compiler on Claude's side.** The engine is about 61,000 lines, and the intent system alone is 3,100. The slice keeps to five one-line hooks in CombatManager.cs and one new partial, and reuses what the gate doors already prove: a team-0 unit no hand commands. A compile error here still blocks the whole game until it is fixed. Confidence it builds first time: moderate.
- **A line is one figure on the board, not a formation.** Six soldiers' worth of numbers in one token reads as a strong companion, not a regiment. It is the cheap, legible version (Into the Breach's units), and the first thing a playtest may reject.
- **Troops make the castle defence easier, and it was balanced without them.** Pikes beside the gangway top stand where the fight is. The cost side is real (supplies at raising and at every new moon, losses that persist), but whether it is enough is unknown until Gate PV7.
- **Upkeep comes out of the same treasury as the field postings.** An army can starve the postings, or the postings the army. That is a choice the player should face, but it is a new pressure on a resource the postings were tuned against.
- **Orders come late in the castle defence.** The wizard steps out of the waystone on round 3, and the Orders card goes to the first unit on the board with a deck. With a martial crew only, the card waits in the wizard's deck until then.
- **Six lines from a vocabulary of five intents may read alike.** Strike, Advance, Brace, Ward and Mend, with a doctrine each. The DLC lines need new verbs, not new numbers.

## 2. The six lines (PR86)

| Line | Raised from | Raise | Upkeep | HP | Armour | Damage | Reach | Move | With no enemy in reach | Doctrines (the first is the default) |
|---|---|---|---|---|---|---|---|---|---|---|
| Pikes | Lowland | 6 | 1 | 18 | 1 | 4 | 1 | 2 | Brace 2 | Hedgehog (a brace gives 2 more armour) or Push of Pike (2 more damage) |
| Longbows | Woodland | 8 | 2 | 12 | 0 | 4 | 3 | 2 | Brace 1 | Volley (reach 1 farther) or Bodkin (2 more damage) |
| Outriders | Lowland, Arid | 8 | 2 | 14 | 0 | 5 | 1 | 3 | Advance | Harriers (move 1 farther) or Lancers (2 more damage on an advance) |
| Hillguard | Highland, Mountain | 8 | 2 | 22 | 2 | 3 | 1 | 1 | Brace 3 | Shieldwall (a brace gives each ally beside it 1 armour) or Stonewall (4 more HP) |
| Sappers | Ruined, or any province holding a city | 10 | 2 | 14 | 1 | 4 | 1 | 2 | Mend 4 | Engineers (a mend restores 2 more) or Demolishers (2 more damage) |
| Ward-adepts | Arcane | 12 | 3 | 10 | 0 | 3 | 2 | 2 | Ward 3 | Wardens (2 more shield) or Battle-mages (reach 1 farther, 2 more damage) |

Raise and upkeep are in supplies (CycleState.Supplies, the treasury the field postings and the held provinces' yield share).

## 3. Raising, upkeep, ranks (PR87 to PR89)

- **Raising (PR87).** A line is raised from a province's card, in a province held for its benefits (held, or the Patron's estate) whose ground breeds it. The army keeps one line for each province held for its benefits, at most six; that cap gates raising only, so a line already raised stays when a province is lost. A raised line starts at strength 100, raw, in its first doctrine, and takes its province's name ("Pikes of Northeast Fields").
- **Upkeep (PR88).** At each new moon, after the held provinces' supplies come in, every line is paid its upkeep, oldest first. A paid line refits 20 strength (to 100 at most). An unpaid line loses 25, and at 0 it melts away.
- **Ranks (PR89, T1).** Battles fought and lived through, won or lost: Raw at 0, Blooded from 1, Veteran from 3, Elite from 6. Each rank adds 1 damage and 2 HP.
- **Doctrines (PR89, T1).** Two a line, chosen in the Army panel at any time; a change holds from the next battle. Free.

## 4. The army as data

`ArmyState` on CycleState.Army (additive; a save from before PV7 reads as no lines): `Lines` (oldest first) and `NextNumber`. Each `TroopLineState`: `Id` ("line:3", never reused in a cycle), `LineId` ("pikes"), `ProvinceId`, `Strength` (0 to 100), `Battles`, `Doctrine` (an index), `RaisedLunation`. Provinces by Id, per the stable-id rule. The army marches with the castle and dies with the timeline.

## 5. In battle: the garrison (PR90 to PR93)

- **One siege: the castle defence (PR90).** When the castle is assaulted (a kingdom's assault, the war at the camp of PV4, the Keeper's strike of PV6, or a patrol on an expedition), every line in the army stands garrison on the deck: melee lines on the free tiles nearest the gangway, ranged lines nearest the Heart, never on the gangway, the Heart or a station. Its HP is its strength's share of its full HP, rounded up. A line finds no room only if the deck is full.
- **What a line is on the board.** A team-0 unit no hand commands, built as a gate door is: not player-controlled, a structure to the controls (no deck, no selection, no move or strike the player can spend, not a survivor in the defeat scan), and found by the enemy as a door is. A click on it inspects it and never strikes it. It shows in the party bar like the other team-0 units.
- **Intents (PR91).** As the player's turn begins, each line plans and shows its intent above its head in the guild's blue, glyph and number, as an enemy shows its own: strike (a blow or a shot at the nearest enemy in reach, in sight for a shot), advance (a hop of up to its move toward the nearest enemy, then a strike), brace (armour until the guild's next turn), ward (shield on each ally beside it, through the enemy's turn), mend (the Heart, or a door, beside it). With no order: an enemy in reach is struck, except that Ward-adepts ward an ally beside them first and Sappers mend first; otherwise a line keeps its stance, and with nothing to ward or mend it braces 1. The lines act after the player's turn and the constructs, before the enemies. A strike goes to the nearest enemy in reach when it lands, so a mark the player killed is no blow wasted. A stunned, frozen or bound line does nothing.
- **Orders (PR92, P6).** One Orders card a fight goes on top of the commander's draw pile: the first unit on the board with a deck, or the wizard's while it is in the waystone. Top, Charge! (1 mana): every line advances on the nearest enemy and strikes, 1 more damage. Bottom, Hold Fast (1 mana): every line braces for 2 more armour and strikes an enemy in reach as well. An order replans every line at once and lapses when the lines have acted. The card is built from JSON by the card loader but never entered in the card database, so no draft, shop or deck offers it, and casting it counts toward no card's mastery.
- **After the fight (PR93).** Once, from the victory or the defeat: a line that lost no HP keeps its strength; otherwise its strength is its HP left as a share of its full HP, never more than before and at least 1; a line at 0 HP has fallen and is struck off; every line that lived counts the battle. The news goes to the frontier report. A debug fight or a simulated one leaves the army as it was.

## 6. What the player sees (PR94)

- **The province card** gains "The army": what the province's ground (and its city) raises, whether it is held, the army's size against its capacity and the treasury, and a Raise button for each line it can raise ("Raise Pikes (6 supplies, upkeep 1)"), greyed with the reason when it cannot.
- **An Army button** beside Maneuvers, for the castle on the world map ("Army (2 of 3)"). Its panel lists every line: name, strength, rank and battles, upkeep, its numbers at its strength, its doctrine to choose, and Disband.
- **The new moon's news:** the army paid, a line unpaid and its strength, a line melted away.
- **In battle:** the garrison line in the log, each line's intent above it and in one log line a turn, the Orders card, and the losses at the end.

## 7. As built

Applied through `Claude outputs/provinces_pv7/apply_provinces_pv7.py` (dry run, run, a second run refused; both em dash greps empty).

| New file | Blob | What it carries |
|---|---|---|
| Scripts/Data/SaveState/ArmyState.cs | af23769 | The army and its lines |
| Scripts/Systems/Strategic/TroopLines.cs | df6a17a | The six lines, their numbers, ranks and doctrines, the battle rule (pure) |
| Scripts/Systems/Strategic/ArmyMuster.cs | 238b666 | Raising, upkeep, the record of a battle, the debug muster |
| Scripts/Systems/Strategic/StrategicView.Army.cs | bc1a482 | The card's rows, the Army button and panel |
| Scripts/Systems/Combat/Core/CombatManager.Troops.cs | ef665a0 | The garrison, planning, acting, the Orders card, the record |
| Scripts/Cards/Effects/TroopEffects.cs | c50a674 | The Orders card's effect |
| Scripts/Systems/Verification/ProvinceSaveAssert.Army.cs | 93385eb | The asserts |

| Edited | Blobs | Change |
|---|---|---|
| CycleState.cs | f020340, 4465abd | `Army` |
| StrategicView.cs | 60d0296, 9980be6 | The Army button built and refreshed; the army's new moon after the Keeper's |
| StrategicView.ProvinceCard.cs | 9464e59, a289e6f | The army rows built and filled |
| CombatManager.cs | 8243a5f, f27052a | FieldGarrison after TranslocateWizardOut; PlanTroopIntents after ApplyArrivalShock; RunTroopPhase after the construct phase; RecordTroopsAfterFight in DeclareVictory and DeclareDefeat; a click never strikes a line |
| StrategicDebug.cs | fff5fc0, 0e3d8c9 | MusterArmy |
| DebugToolsPanel.cs | c0d3272, ad55319 | "Muster the Army" |
| ProvinceSaveAssert.cs | 25772f3, a2dc49c | AssertAll runs the PV7 asserts |

**Checks without a compiler:** the structural lexer and the scope checker pass all fourteen files; every new name was checked against the whole tree (no collision), and the partial classes' members against their other partials; every call into the engine was traced to its declaration (the gate doors' spawn, the constructs' phase, MoveToward, the intent label, the brace's armour that Unit.StartTurn takes down, the card loader's public build); the asserts' arithmetic was checked in Python.

**The asserts** (five lines): **Army fields** (round trip; legacy JSON reads no lines); **Army raising** (the west capital raises Pikes, Outriders and Sappers, Northeast Fields Pikes and Outriders, the Weald Longbows; nothing unheld; one line a held province; supplies paid; ids in order); **Army upkeep** (oldest first, refit, hunger, melting away, refit to full and no further); **Army lines** (numbers, doctrines, ranks, the battle rule, HP at strength, strength after); **Army battle** (a battle written back, the debug muster, the Orders card built outside the database, an order with no fight on).

## 8. Gate PV7 (whenever Magos tests)

1. Assert Round-Trips: the five Army lines PASS.
2. Hold a Lowland province (or use Muster the Army, under STRATEGIC MAP & COURT), open its card, raise Pikes. The Army button counts the line; its panel shows it and its doctrine.
3. Force Castle Assault and take the fight: the lines stand on the deck, show their intents in blue, and act after your turn. Play Charge! or Hold Fast and watch the labels change.
4. Back on the map: the news gives each line's strength, the fallen and the ranks; Owe +1 Lunation pays the upkeep.

By eye: one line in one siege first. If a pike line at the gangway reads as a companion rather than a regiment, or makes the castle defence trivial, say so before more lines go anywhere else.

## 9. Not in PV7 (PR95)

- **Sieges, assaults and fronts** (the supply-cache siege, the seat assault of a Seize, a front's battle), and the **deploy cards** that bring a line onto a field the party attacks (P6): PV7c. The castle defence garrisons its lines instead.
- More order cards (Volley, Fall Back, Breach) beside Charge! and Hold Fast.
- Recruitment's other gates (a building, a court's leave), troops on the strategic map as pieces of their own, and the DLC's lines and doctrines.
