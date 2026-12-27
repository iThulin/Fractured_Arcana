# Pressure test, Expedition v2 (Mobile Bastion / Field Party / Administrator)

**2026-09-21. Adversarial review of `docs/expedition_bastion_and_field_party_handoff_v1.md`.**
**Revision 2, same day: corrected against the working tree.** The first pass was
written from the project docs alone and got two findings wrong, because the repo
is a month ahead of them. Corrections are marked inline. Rulings taken since are
recorded in section 14.

Checked against: `single_world_refactor_v2.docx` sections 5 and 6,
`claude/expedition_window_sliding_v1.md` section 2, `docs/mobile_fortress_expedition_spec_v1.md`
(approved 2026-08-21, built through F8d), `claude/session_log_2026-07-21_lunation_deploy_cost.md`,
`docs/archive/campus_building_audit_2026-09-21.md`, `docs/convergence_finale_spec_v1.md` section 10,
`overworld_spell_system_v1_1.docx` section 5, `companion_item_systems_v2_1.docx`,
and the source on `main` at 88ab403.

---

## 0. The correction that comes first

**The handoff's "read first" list omits `mobile_fortress_expedition_spec_v1.md`.**
That spec was approved 2026-08-21 and built through F8d on 2026-08-24, and it
already shipped most of what the handoff proposes as new:

- **The wizard is already the Administrator.** Spec section 1: the wizard is
  never out there, they are at home directing through the lens and teleporting
  into fights by waystone. The handoff's headline change is live fiction.
- **Castle defense already exists.** Section 7.2: a ward objective with the
  Castle Heart as the ward unit, crew deploying alone, the wizard arriving at
  round 3, Wardroom and Waystone Focus reducing the delay.
  `CombatManager.CastleDefense.cs`, `CastleDefenseCompiler.cs`.
- **Steps are already fuel and party HP is already Hull.** `OperatingRange` 40
  is MaxFuel; `Hull` aliases `CurrentHP`.
- **Castle upgrades already exist**: `Data/CastleModules/*.json`, 8 launch
  modules, 2 slots and 3 for Tinker.
- **Abstracted travel partly exists**: Stride Orders F8a to F8d, including
  momentum and the exploratory march into fog.

**Two findings from revision 1 are withdrawn.** The claim that no castle crew
existed was wrong: the crew exists and staffs CrewStations (F4a). The claim
that no castle upgrade ladder existed was wrong: CastleModules is one, and it
is the right home for waypoint charges.

**One finding needs its numbers redone.** The supply-leash arithmetic in
section 1 below used `run_structure_v2` figures (25 to 35 steps, a 45 to 60
party pool) that Fuel and Hull superseded. The shape of the finding survives.
The magnitudes must be recomputed against MaxFuel 40 and MaxHull, and against
the S4.2 road exemption, which was not in the docs either.

---

## 1. The diagnosis is misattributed, and the remedy already partly exists

The handoff says the castle generates too much micromanagement because it
crawls at hex scale, and infers that the castle must stop being a hex-scale
actor.

Stride Orders (F8a to F8d) already made the castle a destination-commanded
actor: click a distant tile, A* over the real fuel cost, one simulated step at
a time at about 0.25 seconds per tile, momentum reducing burn by 1 from the
fourth consecutive step, halting on encounters, and F8d marching into fog on a
bearing when the goal is unknown. The player already gives orders, not joystick
inputs.

So the complaint needs a sharper target. If striding exists and the loop still
feels like micromanagement, the cause is something specific: halt frequency,
the POI path weight of plus 6 routing the castle around content, fuel
bookkeeping, or the ambush interception rate. Replacing stride with
strategic-scale movement discards momentum, blind march, POI weighting, ambush
interception and the fuel economy in order to fix a symptom nobody has located.

**Ask before building: what was the playtest running?** If it predates F8a to
F8d, the complaint may already be fixed on `main`.

Confidence: high that stride is the relevant prior art. Moderate on what is
actually failing, since I was not at the playtest.

---

## 2. The turn cost is a factor-of-eight contradiction (RULED, see section 14)

Handoff section 4.3 says `CalendarManager.AdvanceOnePhase`. Ruled 2026-07-21:
one deploy equals one lunation. `PhasesPerDeploy` was deleted from
`StrategicView`; `Deploy()` calls `AdvanceLunation()`. Eight phases per
lunation, twelve lunations per cycle.

**Per phase.** 96 turns per cycle. A Charted radius of 10 covers 331 tiles
(`1 + 3r(r+1)`, the same formula giving 469 at radius 12, which matches the
figure in `single_world_refactor_v2`). An 8-tile move leaves about 49.5 percent
of the new disc uncovered, so roughly 160 newly charted tiles per move. 96
times 160 is 15,360 against a 9,216-tile world: fully charted by about lunation
8, and the section 5 pacing keystone dies with the doomsday clock.

**Per lunation.** 12 turns. 12 times 160 is 1,920 tiles, 21 percent. Pacing
holds, but one turn equals one castle move plus one waypoint equals one POI per
lunation. Today a radius-12 window holds 469 times (187 POIs / 9,216 tiles),
about 9.5 POIs, of which a step budget reaches 3 to 6. That is a 3x to 6x cut,
measured against `convergence_finale_spec_v1` section 10, which budgets 22 to
32 deploy-equivalents and already calls twelve lunations tight.

Neither number works, so the two costs have to be decoupled. **Ruled: a
lunation buys one castle move plus K dives, K starting at 3.** Verified: 12
moves chart 21 percent of the world, and 36 dives against 187 POIs sits in the
same band as a radius-12 sortie's 3 to 6 per deploy.

Confidence: high.

---

## 3. Section 4.1 breaks the Discovery keystone and makes a live building worthless

`single_world_refactor_v2` section 5 defines **Charted** as terrain shape and
faction tint known, with POIs and fine detail *not* discovered, precisely so
the player reads a tint or a corruption bloom in partial dark and stages toward
it. Discovery is the reward; the strategic map is a treasure map mostly blank.

Handoff section 4.1 has the castle discover POIs across the Charted radius.
That inverts the keystone: POI discovery becomes a free, riskless byproduct of
movement. Handoff section 8 instructs the next session to respect that same
keystone, so the document contradicts itself three sections apart.

Collateral: **Scrying Chambers** is the only campus building touching
exploration (campus audit section 3), and its value is `revealPoiCount` of 2,
3 or 4. A castle move under 4.1 discovers 331 times 2.03 percent, about 6.7
POIs, free. The tier-3 building becomes worse than standing still, in the same
month the campus was audited for having too few meaningful choices.

Fix: Charted reveals terrain and tint only; POI discovery happens in the
Explored core, or stays the Scrying lever it already is.

Confidence: high.

---

## 4. The signature pool collides with the shipped save schema (RESOLVED in code)

From `GuildSaveData.cs` and `PlayerDeckService.cs`: upgrades are per owned copy
(`OwnedCard.TopTier` / `BotTier` / `Grafts`, keyed by `InstanceId`); the deck is
`ActiveDeckInstanceIds` with MinDeckSize 10 and MaxDeckSize 20;
`UnlockedCardBlueprintIds` is a separate discovery set.

The handoff says "the player's combat deck IS the pool, alias it rather than
creating a new object." Three collisions:

1. **Propagation needs blueprint-level upgrade state.** "Refined Emberlash
   propagates to every wizard" has no referent when the player owns two
   Emberlash instances at TopTier 0 and 2.
2. **Aliasing caps the pool at 20 and floors it at 10**, so every card added so
   an ally can slot it bloats the player's own draws. A pool wants breadth; a
   combat deck wants tightness.
3. **Lending is undefined**: by blueprint (both draw it, the ally's copy has no
   upgrade identity) or by instance (the player loses it from their deck).

Resolved as three tiers, built 2026-09-21: collection (`OwnedCard`) to a
bounded signature pool (`SignaturePoolState`, carrying the pool-level upgrade
record) to the player's active deck (unchanged). Bounding the pool is the point;
an unbounded one is the collection under a new name, and granting a slot out of
it costs nothing.

Confidence: high.

---

## 5. Player expression in a companion fight is two or three cards

Slots 3 to 5 with a rarity budget of 8 and rare at 3 buys two rares and two
commons, or one rare, one uncommon and three commons. Against MinDeckSize 10,
that is roughly a quarter of an ally's deck.

So about 90 percent of combats would be piloted with a deck that is about 25
percent the player's design, in a game whose one-line description is "a
roguelike tactical combat game using a card draw system as the primary engine."
The handoff's section 7 calls this "identity shifts partway from spellcaster to
manager." That undersells it.

This is a taste call, not an error. Darkest Dungeon and XCOM are real answers.
But make it deliberately, and note that the compensations (remote casting, slot
granting) sit at steps 7 and 8 of 10. Solo projects stop at step 6, and steps 1
to 6 ship the loss with none of the gain.

If the tinkering is meant to be felt in every fight, slot count and budget are
the two numbers to raise.

Confidence: high on the arithmetic.

---

## 6. Remote casting duplicates a system that is already built

`overworld_spell_system_v1_1.docx` specifies Essence: a per-expedition pool
(base 10, costs 2 to 5, plus 3 at Rest, full at Outpost, plus 1 on Arcane
Ground, plus T on corrupted tiles), a six-category effect taxonomy with danger
tiers, and guardrails G1 and G4. It is implemented:
`Scripts/Systems/Overworld/Spells/OverworldSpellManager.cs` is 1,330 lines, with
`GrimoireState` serialized on `CycleState`.

Handoff section 4.5 invents a parallel budget "gated by Scrying Chambers tier
and wizard campus actions." Two resource models for one fiction. Merge them:
remote casts spend Essence, and the Scrying tier modifies the pool. Keep
`CastableRemotely` as a marker.

Note that stride already seals the Grimoire while marching, which is a tuned
interaction worth preserving rather than rebuilding.

Confidence: high.

---

## 7. The waypoint carried four lifetime timers, and one is the disease

`Charges`, `ExpiresAtPhase`, `ExpiresAtLunation`, cycle exhaustion, plus
`RegenLunations` on harvestables.

Expiry is the wrong one. A timed access token that rots is the canonical
generator of "do the chore before it expires," which is the compulsion the
redesign exists to remove. It turns every castle move into a debt the player
must service before the calendar eats it.

Built accordingly: the schema carries `ExpiresAtLunation`, defaulting to 0
meaning never, and no behaviour reads it until ruled. If waypoints later feel
too abundant, cap how many can exist at once. A cap is a strategic choice; a
timer is a chore.

Confidence: high.

---

## 8. Charges: corrected

Revision 1 said no castle upgrade system existed. **Wrong.** `CastleModules`
is the ladder: 8 modules, 2 slots and 3 for Tinker, JSON-driven like buildings,
aggregating through the same pass as building run-bonuses. Ruling 6 has a real
home, and a "Waystone Conduit" style module granting plus 1 charge is a small,
data-only addition.

What stands from revision 1: at base, `Charges` is 1 and `Modifiers` is
stubbed, so the Path of Exile comparison ships inert. A one-charge, affix-less
waypoint is an expedition with a bookkeeping object attached. If the PoE feel
is the point, ship affixes in v1 and let POI tier contribute; if it is not,
drop `Modifiers` and let the POI simply be exhausted after one dive.

Confidence: high.

---

## 9. Castle crew: withdrawn

Revision 1 said the claim "the crew already exists" was unverified. It is
verified and true. `CrewStations.cs` defines five stations (Helm, Furnace, Lens
Room, Quartermaster, Wardroom) with `AutoAssign` and `Compute`, effects scaling
off the K4 loyalty ladder, best-in-slot by archetype. Fortress spec section 5:
"the active party IS the crew." Castle defense is built. Ruling 4 rests on
solid ground.

**The real problem is the opposite one, and it is arithmetic.** The handoff
takes those same companions out of the engine room to form a walking field
party. `MaxPartySize` is 2 at baseline (`BuildingEffectApplier:108`), growing
only through Grand Hall tiers, against five crew stations. You cannot staff a
crew and field a party from two to four companions. Either party-size growth
funds both rosters, or the crew shrinks to the stations that matter.

This blocks step 4, not step 1.

Confidence: high.

---

## 10. Economy: sinks before sources, and a self-contradiction

Campus audit section 5A: `MaterialEarned` is never incremented anywhere in
play, and materials start at a placeholder 10,000. Handoff section 4.7 proposes
equipment wear as "a natural material sink." A sink on an unfed currency is a
no-op for 10,000 units and then a wall. Source first.

The handoff also contradicts itself: section 8 says the economy must bind
before any new building ladders, while section 4.3 adds a campus building for
`MaxFieldParties`.

Separately, `companion_item_systems_v2_1.docx` section 3 says items are mostly
broken pending migration of `PassiveTag` dispatch onto the U3 trigger bus. A
per-party equipment UI on that layer is UI over rot. Worth knowing: it is also
unnecessary, because `ArmoryData.Loadouts` is already keyed per companion id,
so equipment follows the person into whichever force they join. A party needs a
roster and consumables, not an equipment container.

Confidence: high.

---

## 11. The turn structure is not one

One castle and one party acting in sequence, with no shared constraint, is a
checklist. Alternation is interesting only when the actors limit each other.

The constraint is in finding 1: **the castle is the party's supply anchor and
extraction point, and it cannot move while the party is out.** That gives, for
free: parking as the real strategic decision (the handoff's own mitigation for
"the castle becomes a cursor"), the leash as a mechanic rather than a bug,
castle attacks that land while the party is away, and a castle range that means
something, namely how far you reposition between dives.

This is the one addition I would argue for rather than against.

---

## 12. Build order: the compensation ships last

Steps 1 to 6 remove the player from combat. Steps 7 and 8 give back the
signature slots and remote casting meant to make their tinkering felt. That
order guarantees the most likely half-finished state is the worst game.

Move remote casting up to just after the loop gate. The Administrator framing
costs nothing to establish as fiction long before it is mechanical, so the
wizard's removal from the party should be the last structural change, not among
the first.

---

## 13. What to keep unchanged

- Abstracting overland travel. Right, and mostly already there as stride.
- Harvestable POIs regenerating (ruling 7), the cleanest of the eight.
- `CastableRemotely` as a flag rather than a separate pool (ruling 2), on Essence.
- The point budget over per-rarity caps (ruling 3), with the numbers raised.
- "Remote spells never deal damage." A good constraint that will generate
  better cards than a damage-allowed version.

---

## 14. Rulings taken, 2026-09-21

| Question | Ruling |
|---|---|
| Split the forces, or keep the crew? | **Split.** The castle parks and becomes a waypoint; the field party travels to known waypoints: cities, shard zones, built waypoints. |
| What does a lunation buy? | **One castle move plus K dives**, K starting at 3. |
| Supply anchors during a dive | **Rework the leash**, rather than adding the dive target to the existing anchor list. Redo against Hull and MaxFuel, not the retired party-pool numbers. |
| Build order | Handoff steps 1 to 4 as written. |

Step 1 is built: see `claude/session_log_2026-09-21_expedition_v2_step1_data_layer.md`.

Still open: which building grants extra field parties; how party size funds two
rosters (finding 9); which module grants waypoint charges; the leash rework
itself; whether waypoint expiry is ever switched on.
