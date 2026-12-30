# Campus Building Upgrades v1.1: Doors, Crafts, Doctrines, School Seats

**2026-09-29. Status: §0-§10 RULED; §11 (campus corruption) specced from Magos's siege brief and BUILT; §12 (Training Grounds), §13 (Dissolution Chamber, Arcane Library) §14 (Courier Station, Undercroft) and §15 (Scriptorum, Scrying Chambers) BUILT. Slices 1-8 compile and run. §16 (signature slots, Dissemination) BUILT in slice 9 and runs. §17 (Embassy: Patronage, Concordat, Broker the Compact) BUILT in slice 10 and runs. §18 (stance finishers) BUILT in slice 11 and runs. §19 (the Administrator, Sally Port) BUILT in slice 12a. §20 (remote casting, The Hand) BUILT in slice 12b, uncompiled. Every §4 doctrine is now built; nothing is blocked. Slice 12b closed the remaining blocked doctrines: Patronage and Concordat, stance finishers, then the Administrator with remote casting (The Hand, Sally Port). See the session logs `claude/session_log_2026-09-29_campus_*`.**

Goal (Magos): upgrading a building is significant and pays off in playstyle, not stat increases.

---

## 0. The strongest case against "just add branches"

Branching tier 3 into two options is the obvious fix and it fails on its own for three reasons.

1. **The campus is eternal and currencies are not.** Buildings live on `EternalLedger.Buildings`; gold and materials live on `CycleState` and reset each timeline. Across enough cycles every building reaches T3 regardless of cost. A branch chosen once and kept forever is a single decision for the whole save, which players will look up rather than make. A branch that can be swapped for free is a menu, not a playstyle. Either way the campus converges.
2. **Eleven buildings × two branches is 22 designs,** most of which will be tuned against systems that are still moving (remote casting, the Administrator's actions, espionage behind C5). A solo pipeline cannot keep 22 branches honest.
3. **Branches that are both good in every guild are not a choice.** If Far Reach and Third Eye are each simply useful, the player picks whichever fits the current map and nothing about their guild's identity changes.

So the proposal is branches **plus a scarcity layer that resets with the timeline**. Confidence: high on the diagnosis, moderate on the specific fix below.

## 1. Principles

1. **An upgrade adds a verb or changes a rule.** If it can be written as "+N to X", it is not an upgrade; it is at most a rider on one.
2. **Each doctrine must be visible where you play,** on the map, in combat, at the table or in the deck editor. A doctrine you only notice in a tooltip fails.
3. **Paired doctrines pull along different axes** of play (field vs campus, wide vs tall, information vs force, consumables vs deck). Never two flavours of the same axis.
4. **Extend live systems.** Every doctrine below names the system it bends. Doctrines that depend on unbuilt systems are marked and deferred.
5. **Commitment resets with the timeline.** The campus remembers what you built; the cycle decides what you are.

## 2. Structure

### 2a. Three tiers, three jobs

| Tier | Job | Rule |
|---|---|---|
| T1 **Door** | The building's verb exists. | As today. |
| T2 **Craft** | The verb gains a second mode, a new object to make, or a new place it works. | One per building, no choice. |
| T3 **Doctrine** | Pick one of two doctrines. Each rewrites how the building's system behaves. | Built once (eternal). Which doctrine is *active* is a per-cycle choice (2b). |

### 2b. Charters: the scarcity that makes it a build

A **Charter** is a slot in the Grand Hall that holds one active doctrine. Only chartered buildings run their T3 doctrine; an unchartered T3 building works at T2.

- Charter count comes from the Grand Hall: **1 at T1, 2 at T2, 3 at T3.** With 11 doctrine buildings, a guild runs at most three doctrines at once. That is the playstyle statement.
- **Chartering is free when a new timeline begins.** Mid-cycle, re-chartering costs materials and closes the building for a lunation while it is refitted. This is where the new materials faucet bites.
- The Grand Hall's party-size bonuses stay; party size is structural, not a stat.
- This absorbs the audit's "Council Spire / edict" recommendation without a new building: the Grand Hall is where the guild declares what it is this cycle.

### 2c. Deeds (phase 2, not now)

Later, a doctrine can deepen when the guild has done the thing it is about (seal 30 glasses, hold a line for 12 moons, win 10 parleys at the table). This is `guild_campus_v2`'s prestige-transformation idea tied to use, so a playstyle is paid for by playing it. Deferred until the doctrines exist and have been played.

## 3. Playstyles the doctrines should add up to

These are targets, not classes. A guild with three charters lands somewhere between them.

| Playstyle | Plays like | Doctrines that feed it |
|---|---|---|
| **The Warlord's Guild** | The wizard goes to war personally; the field party is an escort. | Sally Port, Proving Grounds, Refinement |
| **The Spymaster** | Wins by knowing first: informants, stolen lore, ambushes slipped. | Spy Network, Third Eye, Whisper Market |
| **The Quartermaster** | Holds ground and roads; the economy is the weapon. | Trade Routes, Gate Network, Levy Muster |
| **The Scholar-House** | A deep, precise deck; cards are the product. | Forbidden Archives, Refinement, Transmutation |
| **The Armoury of Glass** | Martials carry magic; every unit casts. | Glasswright, Wandwright, Attunement Forge |
| **The Envoy State** | Wins at the table and through allies. | Chancery, Patronage, Concordat |

## 4. Building by building

Status key: **live** = hooks exist on `main`; **needs X** = depends on an unbuilt system; **new** = new mechanic of moderate size.

### Scribe's Tower (NEW building; D7 already names it)

Spec D7: the Scribe's Tower supplies scrolls, spellglass and wand recharge. Today all three are free and building-less, which is exactly why nothing about consumables is a choice.

| Tier | Content | Status |
|---|---|---|
| T1 Door | Sealing Common spellglass and scribing overworld scrolls move here (the Armory's "Scriptorium" sections become the Tower's door). | live, a move |
| T2 Craft | Seal Uncommons. Wands recharge at any staging anchor, not only at home (today's patch makes that the default; T2 would *earn* it and T1 would recharge only at campus). | live |
| T3 **Glasswright** | Spellglass keeps the sealed card's Scriptorum upgrades (sealed at its current stage), and Rares become sealable. A glass-heavy guild fields upgraded spells on every martial. | live (`BoundCardId`, upgrade stages) |
| T3 **Wandwright** | Rebind a wand to any item-aimable Common/Uncommon the guild knows (the only runtime binding today is spellglass). Custom wands: a party whose Fighter fires your Chains of Frost three times an expedition. | live (`BoundCardId` on the instance, `ItemCanAim`) |

Counterweight: moving sealing behind T1 takes a free feature away. That is intended (D7), but it is a ruling.

### Scriptorum (card upgrades)

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Stages 1 and 2 as today. | live |
| T3 **Refinement** | One card per cycle may carry **both** Stage-2 branches. The deck is fewer, stranger cards. | new, contained (`CardUpgradeScreen`) |
| T3 **Dissemination** | Upgrades propagate to allied wizards' signature slots, and the slot point budget rises. Your study is the kingdom's arsenal. | needs signature slots in the deck editor (data exists: `SignaturePool`, `SignatureSlots`) |

Stage 3/4 access moves to T2 or stays gated by mastery, not by the building; the T3 decision should be what kind of craftsman you are, not whether you get stage 4.

### Arcane Library

| Tier | Content | Status |
|---|---|---|
| T1 | Browse; mints per cycle. | live |
| T2 Craft | Commission (the pity timer) moves down from T3, so every Library guild has the safety net. The Insight parley card stays as a rider. | live, a move |
| T3 **Forbidden Archives** | Commissions reach Regalia-adjacent Rares and complete in 2 lunations; the Library's research becomes the guild's main card faucet. | live (`CardCommissionService`) |
| T3 **Chancery** | Every parley opens with your school's sweep card in hand, and the Lore category's terms are always face up. The Library feeds the table, not the deck. | live (`ParleyDeck` opening hand, category sweeps) |

Also fixes the dead "+1 Persuade" text by removing it.

### Dissolution Chamber

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Disenchant; slot cost down. | live |
| T3 **Thin Deck** | Deck floor reduced (today's T3), and a deck at the floor draws one extra card on turn 1. Minimalism as a strategy, not a discount. | live (`MinDeckSize`), small new rider |
| T3 **Transmutation** | Disenchanting may instead turn a card into a random unlocked card of the **same school** and rarity. A reroll engine; stays inside the in-school-pays-in-cards rule. | live (`UnlockedCardBlueprintIds`), new UI button |

Also: honour the "Arcanist" label through `UnlockRequirement` (faculty rule), per audit §5C.

### Scrying Chambers

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Reveal POIs; chart the objective. | live |
| T3 **Third Eye** | The ambush portent (today's T3), plus every enemy's intent starts fully revealed in field-party fights (today only the kind shows until a card reveals it; this is the Namer's `IntentPermanentlyRevealed` applied at deploy). Information play. | live (portent, `RevealAllIntents`) |
| T3 **The Hand** | The wizard's remote-cast budget +1 per expedition turn, and remote casts reach castle defenses and posting fights, not just dives. Intervention play. | needs remote casting (handoff §4.5; `CastableRemotely` is data only) |

Until remote casting ships, The Hand is unbuildable and Scrying T3 has only one doctrine. Better to ship it with Third Eye alone than to invent a filler branch.

### Training Grounds

The current ladder is the most stat-shaped in the campus (+AP, +1 damage, +4 HP). Proposal: keep the AP step (it is structural), replace the damage and HP steps with verbs.

| Tier | Content | Status |
|---|---|---|
| T1 | Stance slot and training, as today. | live |
| T2 Craft | Learn maneuvers: post-launch weapon classes' third and fourth maneuvers are taught here (spec §11 already says so). | needs post-launch weapon classes |
| T3 **Proving Grounds** | Signature stances unlock their finisher at 5 Edge (spec D8's candidate), and a martial may carry a second weapon class to swap between at 1 AP. Tall martials. | live (Edge, weapon classes), new finisher content |
| T3 **Levy Muster** | Unclassed levies (R8: no maneuvers) each learn one maneuver, and garrisons raise militia after 2 moons instead of `MilitiaAfterMoons`. Wide martials; ties to postings. | live (`RaiseMilitiaIfDue`, `ManeuverRegistry`) |

### Enchanter's Workshop

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Stat enchants; scripted enchants. | live |
| T3 **The Unbinding Floor** | Cleanse (today's T3), and a Cleansed item's blight bonus doubles. Blighted gear becomes something you go looking for. A corruption-farming style. | live (`BlightBonus`, `TryCleanse`) |
| T3 **Attunement Forge** | Rebind a staff's Innate card (M7) to any card in the signature deck. The staff becomes the wizard's opening move of every fight. | live (M7 staff binding, `IsStaff`) |

Also: honour the "Enchanter" label with a faculty gate (audit §5C).

### Courier Station

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Quest board, dossier; Connections parley card. | live |
| T3 **Spy Network** | Informant cap +2 (feeds the Undercroft), and every informant's report also charts the ground around its court. Intelligence becomes map. | live (`ShadowMarket` caps, charting) |
| T3 **Trade Routes** | Roads between two guild-held anchors (caches, outposts, allied cities) pay gold and materials each moon, and are exposed to the per-tile road roll (`FieldThreats.RollForStep`). Logistics as income with risk. | new, moderate (road-pair detection) |

### Embassy

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Envoys, audiences, petitions, opening hand. | live |
| T3 **Patronage** | A second patron per court (the dead T2 text, made real), each adding its patron token card to every parley in that kingdom. Depth at a few courts. | needs a patron list instead of `PatronCourtierId` (save change, round-trip assert) |
| T3 **Concordat** | Broker the Compact with a Trusted court; its armies answer your Hold the Line postings (warfront advance). Breadth through allies. | needs Broker the Compact (council Tier C, unbuilt) |

Both doctrines are blocked. Until one ships, remove the dead T2/T3 text rather than keep promising it.

### Undercroft

| Tier | Content | Status |
|---|---|---|
| T1-T2 | Informants and contracts. | live |
| T3 **The Silent Floor** | Assassination (today's T3), shorter shadows. Removal play. | live |
| T3 **Whisper Market** | Informants may be sold: each report can be traded to a rival court for gold and regard, at the cost of Exposure. Intelligence as currency. | live (`ShadowTick` exposure, regard), new verb |

### Teleport Sigil (designing the placeholder)

`campus_siege_and_defense_v1` §3 makes it a portal attack vector. Keep that: building it is also a liability, which is exactly the kind of cost that makes an upgrade matter.

| Tier | Content | Status |
|---|---|---|
| T1 Door | A field party standing on any waystone may return to the dock instantly. The campus gains a portal vector attackers can use. | live (`FieldMarch` teleport), siege hook deferred |
| T2 Craft | Parties may teleport **out** from the dock to any waystone, not just home. | live |
| T3 **Gate Network** | Waystone-to-waystone teleport for every party, and the parked castle always counts as a waystone. The map shrinks. | live |
| T3 **Sally Port** | The wizard joins a field fight at no phase cost (reagent only), from anywhere a portal reaches. The Warlord's building. | needs the Administrator summon (handoff §4.4) |

### Grand Hall

Becomes the Charter hall (2b). Party-size steps stay.

### Foundational doors (Armory, Dormitory, Gatehouse Yard, Sanctum)

Leave single-tier. If one grows later, the Dormitory is the candidate (an Infirmary craft for injury recovery), per the audit's "companion recovery: none".

## 5. What this cuts

The Training Grounds' +1 damage and +4 HP; Dissolution's slot-cost ladder as a *reason* to build (it stays as a rider); Library T3's Persuade text; Embassy's unbuilt promises; the three placeholder Sigil tiers.

## 6. Build order (proposed)

1. **Schema:** `BuildingTier.Doctrines` (two ids, names, texts), `BuildingSaveData.ActiveDoctrine`, Grand Hall charter count, charter UI in the Grand Hall, refit cost. One save field: round-trip assert owed.
2. **Three buildings whose doctrines are fully live:** Scribe's Tower, Enchanter's Workshop, Teleport Sigil T1-T2 + Gate Network. Together they touch the newest systems (M6/M7 items, field march) and give a playable first test of whether charters create a build.
3. **Then:** Training Grounds (Levy Muster first), Dissolution, Library, Courier, Undercroft.
4. **Blocked, wait for their systems:** The Hand, Sally Port, Dissemination, Patronage, Concordat.

## 7. Rulings (Magos, 2026-09-29)

1. **Commitment model: charters as designed.** Doctrine choice is per cycle; free when a new timeline begins; mid-cycle refit costs materials and closes the building for a lunation.
2. **Charter count 1/2/3 from the Grand Hall.**
3. **Scribe's Tower is built and takes over** spellglass sealing and overworld scroll scribing (and wand recharge location per its tiers).
4. **Training Grounds stat tiers are replaced** by verbs (AP step kept). D9's ranged-baseline re-check is owed after.
5. **Sieges become possible once the Teleport Sigil is built** (portal attack vector at T1).
6. **Blocked doctrines:** the building ships with its one live doctrine; the second arrives with its system.
7. **First slice:** doctrine + charter schema, Scribe's Tower, Enchanter's Workshop, Teleport Sigil.

## 8. School seats: one building per school, tiered by partial shards (PROPOSAL)

Ask (Magos, 2026-09-29): a unique building for each school, with tiers tied to retrieving partial shards of that school.

### 8a. Strongest counterargument

`DeclarationService` deliberately does **not** gate schools on shards (design doc §7a: it would lock a player into Adept for a cycle or two). A school building whose *first* tier needs shards would reintroduce that lock through the back door: you could declare Necromancer and still have no Necromancer building for most of a cycle. So: **T1 is gated by declaration, not shards; T2 and T3 are gated by partial shards.** Confidence: high.

Second: there are only six fragments for eight schools (Druid and Adept have none, shard spec §4). Any shard-gated design needs an answer for those two that is not "they get nothing".

### 8b. Partial shards: "facets" (ruled 2026-09-29)

The existing words are all taken: *shard/fragment* are the six seal pieces, *splinter* is both the archmage invocation (shard spec §8) and the Arcane Splinters currency. A partial shard is a **facet**: a face of a fragment, cut away by the Sundering and shed by its leak.

- **Eternal, per school.** `EternalLedger` holds collected facets by id, like `fragment_<key>_collected`. Buildings are eternal, fragments are trans-temporal, so facets are too.
- **Five named facets per school, each from one deed, once per save.** Deterministic, no drop rates (the "determinism beats probability" principle). Each is a thing you *retrieve*, mostly with the field party, which the task-force spec already names as the driver of shard exploration.

| # | Fragment schools (Arcanist axiom, Chronomancer moment, Enchanter binding, Tinker schema, Necromancer deathless, Elementalist primal) | Source today |
|---|---|---|
| 1 | **Survey facet**: a field party finishes a Survey posting on the school's zone (`ShardZone.Surveyed`). | live |
| 2 | **Gate facet**: the guardian falls (`GuardianCleared`). | live |
| 3 | **Sanctum facet**: the fragment is claimed, by any path (`ShardCollected`). | live |
| 4 | **Seat facet**: the school's archmage is resolved, Allied or Overthrown (given, or taken from the seat). Coerced yields it too, Corrupted-flagged like an extorted shard. | live (`ArchmageDisposition`) |
| 5 | **Blight facet**: shed into the zone's blight radius as a retrievable site; a field party walks to it. Appears when the kingdom's corruption first ticks. | new: one runtime POI per zone (Prison pattern, `SiteRuntimePoi`) |

**Druid (no fragment): the healer of wounds.** A **green facet** grows at every shard zone whose fragment has been claimed (six possible, five needed); a field party retrieves it. Plus Hess resolved counts as one. The Druid seat grows by closing the world's wounds, whoever closes them. Status: new, same runtime-POI pattern.

**Adept (no fragment): the generalist.** The Adept seat counts **every facet the guild holds, of any school**: T2 at 5, T3 at 12. The school that is a little of everything is fed by all of it.

### 8c. Tier rules for school seats

| Tier | Gate | Content |
|---|---|---|
| T1 | School **declared** (faculty rule) + gold/materials | A campus or strategic **verb** for that school. |
| T2 | **3 facets** of that school + gold/materials | A rule change to the school's **engine**, for every wizard of that school in the guild (the player and companions). |
| T3 | **5 facets** + gold/materials | **Doctrine** pick, as §2a. |

**Charter rule for seats:** the seat of the school you are playing this cycle is **chartered free** (it is your identity; a Necromancer should never have to choose between being a Necromancer and having a Scribe's Tower). Other schools' seats need a Grand Hall charter, which rewards companions and multi-school guilds without making them free.

### 8d. The eight seats

Names reuse `guild_campus_v2` where it has them.

**Elementalist: The Crucible of Storms** (engine: per-element attunement, imbue)
- T1 **Fronts**: before a field-party fight, pick the element the weather favours: the fight opens with 1 attunement in it for the party's Elementalists.
- T2 **Standing Weather**: element attunement carries between fights of one expedition at half (round down) instead of resetting.
- T3 **Monoelement** (tall): bursts fire at 3 instead of 4, but only your highest element can hold attunement. ⟷ **Confluence** (wide): the third *different* element cast in one turn triggers a free primordial burst.

**Arcanist: The Theorem Hall** (engine: Charge, spells-per-turn, constructs)
- T1 **Thesis**: name one card each cycle; it is Innate for every Arcanist in the guild.
- T2 **Paradox Engine**: once per fight, cast a card costing up to 2 more than your mana, paying the difference in HP.
- T3 **The Axiom** (storm): the spells-cast counter survives a turn you end at 0 mana. ⟷ **Magnum Workshop** (constructs): arcane constructs persist between fights of an expedition at half HP.

**Chronomancer: The Pendulum Tower** (engine: Foresight bank)
- T1 **Almanac**: the strategic view shows next lunation's kingdom-tick outcomes (sieges opening, warfront advances) before you pass time.
- T2 **Standing Foresight**: the Foresight bank persists between fights of an expedition.
- T3 **Rehearsal** (tactical): once per expedition, a lost field-party fight is un-happened and replayed from deployment. ⟷ **Borrowed Hours** (strategic): +1 field dive per lunation; every posting's work lands one moon late.

**Enchanter: The Binding Sanctum** (engine: Weave, glyphs, Naming)
- T1 **True Names**: an enemy archetype Named once is known: its intents start revealed in every later fight this cycle (`IntentPermanentlyRevealed`, keyed per archetype).
- T2 **Prepared Ground**: in any defense fight (posting, castle, campus), Enchanters deploy with glyphs already laid on the defender half.
- T3 **Domination Throne** (combat): a Named non-boss enemy reduced to 0 is bound instead and fights for you for the rest of the fight. ⟷ **Charmed Court** (table): Enchanters bring a Name card to every parley that locks one of the NPC's wants off the track.

**Tinker: The Foundry** (engine: Schematics, constructs, Heat)
- T1 **Salvage**: constructs destroyed in a won fight return materials (the new faucet's first school hook).
- T2 **Sentries**: a garrison posting or the castle crew may be assigned a Foundry sentry that deploys in its defense fights.
- T3 **Grand Manufactory** (roster): build an Automaton companion: no vocation, never injured, repaired with materials. ⟷ **Schematic Archive** (run): the Schematics tier persists across fights of an expedition.

**Necromancer: The Ossuary** (engine: Grief, memorials)
- T1 **The Honored**: each guild member in `HonoredDead` (cap 2) stands as a memorial at the start of every Necromancer fight.
- T2 **Carried Dead**: one memorial persists from a won fight into the next fight of the expedition.
- T3 **Throne of Bones** (army): once per cycle, a felled elite or boss may be raised as a champion summon in a later fight. ⟷ **The Quiet Ward** (care): once per cycle, a companion who would die is held at the threshold as a long injury instead; injury recovery halves.

**Druid: The Heartwood** (engine: Wilding, living ground)
- T1 **Plant a Grove**: a field party may plant a grove at a held anchor: fights there or adjacent open with living ground, and the grove is a rest site that regrows.
- T2 **Green Roads**: parties march forest tiles at road speed and cannot be waylaid on them (`FieldThreats.RollForStep`).
- T3 **The World Tree** (restoration): every closed wound becomes a guild-held grove paying supplies and materials each moon, and its blight scar heals. ⟷ **Thornwall** (hold): once per moon, an overrun roll against a Druid-garrisoned site fails.

**Adept: The Lecture Hall** (no engine; the teaching school)
- T1 **Apprentices**: hire apprentice wizards at home (the only campus hiring), any declared school.
- T2 **Guest Lecturer**: each cycle, carry one card of an Allied archmage's school (access, per the off-school rule).
- T3 **Academy Wing** (breadth): apprentices may take a "study abroad" posting that returns SchoolMastery and commission progress. ⟷ **Open Doors** (the world): Communion opens at half the Fluency threshold.

Dependencies to flag: Druid wildlife behaviour tags (deferred dispatcher) are not needed by any Heartwood tier above; Tinker's missing upgrade tiers (card audit §S1) are not needed either. Remote casting is not needed by any seat tier.

## 9. Rulings (school seats, Magos 2026-09-29)

1. **T1 gate is declaration only.** Facets gate T2 and T3.
2. **Name: facet.**
3. **Sources as proposed** (five per fragment school, green facets for Druid, all-schools count for Adept). They need significant build-up and story work before they ship: each facet is a beat, not a pickup.
4. **Thresholds: 3 facets for T2, 5 for T3** (Adept 5 / 12 of any school).
5. **The current school's seat is chartered free.**
6. **First seat: the Crucible of Storms (Elementalist)**, the school Magos plays most.

## 10. Correction: the Teleport Sigil (ruled 2026-09-29: build it)

The §4 Sigil table assumed parties could not teleport without it. They can: `FieldMarch.Teleport` already lets any party step **from anywhere** to the parked castle, a raised waystone or the guild dock, instantly and free (ruled 2026-09-22; the castle's node is "what the castle is for"). Built as written, the Sigil would either duplicate that or take it away. So it was held out of slice 1. Corrected proposal, built on what exists:

| Tier | Content |
|---|---|
| T1 **Waygate** | Parties may also step to guild-held anchors that today are walk-only: secured outposts and held supply caches. **Portal attack vector opens: home-city sieges become possible** (ruling 5; `CityBattlemapCompiler.CompilePortalStrike` already compiles the map). |
| T2 **Recall** | A detachment (which cannot move today) may be recalled to the dock instantly; a marching party may abandon its march and step home. |
| T3 **Gate Network** | Parties may step to any city of an Allied kingdom as well. ⟷ **Sally Port** (blocked: the Administrator summon is unbuilt): the wizard joins a field fight at no phase cost. |

Sieges need their own small spec before code: threat cadence (who strikes through the portal, how often), what a loss costs (building integrity already exists on `BuildingSaveData`), and what a win pays.

### 10a. Portal strikes (spec, Claude's rulings 2026-09-29, built in slice 3)

- **Who:** a kingdom learns the Sigil's pattern: +2 a moon while Hostile, +1 while Unfriendly, -1 otherwise (floor 0). At 4 it knows the pattern; the scrying desk is warned by a Messenger.
- **When:** each moon, a kingdom that knows strikes 40% of the time (seeded per moon and kingdom). One strike owed at a time. No Sigil, no pattern: knowledge clears.
- **The fight:** the home city compiled around the Sigil (`CompilePortalStrike`), a Siege-tier roster from the attacker's region, objective survive 8 rounds, defended by the wizard and the home party.
- **Win:** the fight's usual pay; the attacker's knowledge resets.
- **Loss:** the Sigil and one other sited, non-foundational building each take 10 integrity (of 20; at 0 the existing destroy rule sends the building to tier 0, unsited); a fifth of the gold is taken; knowledge resets.
- **Break the circle** (refuse): the Sigil alone takes 10; knowledge resets.
- **Repair:** 3 materials per missing point, at the campus build list or the city-view strip. A damaged building must be repaired before it can be upgraded.
- **Done in slice 4 (§11):** rubble on a destroyed building's campus tiles (siege doc §4b), and the Undercroft lever to learn early who is studying the pattern.

## 11. Campus corruption: what a siege is for (Magos's brief 2026-09-29; Claude's rulings; built in slice 4)

Brief (Magos): enemy factions besiege the guild to **corrupt its land**. They do it by **destroying buildings** and **channelling spells** during the siege. Corrupted land **changes how the buildings on it work**.

### 11a. Strongest counterargument

A siege that permanently degrades eternal buildings punishes the player for building the Sigil, the one building that invites sieges, and a punishment loop on the eternal campus compounds across timelines. Two mitigations are built in: corruption lives on the **ground** and is **cleansable** for cycle currencies (materials, splinters), and **foundational** buildings can be blighted but never overrun, so the guild's heart cannot be switched off. The remaining risk is tuning (how fast strikes come, how cheap cleansing is); every number below is a starting value. Confidence: high on the model, low on the numbers.

### 11b. The model

- **Corruption is on tiles, 0 to 3** (`CampusTileSaveData.Corruption`). A building's blight level is the worst tile under its footprint (`BuildingSaveData.BlightLevel`, cached by `CampusBlight.Recompute`). Because it is the ground, it outlasts the building: rebuild on the same spot and it is still blighted.

| Level | Name | Effect |
|---|---|---|
| 1 | **Tainted** | The building draws off 1 splinter a moon. |
| 2 | **Blighted** | Its chartered doctrine goes dark (`Charters.IsActive` is false) and its **blighted form** takes over (11c). It **spreads**: each moon one clean tile next to the patch becomes tainted. |
| 3 | **Overrun** | It stops working (`IsFunctional` is false). It spreads. Foundational buildings are capped at 2. |

- **Sources (portal strikes):**
  - **Foundations.** In the fight, every guild building in the window except the Sigil and foundational buildings gets a *foundation*: a structure unit at its edge (the gate door's pattern; 18 HP, armour 2). Razing it damages the building 10 and fouls its ground one step.
  - **Blight ritualists.** The one or two attackers with the longest reach walk to a foundation and channel over it for two activations, telegraphed on its tile. A finished ritual fouls that building's ground one step. **Any damage breaks the channel** (the warp channeler's counter-play).
  - **A lost strike** also fouls the Sigil's ground one step, on top of slice 3's loss.
  - What the attackers did stands whether the fight is won or lost.
- **Cleanse Land** (building card, city-view strip): lowers the footprint one step for 20 materials and 5 splinters per current level.
- **Rubble:** a destroyed building's footprint becomes Rubble (unbuildable). **Clear rubble** is on the destroyed building's card, 8 materials a tile. Clearing rubble does not clear corruption: rubble is broken stone, blight is poisoned ground.

### 11c. Blighted forms (level 2): a different way of working, not a penalty table

| Building | Blighted form |
|---|---|
| **Scribe's Tower** | Cracked glass: seals any rarity below Legendary at half the gold, but the glass cuts its caster for 3 when it shatters. Glasswright and Wandwright go dark. |
| **Enchanter's Workshop** | Enchants cost half, but the blight writes with them: the item takes an authored drawback and its slot seals, like a blighted drop without the innate bump. |
| **Crucible of Storms** | The storm slips its leash: the front is picked by the moon, not the player, and opens every fight with 2 attunement instead of 1. Monoelement and Confluence go dark. |
| **Teleport Sigil** | The pattern leaks: kingdoms learn it twice as fast. At T3 the rift is loose: Allied **and Friendly** cities are waystones with no charter. An overrun Sigil stops carrying parties but can still be struck through. |
| **Grand Hall** | One fewer charter slot. |
| Every other building | Its doctrine goes dark; nothing else changes yet. Blighted forms for the rest are content work, one row each. |

### 11d. The finished siege leftovers

- **Undercroft:** T1 sends early word when a kingdom reaches pattern knowledge 2; T2 slows learning by one step (an Unfriendly kingdom makes no progress).
- **Recall home:** a marching party could not reach the dock step, because every order verb refuses a party on the road. The **Move party** verb now offers "Step home through the Sigil" (T2), and the orders strip says so.
- **Stuck fights:** the castle and posting defenses had the portal strike's stale-launch bug; both are now cleared on load.

### 11e. Deferred

- Blighted forms for the other buildings, and the other seats'.
- Castle and posting sieges do not corrupt the campus (they are not at the campus).
- A siege roster built around ritualists (today the role is assigned from whoever attacks).
- Blight as a *choice*: a doctrine or seat that profits from corrupted ground (the Unbinding Floor is the natural home).


## 12. Training Grounds (ruled by Magos 2026-09-29; built in slice 5)

### 12a. Correction and counterargument

§4 said "keep the AP step". The AP steps are real (`FighterBaseAP` / `RangerBaseAP`: +1/+2 at T1, +1 more at T3) but the JSON text never named them. §4's T2 craft (teach the 3rd and 4th maneuvers) needs the post-launch weapon classes, so it cannot ship. Cutting +1 damage without a replacement leaves T2 thin; ruled acceptable (the Scrying precedent: ship less rather than a filler).

### 12b. Rulings

1. **T2 is the second stance slot only.** +1 attack damage removed.
2. **T3 is the third stance slot plus a doctrine.** +4 HP removed. AP steps unchanged.
3. **Proving Grounds ships with the carried weapon only;** stance finishers at 5 Edge are its later half (D8).

### 12c. As built

| Tier | Content |
|---|---|
| T1 | First stance slot; +1 AP Fighters, +2 Rangers. |
| T2 | Second stance slot. |
| T3 | Third stance slot; +1 AP. Doctrine: |
| T3 **Levy Muster** (wide) | A martial whose weapon has no maneuvers of its own (unclassed, or Hammer, Two-hander, Paired blades, Sling until theirs are written) drills **Brace**. Garrisons raise their militia after **2** moons instead of 3. |
| T3 **Proving Grounds** (tall) | A martial may **carry a second weapon** (Forces screen). In a fight, a tray card "Change to <weapon>" costs **1 AP** and swaps the weapon class (maneuvers, Honed rider) and the two weapons' printed attack damage and range. Edge is kept. Enchants, drawbacks and item passives stay with the weapon mustered with. |

- The Training Grounds tier now counts only while the building works (sited, not overrun).
- Side fix: the removed +4 HP line also reset every martial to full HP at spawn, which silently undid the expedition HP carry. Martials now keep carried HP.

### 12d. Known gaps

- Equipment (including the carried weapon) is resolved only at expedition start and in debug fights; campus-launched defenses reuse the last expedition's loadouts. Pre-existing, not new.
- An armed reaction survives a weapon swap (a Brace set before the swap still fires).
- D9 (ranged-damage baseline) is owed now that +1 damage is gone.


## 13. Dissolution Chamber and Arcane Library (ruled by Magos 2026-09-29; built in slice 6)

### 13a. Finding and counterargument

The deck floor was two floors. A run needed 10 active cards (`PlayerDeckSave.MinDeckSize`, a constant), while the Chamber's T3 "floor reduced to 3" moved only the disenchant floor (`save.MinDeckSize`, 5 then 3). No deck under 10 could run, so the T3 rider did nothing. Thin Deck needs one real floor. Also: no run-start gate reads the floor at all; it is enforced by the deck editor (slot arrow, drag and disenchant), which is where the deck is shaped.

The design doc said to gate the Chamber on the Arcanist school. Disenchanting is a base action (the action audit), so a school gate would lock seven schools out of it.

### 13b. Rulings

1. **One floor for running and disenchanting:** 10 cards, or 7 under Thin Deck. The dead "floor 3" rider is gone.
2. **No Arcanist gate.** The label stays flavour.
3. **Dissolution and Library ship together.**

### 13c. As built

| Building | Tier | Content |
|---|---|---|
| Dissolution | T1-T2 | Disenchant, splinter bonus, slot cost down (unchanged). |
| Dissolution | T3 **Thin Deck** | Floor 7. A wizard whose deck is exactly 7 draws one extra card on the first turn of every fight. |
| Dissolution | T3 **Transmutation** | At the deck editor, turn a card into a random other unlocked card of the same school and rarity, for its rarity's disenchant value in splinters. Upgrades are refunded. Seeded by the card: a reload shows the same result. |
| Library | T1 | Card Library browser. |
| Library | T2 | **Research opens** (moved down from T3): 2 commissions at once, 3 lunations each. +1 Insight parley card. |
| Library | T3 | 3 at once, 2 Insight cards. Doctrine: |
| Library | T3 **Forbidden Archives** | Research delivers in 2 lunations. |
| Library | T3 **Chancery** | Every parley opens with your school's card in hand (a sweeping one where the school has one; Elementalist and Chronomancer have none, so their first school card), and every Lore term's valuation starts read. |

- The dead "+1 Persuade" text is removed.
- Research gating reads the save directly (functional Library tier), not a cached feature flag.

### 13d. Known gaps

- Closed 2026-12-30: a party that carries the wizard cannot take the field under the floor, so a 7-card deck left when Thin Deck ends is filled first (`docs/eternal_academy_v1.md` section 18).
- `DeckManager.InitializeFromSave` (currently uncalled) would swap an under-floor deck for a starter deck; fix it if that path is ever wired.


## 14. Courier Station and Undercroft (ruled by Magos 2026-09-29; built in slice 7)

### 14a. Finding and counterargument

Espionage had no player-facing controls. Informants, secrets, the Veiled Concord's market and contracts were reachable only from debug buttons; only the monthly tick ran. Three of the four doctrines here (Spy Network, Silent Floor, Whisper Market) act on informants, so as specced they would have bent a system the player cannot touch. Trade Routes was underspecified ("roads between two held anchors").

### 14b. Rulings

1. **Build an Undercroft panel first,** then the doctrines on top.
2. **Trade Routes as proposed:** hub and spoke from home, distance pays and distance risks, 4 routes pay, seeded raids.

### 14c. As built

| Building | Tier | Content |
|---|---|---|
| Undercroft | all | **The Undercroft panel** (the building is now a door): network status; informants with Exfiltrate, Saboteur strikes (siege, blight) and a Cutout's forged good word; held secrets with Turn (Cutout, Watcher or Saboteur), Fence to the Concord, and the Whisper Market sale; the Concord's contracts in flight, Outbid, and the contract market by court and courtier. |
| Undercroft | T3 **Silent Floor** | Assassination through the Concord, and every contract leaves 1 less Marked. (Both were T3 itself; now a doctrine.) |
| Undercroft | T3 **Whisper Market** | Sell a held secret to a rival court the guild has contact with: 20 + 10 per courtier Influence in gold, +1 Regard with the buying court's most influential courtier, +2 Exposure at the court it came from. |
| Courier | T2, T3 | 1, then 2 Connections cards in every parley deck (text now matches). |
| Courier | T3 **Spy Network** | +2 informant cap; every informant (not only watchers) charts the ground around its court each moon. |
| Courier | T3 **Trade Routes** | Every held supply cache, secured site and claimed shard zone runs a route home. A route pays gold 4 + tiles and materials 2 + tiles/2 (length capped at 20 for pay); the 4 best pay; each rolls a raid at 3% per tile (max 45%) and a raided route pays nothing and posts a Messenger. |

- Turning a secret into an informant now spends the secret (leverage or gold, not both).

### 14d. Known gaps

- Old saves with the Undercroft at T3 lose Assassination and the Marked discount until the Silent Floor is chartered.
- The debug "Undercroft +1" shim creates an unsited building, so it cannot charter the Silent Floor; site a real Undercroft to test Assassination.
- Informant handlers (companions assigned to an asset) have no UI yet.
- Whisper Market sales have no per-moon limit (regard farming is possible); tune if it shows.


## 15. Scriptorum and Scrying Chambers (built in slice 8; Claude's rulings, Magos said continue)

### 15a. Findings

- The upgrade model is not "branches": each card takes a shared 1/1 step, then half-tiers to 4, with a budget of 6 points (1 shared + 5). That budget cannot reach 4/4, so the choice is which half goes all the way. §4's "carry both Stage-2 branches" maps onto that cleanly as "both halves to Stage 4".
- **Stage 4 was unreachable.** Scriptorum T3's text says "Stages 3 and 4", but the upgrade screen and minting read T3 as stage 3. Fixed: T3 now grants stage 4, so a card can reach 4/3.
- The Scrying portent re-armed on every return from a fight (the expedition scene reloads), so "once per expedition" was really "once between fights". Fixed with a per-sortie flag reset only on a fresh deploy.

### 15b. As built

| Building | Tier | Content |
|---|---|---|
| Scriptorum | T1-T3 | Stages 1, 2, then 3 and 4. |
| Scriptorum | T3 **Refinement** | Once per timeline, one card is **perfected**: a seventh upgrade point, kept for good, so both halves can reach Stage 4. Button on the upgrade screen. |
| Scriptorum | T3 Dissemination | Built in slice 9 (§16). |
| Scrying | T1-T3 | 2, 3, then 4 charted sites; T2 charts the objective. |
| Scrying | T3 **Third Eye** | The ambush portent (was T3 itself; now once per sortie), and every enemy's intent starts fully revealed in expedition fights. |
| Scrying | T3 The Hand | Blocked: remote casting. |

- Save fields: `OwnedCard.Refined`, `CycleState.RefinementsUsed` (round-trip asserted).
- Old saves: a Scrying Chambers at T3 loses the portent until the Third Eye is chartered.
- A castle defense launched from an expedition patrol counts as an expedition fight for the Third Eye; defenses launched from the strategic map do not.

### 15c. Where the building spec stands

Every live doctrine in §4 is built. Blocked, waiting on their systems: The Hand (remote casting), Sally Port (the Administrator summon), Dissemination (signature slots), Patronage (a patron list per court), Concordat (Broker the Compact). The Embassy has no live doctrine and keeps its dead T2/T3 text until one ships (§4 says to remove it).


## 16. Signature slots and Dissemination (ruled by Magos 2026-09-29; built in slice 9)

### 16a. Ruling and counterargument

Signature slots were data only (`SignaturePool`, `WizardSignatureSlots` on `CycleState`); nothing granted, showed or fielded them. **Ruling: granted cards are added to an arcane companion's starter deck, not swapped in.** The case against: added cards thin the chance of drawing the curated starter's core, so a companion with three grants is a less reliable, more interesting deck. Accepted; the budget keeps it to roughly three extra cards.

### 16b. As built

| Piece | Content |
|---|---|
| **Grant** (Forces screen, arcane companions) | SIGNATURE SPELLS: up to **3 slots**, **8 points** (common 1, uncommon 2, rare 3, legendary 5). Pick any card the guild owns (Regalia excluded; the real collection, never the debug deck) and Grant; Revoke frees the slot. The faction library (cap 24) holds whatever is granted to anyone. |
| **In combat** | Each granted card joins the companion's school starter deck, every fight. |
| **Checked at every fight** | A card the guild no longer owns (disenchanted, transmuted) stays home, and so does whatever is past the budget (last granted first), e.g. after Dissemination lapses. The Forces screen marks those in the warning colour. |
| Scriptorum T3 **Dissemination** | Granted cards take the tiers of the guild's best owned copy (read fresh each fight), and every budget rises by **3** (to 11). |

- The pool entry's own `TopTier`/`BotTier` are reserved and unused: propagation reads the owned collection directly.
- Round-trip assert: `CharterSaveAssert.AssertSignatureGrants`.

### 16c. Known gaps

- `InitializeUnitDecks` hands the persistent player deck to the **first** arcane unit on the board, not specifically the wizard. In a fight without the wizard, the first arcane companion plays the player's deck and its grants are ignored. Fixed in slice 12 (the Administrator), which audits every wizard assumption.
- Grants of dismissed or dead companions persist and keep their library entries.


## 17. Embassy: patrons, Broker the Compact, Patronage, Concordat (ruled by Magos 2026-09-29; built in slice 10)

### 17a. Ruling and counterargument

Both Embassy doctrines were blocked: Patronage on a patron list per court, Concordat on Broker the Compact (council Tier C, unbuilt). **Ruling: Broker the Compact ships automated now;** the interactive climax (council spec §6) comes later. The case against: the council spec makes the Compact the court game's skill ceiling, a negotiation you can fumble. Automated, it is a price in gold and three envoy-moons once a court is Trusted. Accepted as an interim; the mission's resolution is one function, so the interactive version replaces it without touching the rest.

### 17b. As built

| Piece | Content |
|---|---|
| **Patron list** | `CourtState.PatronCourtierIds` replaces the single patron (old saves migrate on load). Guild-wide slots: 1 per Embassy tier (T3 now holds 3; was unruled at 2). Seats per court: 1. |
| **Broker the Compact** (Embassy III mission) | Trusted, 3 moons, 300 gold (half from a field posting at the court's city). If the court is still Trusted when it lands, `CompactBrokered` is set for the timeline. At an archmage's court whose kingdom's corruption is within the archmage's `MaxCorruptionForUnite`, the Seat is **United** (the court path of council spec §10), with the Unite quest event and the seconded adept. Regent courts sign but have no Seat. Offered once per court. |
| Embassy T3 **Patronage** | A court may seat **two** Patrons, and the guild gets **one more** Patron slot. Every seated Patron puts their token card in the kingdom's parley deck. |
| Embassy T3 **Concordat** | Every court under the Compact sends soldiers to the guild's Hold the Line postings: **+3 a moon per court, 6 at most**, on top of the party's own cap, never against itself. Shown on the posting option and in the moon's line. |

- Embassy text cleaned: formal audiences, reduced Exposure and foreign dignitaries were never built and are gone. T2's fuller opening hand (5) is now named.
- Round-trip asserts: patron list, compact, legacy migration (`CouncilSaveAssert`).

### 17c. Known gaps

- The Compact Unites on Trusted standing without the sentiment check the expedition path uses (`CampaignState` sentiment 40). Intended: standing is the court path's gate.
- If Patronage lapses, a second Patron stays sworn but sits out of parleys, and the guild may be over its slot count until one is lost.
- The shard-access-without-alliance variant of the Compact is not built.


## 18. Stance finishers: the Proving Grounds' second half (ruled by Magos 2026-09-29; built in slice 11)

### 18a. Ruling and counterargument

**Ruling: one finisher per signature stance (10).** The case against: ten bespoke moves for stances a companion only gets at arc completion is a lot of content for a narrow audience, and a generic "spend all Edge, +2 damage per point" finisher would ship in one file. Rejected because a generic finisher is a stat, not a verb (principle 1): each finisher here extends its stance's own identity, so the Proving Grounds rewards having grown a companion into their signature.

### 18b. Rules

- A finisher is a maneuver with a `stance` (Data/Maneuvers, the signature stance id) and no weapon class. It shows in the technique tray while the **Proving Grounds** is chartered and that signature stance is **active**, whatever the weapon (an unclassed martial gets it too).
- Every finisher spends **all Edge, at least 5**. Proving Grounds needs Training Grounds T3, where the Edge cap is 6.
- Switching stance disarms an armed finisher; the resolve gate refuses one out of its stance.
- New maneuver effect keys: `status` (vulnerable, marked, suppressed; value = turns), `self_shield` and `ally_shield` (shield per Edge spent; allies beside the user), `all_adjacent` (Adjacent shape: every enemy beside the user).

### 18c. The ten

| Stance | Finisher | AP | Shape | Effect (E = Edge spent) |
|---|---|---|---|---|
| Feintwork (Fighter, Cunning) | **Killing Feint** | 2 | Adjacent | ATK + 2E; Vulnerable 2; Stagger |
| Oathwall (Fighter, Loyal) | **Oath Unbroken** | 1 | Self | You gain E shield; every ally beside you gains 2E |
| Openings (Fighter, Curious) | **Through the Gap** | 2 | Adjacent | ATK + 2E, ignores armor and chitin; Push 2 |
| Immovable (Fighter, Stoic) | **Anvil** | 2 | Adjacent | ATK + E; Stagger; you gain E shield |
| Avalanche (Fighter, Reckless) | **Landslide** | 2 | Adjacent, all beside you | ATK + E each; Push 1 |
| Killing Angle (Ranger, Cunning) | **Called Shot** | 2 | Range 5 | ATK + E; Marked 2 |
| Warding Volley (Ranger, Loyal) | **Curtain of Arrows** | 2 | Line 4 | ATK - 1 + E each; Root 1 |
| Read the Wind (Ranger, Curious) | **Wind's Eye** | 2 | Range 6, unmoved | ATK + 2E, ignores armor |
| Patient Shot (Ranger, Stoic) | **Long Patience** | 2 | Range 5 | ATK + 2E; Root 2 |
| Storm of Shafts (Ranger, Reckless) | **Hail of Shafts** | 2 | Line 3 | ATK + E each; Push 1 |

Stance riders still apply where they read a maneuver: Feintwork's +1 against Vulnerable, Openings' push +1, Immovable's shield after, Warding Volley's line +1, Read the Wind's range +1. The Edge discounts (Killing Angle, Patient Shot) do nothing to a finisher, which drains the pool.

### 18d. Known gaps

- `vulnerable` only matters to the Duelist and Feintwork riders and triggers; `suppressed` is read by nothing. Killing Feint keeps Vulnerable because Feintwork itself feeds on it.
- Numbers are starting values; the 2E single-target finishers at 6 Edge add +12 damage.


## 19. The Administrator and the Sally Port (ruled by Magos 2026-09-29: "yes, but last"; built in slice 12a)

### 19a. Counterargument

The pressure test (finding 5) put it plainly: with the wizard out of most fights, the player pilots decks that are a quarter their own design, in a game whose engine is the card draw. Two things soften it here. The wizard's absence covers **field dives only**; castle sorties, castle and campus defenses and district fights keep the wizard. And the summons is cheap (a reagent and two days), so a player who wants to fight in person pays in time, not access. Remote casting (12b) is the other half: the wizard's influence on fights they are not in. Confidence: moderate that the cost is right; the numbers are starting values.

Split: remote casting and The Hand are large enough to be their own patch (12b). 12a ships the absence, the summons and the Sally Port.

### 19b. As built

| Fight | Wizard on the board? |
|---|---|
| Castle sortie, castle defense, portal strike, district fight, debug fight | Yes, as before |
| Field party's dive | Only when **summoned**, or the fight is the wizard's own sortie (a shard guardian, an archmage's resolution), or no companion is able to fight |
| A posting's defense | No: the posted force alone |

- **Summon the Wizard** (expedition HUD, field dives, row eight): 5 splinters (the reagent) and **2 days** added to the dive, charged when it ends. The wizard then joins every fight for the rest of the dive (`SortieState.WizardSummoned`, saved).
- **Sally Port** (Teleport Sigil T3 doctrine, unblocked): the summons costs the reagent only, no days.
- The combat log says why the wizard is or is not on the board.
- A wizard coming from the campus comes whole; one summoned mid-dive carries the dive's wounds; the castle's carried HP is not touched by a field party's rests or deploys.

### 19c. Wizard assumptions fixed (audit)

- The persistent player deck went to the first arcane unit on the board, not the wizard. With the wizard absent, an arcane companion would have played the player's deck and lost its own and its signature spells. Now keyed on the wizard's id (closes §16c).
- School and attunement were set on board slot 0, which could be a companion. Now keyed on the wizard's id.
- Card predicates (caster on terrain, elements near caster) read the primary unit; they now read the active caster first.

### 19d. Known gaps

- The field party's pool HP still counts the wizard's base 20 (changing it is a balance call; not made).
- The wizard's gear still counts toward a field party's traversal wards.
- Companions' contributed cards live in the wizard's deck; with the wizard absent they are not in any deck.
- Posting defenses cannot summon the wizard; The Hand (12b) is their intervention.


## 20. Remote casting and The Hand (built in slice 12b)

### 20a. Rulings applied and counterargument

Handoff §4.5 and the pressure test (finding 6): remote spells never deal damage; the flag lives on signature spells; spend Essence rather than invent a budget. Built with one change: **whether a spell is castable remotely is derived from what it does**, not an authored flag, so it can never disagree with the card and needs no per-card authoring. The cost of that choice: a conservative allowlist refuses some harmless spells (anything using an effect type not on the list, including choose-one cards). Refusing a harmless spell is the safe failure; allowing a damaging one would break the hard rule. Confidence: high on the rule, moderate on the allowlist's coverage.

Budget: a per-fight count (1, 2 with The Hand) plus Essence in dives, rather than Essence alone, because posting and castle defenses happen outside any expedition and have no Essence pool.

### 20b. As built

- **The Lens** appears in the tray of any fielded ally when the wizard is not on the board. Press it, pick a spell from the wizard's own active deck (upgrades applied), aim it **from that ally** (range and sight are theirs). The ally spends nothing: no AP, no mana.
- **Where:** a field party's dive without the wizard (needs working Scrying Chambers, T1+; 2 Essence a cast). With **The Hand**: also a posting's defense, and a castle defense before the wizard arrives.
- **How many:** 1 a fight; **2 with The Hand** (Scrying Chambers T3 doctrine, unblocked).
- **What qualifies:** every effect in the half is on the allowlist: teleport, pull, move to tile, dash on oneself; rubble, imbued area and path, imbued tile without bonus damage, growth and entangle, phase tiles, hallowed ground, glyphs, etched wards, memorials; shield, armor, heal, temporary buffs, cleansing; armor removal, dispel, reading intent; conditions that do not tick damage (not dominated or geas). Composites (sequence, conditional, for-each) are judged by their parts. Targeting must be one the item path can aim.
- Left out on review because they hurt on their own: push and aimed push (collision), raise terrain (crush), a dash aimed at a unit, an imbued tile's bonus damage.

### 20c. Known gaps

- Glyphs and imbued hazards hurt whoever triggers them later; ruled acceptable (placement, not direct damage).
- `PlayerSession.IsOnExpedition` decides dive versus defense; if a run is ever abandoned without an end path, a later posting defense could read as a dive.
- The lens's spell list is read once per fight.

### 20d. The building spec is closed

Every doctrine in §4 is built: Scribe's Tower, Enchanter's Workshop, Teleport Sigil (Gate Network, Sally Port), Training Grounds (Levy Muster, Proving Grounds with finishers), Dissolution Chamber, Arcane Library, Courier Station, Undercroft, Scriptorum (Refinement, Dissemination), Scrying Chambers (Third Eye, The Hand), Embassy (Patronage, Concordat). Open work is content and tuning: blighted forms for the remaining buildings (§11e), school seats beyond the Crucible (§8d), deeds (§2c).


## 21. Blighted forms for every building, and two stance slots (ruled by Magos 2026-09-30; built)

Follows the close-out audit (`docs/archive/building_spec_closeout_audit_2026-09-29.md`), whose cleanup patch fixed the dead text and half-wired tiers.

### 21a. Blighted forms (level 2 only; overrun stops the building instead)

| Building | Form |
|---|---|
| Scribe's Tower, Enchanter's Workshop, Crucible, Teleport Sigil, Grand Hall | As §11c (Grand Hall: the latest charter past the seats goes dark) |
| Training Grounds | **Blood Drills**: martials start fights with +1 Edge; each maneuver costs 1 HP (never lethal) |
| Dissolution Chamber | **Hungry Vats**: disenchant pays x1.5, upgrades not refunded |
| Arcane Library | **Whispering Stacks**: research a moon sooner, lands as a random undiscovered card of the same school and rarity |
| Scriptorum | **Fevered Copying**: upgrades cost half, one upgrade per card per moon |
| Scrying Chambers | **Clouded Water**: twice the sites charted; 3 Essence drained at each fresh expedition |
| Courier Station | **Loose Lips**: Connections cards x2; each moon the least-trusting contacted court +1 Exposure |
| Undercroft | **Rotten Cellar**: +2 informants; +10% burn chance each |
| Embassy | **Tainted Gifts**: missions half gold; each landed mission +1 Exposure at its court |
| Armory | **Rusted Racks**: martials with weapon damage +1 attack; gear armor -1 |
| Dormitory | **Restless Sleep**: injuries mend twice as fast; -3 loyalty a moon while injured |
| Gatehouse Yard | **Open Gate**: +25% fuel or rations, -15% Hull or Health |
| Sanctum | **Profaned Lectern**: deck floor -2; the wizard's opening hand one card short |

Rulings: Magos accepted the softer Armory, Gatehouse and Sanctum forms over the first proposals (gear swaps, forced ambushes, a random first card). The campus card now names the building's own form. Numbers live in `BlightedForms.cs`.

### 21b. Stance slots

Ruled: five fielded stances was too many. Every martial holds **two** (the authored pair fills them); Training Grounds **T1 opens retraining** (forget one, learn another of their class); **T2 adds a third slot**; T3 is +1 AP and the doctrine. The signature stance is separate, so a martial fields at most 4. Combat fields no more than the slot count; an old save holding more shows the extras inactive.

### 21c. Known gaps

- Blood Drills' HP is not refunded when an armed reaction goes unfired.
- Rusted Racks reads the whole loadout's attack bonus, not only the weapon's, and stays after a Proving Grounds swap.
- A deck thinned under the Profaned Lectern falls below the floor when the blight lifts; the deck editor then asks for more cards (combat hydrates the deck regardless).
