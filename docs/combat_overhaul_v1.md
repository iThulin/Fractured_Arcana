# Combat overhaul v1: engagements, missions and ground (proposed 2026-11-22)

Status: proposal. No code is changed by it. Rulings needed are in section 11.

**Asked (Magos):** fights should be more interesting and should not all become a death match. More ways a given encounter must be played. Map generation is primitive: maps should be more diverse, feel different by biome, and be more interactable. Combat is the main function of the game, but winning runs should need exploration and diplomacy.

**Grounding and its limit.** Written from the project docs (battlefield tactics, battlefield variety and its addenda, combat objectives, tile interaction, province field, rival archmages, shard descents, the 11-09 audit). `Scripts/` is not synced to the project and no checkout was linked, so nothing here was checked against live code. Every "exists" below means "a spec or session log says it was built". Re-verify against live files before any stage is specced.

---

## 0. The case against, first

1. **You ruled this already.** On 2026-09-15 map sameness was ruled a reachability problem, not a content shortage, and new content kinds were to wait until the existing ones were in rotation. The rotation, deployments, objective pools, rolled pressure and mid-fight objective change were then built. If they have not been played across twenty or so real fights since, a new overhaul repeats the pattern the 11-09 audit named: a redesign laid over the last one before the last one was judged.
2. **Combat is the one finished layer.** The audit calls it the most finished and the only played part (62,400 lines). The strategic layer has never been played end to end. An overhaul here spends effort on the strongest part.
3. **Content, not systems, is the bottleneck.** Every new objective kind needs maps that support it, enemies that contest it and cards that are good at it.

Answer: all three are right about the engine and wrong about the encounter layer. The September diagnosis fixed where you fight. It did not change what winning is. So this proposal leaves `CombatManager`'s rules engine, cards, intents and tile physics alone and rebuilds only the layer that decides why a fight exists, what ends it and what it leaves behind. Confidence that this is the right cut: moderate-high. Confidence in the diagnosis below: high for D1 to D3, moderate for D4 and D5 (they need live code and play to confirm).

## 1. What already exists (more than "a couple")

| Thing | Count | Source |
|---|---|---|
| Battlefields | 24 (10 archetypes, 14 biome recipes), 8 skin families | battlefield_variety v1, v1.2 |
| Deployments | line, hold, pincer, surround and per-archetype thesis variants, on 6 axes | variety v1 section 3 |
| Objectives | annihilate, survive, protect, hold_zone, plus mid-fight change | combat_objectives v1, variety v1.2 |
| Pressure | waves, edge arrivals, levers (hold, delay, pull) | variety v1.1 |
| Map objects | 6 (pillar, crystal, brazier, boulder, ward stone, cask) | tactics E3 |
| Map events | about 17 kinds (hazard ring, collapse, raise, lower, weather, flood, fog, walls, shift) | map schema |
| Tile physics | fire sears, frost slides, storm conducts, stone anchors, collisions, falls, line of sight, cover | tile_interaction, tactics E1 |

If this reads as "a couple of maps and a couple of victory conditions" in play, the variety is not being felt. Section 2 says why.

## 2. Diagnosis

**D1. Every objective is won by killing.** `combat_objectives_spec_v1` ruling 4: all enemies dead with no waves pending is Victory on every kind. `protect` with no round count has no other win at all. The four kinds are all "stand here and outlast". There is no objective won by doing something else while the enemy lives. Killing everything is always legal and almost always best, so every fight converges on it.

**D2. The default roll is mostly annihilate.** Global weights: skirmish 8 of 10 annihilate, battle 5 of 10, ambush 3 of 6, siege 4 of 9.

**D3. Objectives are rolled, not caused.** The roll (September) predates the field (November). The field now gives every fight a reason: a guard on a ford, a patrol hunting you, a raid, a front. None of that reaches the fight. And the fight reports back one bool (`EncounterRouter.OnCombatFinished(bool)` is "objective-blind"). Combat cannot interface with exploration and diplomacy through a one-bit channel.

**D4. Enemies want nothing but your hit points.** "Enemy-side objectives" were ruled out of scope ("nothing needs it"). No enemy flees, yields, carries anything off or finishes anything. A fight therefore ends at the last body. (Moderate confidence: based on specs and the enemy identity census, not live code.)

**D5. Biomes are palettes by ruling, on a board with no room.** `combat_environments` 4a: new tile types only when mechanics differ, visuals from palettes. Skins override obstacles, light and ground only. So biomes look different and play the same, by design. Boards are hex radius 5 (91 tiles), 10x8 or 11x9, with 6 to 8 tiles between the sides. Both forces are in contact by round two, and there is nowhere to put an objective that is not also where the enemy is.

## 3. Thesis

A fight is an **engagement**: it has a cause in the world, the cause sets what each side is trying to do, the ground is the place the cause happened, and the result is a record the world reads. Killing is one way to finish, and rarely the cheapest.

Four parts: missions (section 5), an enemy that wants something and can break (6), an outcome record (7), ground that plays differently (8). The engagement (4) binds them.

## 4. The engagement

### 4.1 Cause picks mission

Replaces the tier roll for every fight that starts in the field or on the strategic map. The roll stays as the fallback for fights with no cause.

| Cause | Default mission | Other approaches offered | Enemy goal | What the result changes |
|---|---|---|---|---|
| Guard on a ford, bridge, pass or gate | Take the crossing | Slip past; Parley (court has contact, not Hostile); castle spell | Hold | Guard gone, or still standing behind you; realm standing |
| Patrol that caught you | Get clear, or break them | none: they chose | Kill, led by a captain | The hunt ends or continues |
| Patrol you baited | Break them | you pick the deployment | Escape | Patrol removed; captives |
| Raid on a site | Stop the carriers, or protect the site | none | Carry off, or raze | Site kept or lost; its owner's standing |
| Guarded cache, vault, harvest | Seize and leave | Fight for all of it | Hold, signal for help | Share of loot; alarm in the province |
| Stronghold, landmark, seat | Assault: break the gate or wards, then hold | none | Hold, ritual | Landmark opened; influence |
| Front in a contested province | Take ground or hold the line | none | Take the same ground | Advance swing sized by margin |
| Court errand: envoy, defector, prisoner | Escort, or capture | none | Kill the ward, or escape | Standing; a captive |
| Shard descent | The shard's signature rule | none | per shard | shard_descents_v1 |

### 4.2 Approaches

A Sighted or Known site shows two or three approaches on its card (F4 already promises "everything that matters before you commit"). Each approach is a mission plus its price. A guard at a ford: **Force it** (take the crossing; guard removed; spoils; that realm likes you less), **Slip past** (reach the far bank; no spoils; the guard still stands on your way home), **Parley**, or a castle spell. Ambushes and hunts offer no choice. This is where "how the player must play this encounter" comes from: sometimes dictated, sometimes chosen, never random.

Rule: no site may offer only approaches a deck cannot attempt. Every guard that cannot be bypassed (FR3) offers at least two.

### 4.3 Advantages

What exploration and diplomacy buy, shown on the same card. Each is a concrete change to the board, built from parts that exist.

| Earned by | Advantage | Built from |
|---|---|---|
| Site is Known | You choose the deployment variant | deployments |
| You came the long way round | A flank deployment | pincer variants |
| Site only Rumored | The enemy chooses; arrivals hidden | deployments, intel rows |
| Castle within reach | Existing Fight spells; one scheduled strike | overworld spells, map events |
| Court Friendly or better in that realm | An allied squad arrives round 3 | edge arrivals, player side (new) |
| Informant in the province | Enemy arrivals shown and delayed | delay lever logic |
| Court Hostile | A hunter arrival is added against you | rolled pressure |

Vocations stay out of combat, as ruled.

## 5. Missions

Kept: annihilate, survive, protect, hold_zone. New:

| Kind | Win | Notes |
|---|---|---|
| `reach` | N of the party (or the wizard) end a round in the exit zone. Units that exit leave the fight. | Break through, get clear, escape. Enemies still alive at the end. |
| `slay` | The named target falls. The rest break (section 6). | Captain, ritualist, beast alpha. |
| `take` | The zone holds a party unit and no enemy for 2 round-ends running. | hold_zone inverted; enemies start in it. |
| `destroy` | K marked objects are broken. | Reuses map objects (they have HP). |
| `seize` | K points are worked with the Interact action; optional carry to the exit. | Reuses levers. A carrier is slowed and drops it when downed. |
| `escort` | The ward reaches the destination. | Moving ward with a telegraphed path; the objectives spec already calls this substrate-complete. |

Ruling 4 stays (an empty board is never gameplay) but stops being the best result: active missions run against a visible arrival clock, and the outcome record pays for how the fight ended, not only that it ended.

Target lengths: reach and slay 4 to 6 rounds, take and seize 5 to 7, assault 8 to 10. Non-kill missions should make the average fight shorter, which matters with about five fights an outing.

## 6. The enemy side

**Goals.** One optional goal per force, shown on the banner: `hold` (exists as behaviour), `carry_off` (carriers run loot to their edge), `ritual` (finish a channel in N rounds), `raze` (attack an object or ward), `signal` (a runner reaches a signal fire and calls arrivals). Goal-seeking is one behaviour key that walks to a named slot. It is not general object-savvy AI, which stays ruled out.

**Break points.** Hard thresholds, shown before and during the fight, per the determinism principle.

| Force | Breaks when | Then |
|---|---|---|
| Kingdom troops, mercenaries | captain down, or 60% of bodies down | yield if the court is not Hostile, else rout |
| Beasts | alpha down, or half down | rout |
| Undead, constructs, corrupted | never | fight to the last |
| Archmage factions | authored per faction | authored |

On a break the fight stops at the round boundary with a choice: **let them go** (victory now; the escaped return to their patrol or garrison weakened) or **pursue** (two more rounds against fleeing units; more spoils; kingdom troops cut down while fleeing cost standing). Yielded troops become captives: ransom, release for standing, or hold as leverage in the court layer.

This one rule ends "kill every last one" on every fight that already exists, and makes factions play differently: the dead never break.

**Withdraw.** From round 2, a party unit that ends a round on its own edge may leave. If the wizard leaves, the fight ends as Withdrawn: no Anchor spent, a day lost, the site still stands. Anchors make this necessary, and a 07-09 log already flagged "losing slowly with no agency".

## 7. The outcome record

`OnCombatFinished(bool)` becomes a transient `CombatOutcome` carried the way the encounter context is carried in (not in the save graph):

result (Victory, Withdrawn, Defeat), mission and approach, how it ended (objective, broke, annihilated), enemies killed, escaped and captured by valence (kingdom or corrupted), objects destroyed, rounds, advantages spent.

Readers: the field (guard removed, bypassed or alerted), provinces (influence), courts (standing, captives), fronts (swing by margin instead of a flat 45 or 20), rivals (plan delayed), spoils (by approach).

## 8. Ground

### 8.1 Three board sizes

| Size | Shape | Tiles | Used for |
|---|---|---|---|
| Skirmish | hex radius 5 (today) | 91 | patrols, ambushes |
| Field | hex radius 7 or 15x11 | about 169 | guards, raids, seizes, fronts |
| Set piece | hex radius 9 or 19x13 | about 271 | assaults, sieges, descents |

The rule a bigger board must obey: the objective is not on the line between the two forces.

### 8.2 Slots

Recipes declare named places ("crossing", "high_ground", "back_door", "cache", "exit") as coord tokens. Missions bind their fittings (exit zone, marked objects, work points, the enemy's goal) to slots. Any mission runs on any layout that offers the slots it needs. Ten layouts, ten missions and the biome kits multiply instead of being authored pairwise.

### 8.3 The ground is the place

A guard on a ford fights on the Ford; a bridge is the Causeway; a pass is the Spine or Terraces; a gate is the Courtyard or Kiln. The chokepoint kind picks the layout; the weighted pool only breaks ties. The field tile's rivers, road and corruption feed the map (`combat_environments` section 5 specced this; whether it was built is unverified).

### 8.4 Biome kits: ground, clock, handle

Reverses the palette-only ruling. Each biome gets one always-on ground rule, one telegraphed clock and one thing to work. Most reuse event kinds that exist.

| Biome | Ground (always) | Clock (telegraphed) | Handle |
|---|---|---|---|
| Forest | Undergrowth hides: no targeting into it from more than 2 tiles (new) | Fire spreads through undergrowth | Fell a tree: a log wall or a bridge |
| Swamp, marsh | Mire ends a walked move (new) | Fog closes sight to 3 | Gas pocket: burns, then bursts |
| Mountain, hills | Height everywhere: falls, sight over one step | Rockfall on marked tiles | Boulders roll downhill when shoved (new) |
| Volcanic | Fire ground | Lava front advances; vents on a cycle | Vent lever; crust that gives way |
| Snow, tundra | Ice slides; deep snow costs 2 (new) | Whiteout comes and goes | Crack the ice: tile becomes water |
| Desert | No cover, long sight | A sandstorm band crosses the map, blocking sight inside it | Cistern or ruin: the only cover |
| Coast, lake | Shallows slow | Tide rises and falls: tiles open and close | Beached hull: cover you can shove |
| Grassland | Fast ground | Grass fire runs downwind (wind is the axis) | Hayrick, drystone wall |
| Ruins | Walls block sight | Floors collapse where stood on twice | Pillars to drop; a ward stone |
| Arcane ground | Ley tiles change spell cost | A surge runs the ley line each round | Resonant crystal |
| Corruption 60+ (overlay) | Blight tiles; nothing breaks | Blight spreads | none |

These must feed the Elementalist reactions and terrain cards, not duplicate them: every ground rule is an element tile or a movement rule the cards already read.

### 8.5 Handles

One contract: every interactable answers Strike (damage), Shove (push) or Work (Interact, costs AP), and shows what it will do on hover. New Work objects for v1: gate winch, bridge ropes, signal fire, cage (frees prisoners who join), supply wagon (burn or take), ballista, altar. About eight, on top of the six objects and three levers.

## 9. Deliberately not in

Fog of war inside a fight. Hit chances or cover percentages. More than one mission at a time (the assault uses the existing mid-fight change). Timers in seconds. A new deck. General object-savvy AI. Changes to the card or effect engine. Mid-fight saves. Vocations in combat. Optional bonus objectives (the record grades the result instead).

## 10. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| C0 | Tally 15 real fights: mission, layout, rounds, how it ended | Confirms or kills D1 to D5 |
| C1 | Outcome record, break points, withdraw | Half of battle-tier fights end with enemies alive |
| C2 | `reach` and `slay`; cause picks mission for guards and patrols; approaches on the site card | A ford is taken once by force and once by slipping past, and they feel different |
| C3 | Slots; chokepoint picks layout; Field board size | The objective is somewhere other than the enemy |
| C4 | `take`, `destroy`, `seize`; Work objects; enemy goals | A raid is lost with every party member alive |
| C5 | Biome kits for three biomes, then the rest | Named blind, the biome is identified from how the fight played |
| C6 | Advantages; outcome readers in courts, provinces, fronts | A fight is made winnable by something done outside it |
| C7 | `escort`; Set piece size; then Deathless | The descent pattern holds |

C1 is the cheapest and changes every existing fight. Each stage is playable alone.

## 11. Rulings needed

| # | Question | Default |
|---|---|---|
| CO1 | Rebuild the encounter layer and leave the rules engine alone | Yes |
| CO2 | Break points on, visible, hard thresholds, as tabled in section 6 | Yes |
| CO3 | Withdraw from round 2 at your own edge; no Anchor; a day lost | Yes |
| CO4 | Cause picks the mission; the tier roll is only a fallback | Yes |
| CO5 | Approaches on the site card for guards and sites, none for ambushes | Yes |
| CO6 | Killing everything still wins, but is not the best-paid ending | Yes |
| CO7 | Three board sizes | Yes; Field for guards and sites |
| CO8 | Reverse palette-only biomes: ground, clock, handle each | Yes; first three are Volcanic, Snow, Forest |
| CO9 | Captives and yielding feed the court layer | Yes, kingdom troops only |
| CO10 | Enemy goals: carry_off, ritual, raze, signal | Yes, all four, in C4 |
| CO11 | Your planned combat features (shard_descents D5): what are they? | Needed before C4, so nothing here collides |
| CO12 | Start with C0 and C1 | Yes |

## 12. Limits

Not checked against live code. Party size, current move speeds and whether a larger board is affordable for enemy planning are unknown. Whether the 09-15 pressure and objective-change builds (V5, V6) were ever accepted in play is unknown: their session log ends "pending on Magos's side". All numbers are starting values.
