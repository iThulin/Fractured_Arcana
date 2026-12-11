# Fractured Arcana — Combat Card Audit v1

*Final design pass before the first full-scale playtest. Written 2026-07-29 against
the live card pool (172 cards: 163 ready, 9 wip), the eight starter decks, the
attunement implementations, and the U3e playtest findings. All counts and rates in
this document were computed from the card JSON, not estimated; where a judgment is
mine rather than measured, it carries an explicit confidence tag.*

**How to read this:** §1 is the pool at a glance. §2 is the five structural findings
that matter more than any individual card. §3 establishes the game's implicit rate
contract and lists every card above or below it. §4 is the school-by-school deep
dive (archetypes, holes, strong, weak, misfits). §5 is the archetype matrix. §6 is
the concrete change list — additions and alterations. §7 is what to measure in the
playtest to confirm or kill each flagged item.

---

## 1. Pool at a glance

| school | cards | ready | curve shape (ready halves) | Reflex share | requires-gated |
|---|---|---|---|---|---|
| Adept | 23 | 22 | very low — 29/44 halves at 1m, 6 at 0m | 45% | 4% |
| Arcanist | 21 | 20 | mid-heavy — 18/40 at 2m | **5%** | 0% |
| Chronomancer | 23 | 21 | mid — 17/40 at 2m, 10 at 3m | 43% | 0% |
| Druid | 21 | 20 | mid — even 1–3m | 30% | **37%** |
| Elementalist | 21 | 20 | top-heavy — 6 halves at 4–5m | 48% | 2% |
| Enchanter | 21 | 20 | low-mid — 18/40 at 1m | 23% | 0% |
| Necromancer | 21 | 20 | low-mid | 33% | **50%** |
| Tinker | 21 | 20 | low-mid | **13%** | 0% |

Role coverage across ready halves (flat damage / scaling damage / AoE-ish / hard
control / soft control / mobility / defense / heal / summons / mana econ / draw-selection):

| school | dmgF | dmgS | AoE | hardC | softC | mob | def | heal | summ | mana | draw |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Adept | 9 | 2 | 7 | 2 | 5 | 5 | **13** | 2 | 1 | **8** | 6 |
| Arcanist | 11 | 5 | 2 | **0** | **0** | 1 | **1** | 0 | 7 | 2 | 3 |
| Chronomancer | 5 | 1 | 4 | 5 | 8 | 4 | 3 | 0 | 1 | **0** | 6 |
| Druid | 0 | 5 | 1 | 7 | 7 | **0** | 4 | 3 | 7 | **0** | 3 |
| Elementalist | 16 | 5 | **20** | 4 | 11 | 3 | 10 | 0 | 3 | 2 | 1 |
| Enchanter | 1 | 1 | 1 | 4 | 7 | 5 | 2 | 0 | 1 | **0** | 2 |
| Necromancer | 10 | 4 | 5 | 1 | 4 | 4 | 2 | 2 | 7 | 2 | 5 |
| Tinker | 3 | 4 | 2 | 2 | 0 | 3 | 5 | 0 | **12** | **0** | 3 |

(Elementalist mobility corrected to 3: Gale Leap plus the two imbue-path walks.
Druid's heal count of 3 includes its two harvest-heal halves.)

The asymmetry is mostly deliberate and mostly good — these are eight genuinely
different games. The specific cells that are problems, not identity, are covered in §2.

---

## 2. The five structural findings

### S1. Tinker has no upgrade tiers — on any card. (Highest-impact finding.)

All 21 Tinker cards have **zero** authored upgrade nodes. Every other school
averages 5–7 tiers per card (Adept 5.0, everyone else ~7.0). This is not just a
content gap; it disables two whole systems for one school:

- **Channeling does nothing.** `CanChannel` casts the *next upgrade stage* for +1
  mana; with no stages, the Shift-drop silently falls through to a normal cast.
- **The CardUpgradeScreen / campus progression loop has nothing to sell a Tinker.**
  A Tinker run cannot spend its meta-currency on its own deck.

For a playtest measuring run-length power progression, Tinker will read as flat and
falling behind by mid-run **regardless of its base-card tuning**, and any balance
conclusion drawn about Tinker cards from that playtest will be confounded.
**Recommendation:** either author T1 (both-halves) tiers for the ~10 most-drafted
Tinker cards before the playtest (T1 is the cheap, formulaic tier — numbers up), or
explicitly exclude Tinker from the playtest's progression questions and say so in
the guide. Confidence this is the pool's biggest structural gap: **high**.

### S2. Cards whose text still lies

The scry/choice sweep fixed the big ones, but two ready Arcanist halves remain
stand-ins, admitted in their own effect-class comments:

- **Spell Stitch / "Arcane Drift"** — "Move 1 tile per spell cast" **does not move
  you.** It grants the armor rider only (`move_per_spell_cast` has no movement
  implementation). This is the worst remaining lie because movement is why you cast it.
- **Spell Fracture (top)** — "+1 charge per unique keyword" grants a **flat**
  amount; keywords are not counted.

Also inherited from earlier passes and still true: Living Spell's construct
"auto-cast AI needs unit-side integration" (it summons a statted body that attacks
but does not cast its bound spell), and `RegisterSummonHandler` wires neither
`OnDied` nor `OnStruck` — **Riposte/thorns are silent on spirits, constructs and
wildlife**, which quietly under-rates every retaliation card against summon-heavy
enemy rosters. Fix or reword before the playtest: testers report "bugs" for text
mismatches, and those reports will bury the balance signal you actually want.

### S3. Sustain is nearly absent, and card economy is concentrated in one school

The entire ready pool contains **seven** healing halves (Adept 2, Druid 3 counting
harvests, Necromancer 2). Four schools cannot heal at all; five cannot gain mana at
all (Chronomancer, Druid, Enchanter, Tinker at literally zero; Elementalist at ~2
trickles). Meanwhile Adept holds **8 of the pool's 14 mana-gain halves and 6 of
its 10 ready zero-cost halves**, topped by **Vein Tap: 0 mana, gain 3** — strictly
a Dark Ritual. Two consequences:

1. **The U3e denial keys hit schools unevenly in a way that will read as school
   imbalance.** `tithe_aura` prices your curve; a school with zero mana econ
   (Chronomancer, Enchanter, Druid) has no lever against it, while Adept shrugs.
   `hand_cap` does the same against the low-draw schools (Elementalist: **one**
   selection half in 40).
2. If between-fight healing is meant to carry all sustain (campus/rest loop), that
   is a legitimate roguelike design — but then Necromancer's in-combat drain
   package is a *large* hidden advantage across a long run. Attrition across
   3+ fights per rest is the thing to measure (§7).

### S4. Conditionality asymmetry — Necromancer 50%, Druid 37%, everyone else ~0%

Half of Necromancer's halves and a third of Druid's are gated on board state
(memorials/spirits, living ground). That IS the identity, and kills seeding
memorials plus The Price of Knowing make Necromancer's bootstrap real. But the
draw-order failure mode ("my whole hand needs a board I don't have yet, turn 1")
now has a systemic mitigation — the opening-hand sculpt — and these two schools are
the reason it should stay on for the playtest. Druid's version is harsher: growth
takes a turn of setup *and* enemies can stand off it; Druid also has **zero
mobility halves** (see §4). Confidence the gating is right in principle: high.
Confidence the turn-1 experience is acceptable without sculpt: low.

### S5. Name collisions and near-duplicate cards

Four base-half name pairs collide: **Cataclysm** (Adept top / Primordial Surge
bottom), **Convergence** (new Elementalist top / Tectonic Shatter bottom),
**Sidestep** (Adept / Chronomancer), and — same school, worse — **Hollow Step**
twice in Necromancer (Grief Strike bottom and Price of Knowing bottom, with
*subtly different* draw triggers: "pass through or end on" vs "end on"). Thirty-two
upgrade names collide cross-card (Shockwave ×3, Eye of the Storm, Oracle, Sanctuary,
Total Recall, Marionette…), and Ragnarok reuses "Eternal Flame" and "The End" at
multiple tiers of the *same card*. Functional near-duplicates: Tinker **Wire Trap**
≈ Enchanter **Runic Trap**; Adept **Siphon** ≈ Necromancer **Necrotic Surge** (the
Necromancer one is better *and* cheaper *and* Reflex — see §3); Chronomancer
**Misdirection** overlaps Enchanter **Maze of Mirrors**' job. None of this breaks
code (blueprint ids disambiguate), but in a playtest it produces mislabeled
feedback ("Sidestep is weak" — which one?) and dilutes school voice. One renaming
pass is cheap; do at least the four base-half collisions and Necromancer's
internal duplicate.

---

## 3. The rate contract, and every card off it

The pool has an implicit vanilla contract, visible when you line up all
unconditional flat-damage halves (§ data: all 163 ready cards):

- **1 mana, Studied, range 5–6, single target ≈ 4 damage** (nine halves sit exactly here).
- **2 mana ≈ 5–6 damage plus a rider**, or ~7 with a resource hook.
- **Reflex speed costs roughly 1 damage** of rate (Frost Shard 4 vs Focused Strike 6).
- **AoE at 2–3 mana ≈ 2–5 per target**, radius 2–3.
- **1 turn of single-target hard control ≈ 2 mana** (Delay Rune, Lag, Shock Net + rider).

That contract is coherent. These are the outliers, with verdicts:

### Above rate (nerf candidates, in priority order)

1. **Chain Lightning (Elementalist, 2m): 12 total damage** (6 + 3 + 3), range 6,
   no condition. Best multi-target rate in the pool by ~2× at its cost; the next
   2m card deals 7 with a resource hook. It is also in the **starter deck ×2**.
   Every Elementalist playtest game will be warped around it.
   → 6+2+2 (10 total), or make the chains require a Storm tile in the path.
   Confidence over-rate: **high**.
2. **Vein Tap (Adept, 0m): +3 mana.** Pure acceleration with a relevant bottom
   half. Enables Gambit→Desperate Measure nuke turns out of the *starter-adjacent*
   school. → +2 mana (Reserve already sets the 0m = +2 precedent), or cost 1.
   Confidence: **high**.
3. **Necrotic Surge (Necromancer, 1m, Reflex): 5 damage + heal half.** Beats the
   1m Studied baseline while being Reflex with lifegain, in the starter ×? (it is
   the bottom of Call to Purpose — drafted, not starter). → 4 damage, keep the
   heal. Confidence: **medium-high**.
4. **Sap (Enchanter, 1m): 5 damage + steal a buff**, range 6. Over-rate in the
   school with the *least* damage — which is exactly why it will be auto-included
   in every Enchanter deck and flatten the school's texture. → 4 damage.
   Confidence: **medium** (school needs some damage; see §4 Enchanter).
5. **Cascade Bolt (Arcanist, 2m): 7 + 1 charge + conditional chain 3.** The best
   2m rate with upside; starter ×1. Watch rather than pre-nerf — Arcanist pays for
   it in fragility. Confidence over-rate: **medium**.
6. **Focused Strike (Adept, 1m): 6 damage at range 3.** The range discount is a
   real cost on a hex board; probably correct, but it defines the ceiling — nothing
   else at 1m should exceed it. Watch. Confidence fine-as-is: **medium**.
7. **Flash Freeze (Elementalist, 3m): 4 AoE damage + freeze ALL enemies within 3
   for a turn.** Mass hard control plus damage at 3 mana. Its twin (Firestorm, 5
   AoE + imbue) is fair, which says the freeze rider is priced at ~1 damage — mass
   freeze is worth far more than that against 4+ enemy packs. → radius 2, or
   damage 2, or 4m. Confidence: **medium-high**, scales with enemy count.
8. **Maze of Mirrors (Enchanter, 3m):** four 2-HP taunt bodies that eat one
   single-target enemy action each, minimum. Against melee-heavy rosters that is
   4 actions for 3 mana. Watch vs. AoE-capable rosters. Confidence: **medium**.

### Below rate (buff/rework candidates)

1. **Eruption (Elementalist, 2m): 5 + imbue one tile** — strictly sad next to its
   own school's Frost Lance (7 conditional-free at 2m) and Chain Lightning.
   → 6 damage, or imbue target + ring at base.
2. **Magic Missile (Adept, 1m): 4 vanilla** — fine as the teaching card, but its
   bottom (Spread, 2 AoE) is also floor-rate; the card as a whole is the weakest
   pick in its school. Acceptable for a starter common. Leave.
3. **Adept Cataclysm (4m): 4 AoE including allies** — the pool's worst rate
   *unless* Aftershock (bottom) converts kills to mana. As a self-combo card it is
   defensible; as a Rare it under-delivers. → 5 damage, or radius 4. Confidence
   under-rate: **medium**.
4. **Conduit Feedback (Tinker, 2m): 2× constructs, max 10** — needs a 5-construct
   board (the cap) to hit rate. → 3× constructs max 12, or cost 1. Confidence: **high**.
5. **Thermal Vent (Elementalist, 1m):** destroying your *own* Fire tile
   anti-synergizes with every burn payoff in the school's upgrade tree; the mana
   refund doesn't cover the tempo of having imbued the tile. Niche by design, but
   currently a trap pick. → also triggers on *enemy-created* fire, or gain 2 mana.
6. **Dispel Walk (Enchanter, 1m):** value scales with enemy buff frequency, which
   in the current bestiary is low (U3 rosters buff rarely). Fine card, wrong
   meta; watch and buff only if the bestiary stays buff-light.
7. **Written in the Stars (Chronomancer, 3m): 14 AoE two turns later** — the delay
   is the cost and Fast-Forward is the payoff loop; the *rate* is fine, the risk is
   it being unplayably slow in 3-turn fights. Measure average fight length first (§7).

### Economy outliers

- **Archmage's Gambit (Adept, 3m): draw 3 + gain 3 mana − 5 HP** with **Desperate
  Measure (2m): 2× hand size** on the same card is a self-contained combo kill
  (hand of 5 → 10 damage; with Arcane Sight, more). The neutral school owning the
  cleanest burst package is backwards (§4 Adept). Confidence: **medium-high**.
- **Mana Conduit (Arcanist, 0m): +2 mana this turn +1 charge** — right by the
  Reserve precedent, but note it makes Arcanist the *second*-fastest school, which
  fits combo identity. Leave.

---

## 4. School deep dives

Format per school: identity & engine → archetypes actually supported → holes →
strong / weak → misfits → starter deck verdict → changes.

### 4.1 Adept — "the textbook", and currently also the best combo school

**Engine:** none (`InitializeAttunement → null`). Correct for the teaching school.
**Archetypes:** (a) tempo toolbox — cheap answers at every slot; (b) mana-ramp
value (Reserve/Vein Tap/Spark/Reconnoitre/Farsight into big Gambit turns);
(c) sleeper burst — Gambit + Desperate Measure + Vein Tap is a real OTK line.
**Holes:** nothing structural — by design it has a little of everything (13 defense
halves, the pool's best economy, draw, pushes, a ward, a glyph). Its "hole" is a
ceiling: no scaling engine, which is correct.
**Strong:** Vein Tap (§3), Focused Strike, Iron Will (5 armor Reflex + full
cleanse bottom is the best defensive card in the pool at 2m/1m — confidence medium).
**Weak:** Magic Missile (fine), Study Ward vs Ward redundancy (two nearly identical
4-shield Reflex halves — merge candidates).
**Misfits:** **Cataclysm/Aftershock** (friendly-fire AoE + kill-economy reads
Elementalist/Necromancer; it exists so Adept has a Rare, but it teaches the wrong
lesson in the teaching school), **Siphon** (5 drain — Necromancer's lane), and the
burst package itself: the *neutral* school should not have the pool's cleanest
kill combo. **Recommendation:** cap the school's explosiveness (Vein Tap → +2) and
consider swapping Cataclysm's top for a big *defensive* Rare (mass ward) — the
school's actual identity peak.
**Starter:** excellent — curve, roles, and two teaching moments (aimed Force Push,
now Appraise when promoted). No changes.

### 4.2 Arcanist — glass combo engine, all gas, no brakes

**Engine:** Charge (cap 6, overflow→draw), spells-cast-this-turn counter, no decay.
**Archetypes:** (a) charge burst (Barrage / Overcharge / Disintegrate / Lash);
(b) storm — spells-per-turn payoffs (Surge ×2, Conduit, Replicate, Convergence,
Echo); (c) artifacts/constructs (Nexus, Prism, Living Spell, Singularity Crystal,
Magnum Opus). Three real, distinct archetypes — the pool's best-differentiated school.
**Holes:** **zero hard control, zero soft control, one defense half (4 shield),
zero heal, 2 Reflex halves.** It cannot interact with the enemy turn at all. That
is a legitimate glass-cannon statement, but the U3 enemy work (reaction windows,
intents) is content Arcanist structurally cannot play with; and against
`overdraw_ward` / `action_tax` style denial it has no second axis. 
**Strong:** Cascade Bolt (§3), Spell Weave (2m: 5 dmg + next spell −1 and +2 —
a storm enabler at positive rate), Omniscience (ready, Legendary: draw-your-deck
turns with Apotheosis granting 3-cost spells Reflex speed is the pool's most
likely degenerate loop — watch hard).
**Weak:** Spell Fracture (keyword stand-in, §S2), Arcane Drift (does not move,
§S2), Living Spell (auto-cast AI missing → a vanilla body for 2m + a card).
**Misfits:** Mana Vortex (zone control is Enchanter texture, but acceptable as
"arcane terrain"). Nothing to move.
**Starter:** good curve, functioning charge loop from turn 1. Fine.
**Changes:** fix the two §S2 stand-ins; give the school exactly ONE Reflex
defensive common (see §6 additions) so enemy-turn content isn't a spectator sport
— one, not more; fragility is the identity.

### 4.3 Chronomancer — tempo control, and a possible lockdown problem

**Engine:** Foresight (cap 4, burst = free Reaction at full bank; bank pays
Reflex costs during enemy phase). Playtest-proven note: the old Instant-discount
fed the bank back — already retired.
**Archetypes:** (a) scheduling (Written in the Stars, Grand Design, Time Walk,
advance/fast-forward, now Foretell); (b) stack judo (Hasten/Hinder, Inversion,
Undertow, Misdirection, Riptide); (c) action economy (Tempo Shift, Accelerando,
Sovereign, extra turns); (d) postpone denial (Lag, Delay Rune, Drag, Hinder).
**Holes:** 3 defense halves, no heal, **zero mana economy** (worst tithe_aura
victim), light direct damage by design (5 flat halves).
**The flag: postpone stacking.** `PostponedTurns +=` across Lag (2m), Hinder (2m),
Delay Rune (2m), Drag (2m), Borrowed Seconds rider… against a SINGLE boss, ~2 mana
per stolen turn with no diminishing returns is a chain-stun that trivializes solo
encounters. Nothing in the code caps it. **Measure §7; likely needs a
diminishing-returns rule** ("a unit cannot be postponed twice in the same round" or
escalating cost). Confidence problem exists vs solo bosses: **medium-high**.
**Strong:** Chronostasis (3m mass skip-turn — same class as Flash Freeze but
Legendary-gated, fine), Temporal Sovereign, Accelerando.
**Weak:** Decoy of Hours (3m for a 10HP taunt is under Maze of Mirrors' rate),
Afterimage (half-value echo of *last* spell in the lowest-damage school — its
payload is usually 3 damage; it wants to echo *any* spell, see §6).
**Misfits:** Undertow/Riptide's water naming is Elementalist-flavored (cosmetic);
Misdirection duplicates Enchanter texture (acceptable — time-trickery framing).
**Starter:** fine — 6 draw-selection halves, teaches the bank. Weak damage means
long fights: measure starter TTK (§7).
**Changes:** postpone cap rule; Afterimage retarget; rename Sidestep.

### 4.4 Druid — the board engine, immobile in a game about tiles

**Engine:** Wilding (cap 4, decays 1/turn, Riot at 4). The only decaying bank —
forces cadence, good.
**Archetypes:** (a) growth→thornlash scaling damage; (b) living-ground summons
(Wolf/Boar/Bear/Crows); (c) root-and-hold (7 entangle halves + Holds); (d) harvest
convert-board-to-value (heal/draw, now selection). Coherent and unique.
**Holes:** **zero mobility** (only school at 0), **zero flat damage** (all damage
is growth- or push-scaled), no mana econ. The mobility hole is the real one: the
school that most needs to stand in the right place is the only one that cannot
reposition, and the U3 rosters include ranged casters and skirmishers that simply
leave the wood. Rooting enemies is Druid's answer on paper — but every root is
"enemies **on living ground**", so a kiting archer never touches the engine.
**Strong:** Heart of the Wood (Bear 24/7 + Wolf 12/5 + thicket at 5m is the best
big-mana body pile in the pool), The Wild Wakes, Bramble Guard (1m: 6 armor + root
adjacency — over the 1m defensive rate; watch).
**Weak:** Creeping Thorn base 3 (+2/stage) — turn-1 rate is under contract until
stage 2 exists, which is the accepted deal, but paired with zero mobility it makes
the first two turns of every Druid fight passive. Spores (2m, poison-only) is slow
vs the same-cost Hexweed which also seeds.
**Misfits:** none serious — Gore/Thrash push-damage is wild-force flavored and now
aimed.
**Starter:** the riskiest starter in the pool: 0 mobility, 0 flat damage, 5 of 10
cards want living ground that doesn't exist on turn 1. Sculpt helps; still expect
the worst turn-1/2 experience. **Measure it** — if it reads as bad as it looks on
paper, promote The Wood Provides (wip) into the starter and/or add the §6 mobility
common.
**Changes:** one mobility common ("grow toward the wood" teleport-to-living-ground
— on-theme, board-conditional, see §6); consider letting entangle work off-ground at
reduced duration, or give ONE root that doesn't require living ground.

### 4.5 Elementalist — the damage school, out of gas by turn 4

**Engine:** per-element attunement (threshold 1: +1 dmg, 2: auto-imbue, 3+:
bursts at 4). Rewards mono-element discipline; multi-element cards (Worldshaper,
Primordial, Avatar) sit on top.
**Archetypes:** (a) fire aggro/burn-via-upgrades; (b) ice control (all 3 base
freezes live here); (c) storm displacement (pushes, Chain Lightning); (d) stone
fortress (armor stacking, pillars, Colossus); (e) multi-element capstones. Five
lanes — the widest school, arguably 1–2 lanes too wide for 20 cards (each lane is
~4 cards deep, so drafting a coherent element is luck-dependent; **medium** concern).
**Holes:** **one selection/draw half in the whole school** (Elemental Read) and ~2
mana trickles. The heaviest top-end (6 halves at 4m+) with the least card flow:
this school gasses out. Under `hand_cap` or `redact` enemies it has no recovery
axis. Also zero heal, and its "defense" is armor-stacking which enemy `pierce`-type
keys (if/when added) will invalidate wholesale.
**Strong:** Chain Lightning (§3 #1), Flash Freeze (§3 #7), Avatar of Elements
(3-turn transform with trails is the best Legendary body of work), Frost Lance.
**Weak:** Eruption (§3), Thermal Vent (§3), Static Field (crossing-damage
depends entirely on enemy pathing AI honoring storm tiles — verify the AI actually
path-penalizes them, else it's a dead card; **unknown**, flagged for test).
**Misfits:** none — the school is internally coherent.
**Starter:** zero card flow (the only starter with no draw/selection role at all)
and ×2 Chain Lightning. It will play as: dump hand, top-deck, win-or-stall on
whatever flips. → swap one Chain Lightning for Worldshaper-adjacent or (better)
promote Elemental Convergence when it leaves wip; at minimum expect and measure
the gas-out.
**Changes:** Chain Lightning and Flash Freeze per §3; add one 1m cantrip-style
element card (§6).

### 4.6 Enchanter — the trap web, waiting on enemy AI to opt in

**Engine:** Weave (glyphs +1 dmg @1, +1 turn @2, silence-Named @3, auto-Name @4).
**Archetypes:** (a) glyph engine (prepare/link/cascade/network/rearm); (b) forced
movement onto glyphs (Compel, Charm Drift, Phase Shift, pull-to-glyph); (c) Naming
denial (Chains, Geas, Tithe, Dominion, Sovereign Will); (d) ward/buff zones.
**The school-level risk is not a card — it's a dependency:** nearly everything
keys off enemies *entering tiles*. If enemy movement AI does not meaningfully
interact with glyphs (walk into them under compulsion, path around known ones),
the school's floor and ceiling both collapse to whatever Sap and the pull cards do
alone. The forced-movement package is the school's own answer — which makes
**Compel/Charm Drift auto-includes** and everything else conditional on AI
behavior. This is the playtest question for the school (§7). Confidence in the
diagnosis: **high**; in the outcome: unknown until played.
**Holes:** 1 damage half (Sap), 2 defense halves, no heal, no econ. Time-to-kill
will be the pool's slowest unless glyph chains connect.
**Strong:** Sap (§3), Glyph Network (T-chain: with 4+ glyphs it's the school's
real nuke), Maze of Mirrors (§3), Mana Tithe (vs caster-heavy rosters).
**Weak:** Dispel Walk (§3 — bestiary-dependent), Mirror Ward (enemy spell
frequency dependent; vs the mostly-physical U3 rosters it's often blank).
**Misfits:** Phase Shift is Chronomancer-flavored but earns its seat via
glyph-trigger; Wire Trap (Tinker) is the invader — see Tinker.
**Starter:** 1 damage half. It must win through Runic Trap ×2 + Compel ×2 loops
from turn 1 — the purest test of the AI dependency. Keep as is *because* it is the
test.
**Changes:** none pre-playtest beyond Sap to 4; the school's fate is an AI
question, not a card question.

### 4.7 Necromancer — the attrition economy, and the pool's best-built school

**Engine:** Grief (cap 4, decay 1/turn, Flood at 4) + memorials as a second,
board-visible resource with sources (deaths, Price of Knowing, Elegy tiers) and
sinks (summons, Release, Reckoning, Seance, Wave).
**Archetypes:** (a) spirit swarm + march; (b) memorial cycling value; (c) Grief
discharge burst; (d) drain attrition (Communion, Necrotic Surge, Haunted spread).
Four archetypes, all sharing one resource board — this is the deepest and most
internally-synergistic school in the pool. It is also the only school with real
in-combat sustain, which §S3 makes quietly valuable.
**Holes:** hard control 1, defense 2 — it tanks through healing and bodies, fine.
50% requires-gating per §S4.
**Strong:** Necrotic Surge (§3), The Honored Dead (3m 20/6 body + aura + death
value), They Chose to Stay (mass revive), Communion.
**Weak:** Memorial Wave (eats the whole engine for damage-per-memorial — almost
always worse than Reckoning which leaves them), Congregation (1m to shuffle
memorials 1 tile — the Revenant merge needs exact adjacency; cute, rarely live),
Trade Places (4 dmg + swap at 2m is fine but range 99 reads as a bug — it's
"any spirit"; cap the *swap* range or keep, but display will confuse).
**Misfits:** none. Even the pushes are memorial-aimed.
**Starter:** solid; bootstrap via Price of Knowing + kill-memorials works on paper.
Measure turn-2 dead-card rate (§7).
**Changes:** rename one Hollow Step (§S5); Memorial Wave → "does not consume
Strong memorials" or similar partial-spend.

### 4.8 Tinker — a good engine wearing three missing subsystems

**Engine:** Schematics tier (climbs on construct LOSS — good design: your engine
breaking feeds your engine), construct cap 5, deploy bonuses, Heat/overclock.
**Archetypes:** (a) turret siege (setup-time artillery + Foundry/Lattice buffs);
(b) conduit web (links splitting damage, arc bolts, Singularity); (c) sacrifice
loop (Scuttle/Salvage feeding Schematics); (d) drone swarm (Assembly Line, Bay).
**Holes:** §S1 (no upgrades, no channel) dominates everything. Beyond it: the
wizard himself is naked — defense is construct-conditional, no heal, 5 Reflex
halves, no econ; if enemies ignore constructs and rush the caster (and U3
`ambush_routing` exists!), Tinker has two answers (Fabricate Armor, Kinetic
Plate). **Verify construct taunt/aggro rules against ambush rosters** (§7).
**Strong:** Siege Engine (10 dmg range 6 at 3m once set — highest sustained DPS
object in the pool; its 2-turn setup is the balance and worth it behind a Barrier),
Assembly Line, Artificer's Magnum Opus.
**Weak:** Conduit Feedback (§3), Chainflex top (splitting damage among *your*
units is written as if linking enemies; the text "chaining the units in the area"
does not say whose — rewrite the text whatever the intent), Drone Bay bottom
(Redirector Field: reroute one hit to your sturdiest construct — fine, but at 2m
Reflex it competes with nothing in-school; fine).
**Misfits:** **Wire Trap** (bottom of Shock Net) is an Enchanter card wearing
goggles — a hidden tile trap with root, functionally identical to Runic Trap.
Replace with something construct-flavored (§6).
**Starter:** functional; cap-5 never binds in a 10-card deck; setup-time artillery
vs aggressive rosters is the tension to watch.
**Changes:** §S1 upgrades first; rewrite Chainflex text; swap Wire Trap; one
wizard-defense option if ambush rosters prove oppressive.

---

## 5. Archetype matrix

Where each classic tactical-deck archetype lives, and how deep it is (cards that
genuinely support it, ready pool):

| archetype | primary school (depth) | secondary (depth) | notes |
|---|---|---|---|
| Burst combo | Arcanist-charge (7) | **Adept (3!)** | The Adept line is the problem (§4.1) |
| Storm / spells-matter | Arcanist (6) | Chronomancer echoes (3) | healthy |
| Wide AoE damage | Elementalist (13) | Necromancer (5) | Elementalist near-monopoly — fine, identity |
| Hard control / lockdown | Chronomancer postpone (5) | Elementalist freeze (4) | postpone stacking flag (§4.3) |
| Soft control / displacement | Elementalist (11) | Enchanter (7) | now with aim, much deeper |
| Zone / board-shaping | Elementalist imbue (17) | Druid growth (17), Enchanter glyphs (14) | three distinct zone grammars — the pool's best feature |
| Summon swarm | Tinker (12) | Necromancer (7), Druid (7) | three flavors: machines/spirits/beasts, well differentiated |
| Engine-and-payoff | all six attunement schools | — | Adept correctly has none |
| Attrition / drain | Necromancer (6) | Adept splash (2) | Necromancer near-monopoly + §S3 |
| Tempo denial (economy attack) | Enchanter (Tithe, Naming) (4) | Chronomancer (3) | mirrors the U3e enemy keys nicely |
| Ramp / acceleration | **Adept (5)** | Arcanist (2) | backwards — see §6.2 |
| Card selection / velocity | Chronomancer (6) | Arcanist (4) | five schools ~0 → the wip Seek/scry cards are the fix; promote after playtest |
| Reactive / instant-speed | Adept (9), Chronomancer (8), Elementalist (9) | — | Arcanist (2) and Tinker (5) opt out — deliberate, but §4.2 |
| Lifegain / sustain | Necromancer (4) | Druid harvest (3) | §S3 |
| Mill / self-mill | — (0) | — | genuinely absent; fine to skip for v1 |
| Taunt / bodyguard | Tinker (3), Necromancer walls (2) | Chronomancer Decoy, Enchanter Mirrors | shallow everywhere; enemy targeting rules decide if it matters |

Reading: no archetype is supported by zero schools except mill (fine). The two
mis-homed rows are burst combo (Adept) and ramp (Adept > Arcanist). The
under-built row game-wide is card velocity, which the current wip batch already
addresses — promoting those eight cards post-playtest closes the worst gap in this
table without new design work.

---

## 6. Concrete changes

### 6.1 Alterations (ordered; each is one JSON edit unless noted)

| # | card | change | reason |
|---|---|---|---|
| 1 | Chain Lightning | 6+3+3 → 6+2+2 | §3.1 — starter ×2, pool-best rate |
| 2 | Vein Tap | +3 → +2 mana | §3.2 — 0m ramp outlier |
| 3 | Flash Freeze | freeze radius 3 → 2 (keep damage) | §3.7 — mass hard control underpriced |
| 4 | Necrotic Surge | 5 → 4 damage | §3.3 — Reflex + sustain over baseline |
| 5 | Sap | 5 → 4 damage | §3.4 |
| 6 | Eruption | 5 → 6 damage | §3 below-rate; school-internal consistency |
| 7 | Conduit Feedback | max 10 → 3×constructs max 12 | §3 below-rate |
| 8 | Memorial Wave | spare Strong memorials when consuming | §4.7 — engine-eating |
| 9 | Adept Cataclysm | 4 → 5 damage AoE | §3 below-rate at Rare |
| 10 | Hollow Step (Price of Knowing bottom) | rename → "Grave Road" | §S5 same-school dupe |
| 11 | Sidestep (Chronomancer) | rename → "Blink Between" | §S5 |
| 12 | Convergence (Tectonic bottom) | rename → "Gravity Well" | §S5 (collides with new card) |
| 13 | Cataclysm (Primordial bottom) | rename → "Unmaking" | §S5 |
| 14 | Chainflex (top) | rewrite rules_text to name whose units are linked | §4.8 ambiguity |
| 15 | Trade Places | display range as "any spirit", not 99 | §4.7 cosmetic-but-confusing |
| 16 | Arcane Drift | implement the move, or cut the move clause from text | §S2 — pick one before testers see it |
| 17 | Spell Fracture | reword to flat "+2 charge" until keyword-count exists | §S2 |
| 18 | Postpone family (code, not card) | "a unit already Delayed cannot be postponed again this round" | §4.3 lockdown risk |

Items 1–5 are the ones I would insist on before the playtest; a single over-rate
card in a starter deck (Chain Lightning) can distort a whole school's read.

### 6.2 Additions (beyond the eight wip cards, which should be promoted to ready
after their own smoke-test)

1. **Druid mobility common — "Root-Step"** (1m, Reflex): *"Teleport to any living
   tile within 4."* Board-conditional mobility that feeds the identity instead of
   fighting it. Closes the pool's only true zero cell. **Priority: high.**
2. **Arcanist Reflex common — "Counterweave"** (1m, Reflex): *"Gain 3 shield.
   Gain 1 charge."* One reactive card so enemy-turn content exists for the school;
   deliberately just a rate-shield so fragility stays. **Priority: high.**
3. **Elementalist cantrip — "Cinder Read"** (1m, Studied): *"Deal 2 damage. Draw 1
   if you control an imbued tile."* Half-fixes the gas-out without giving the
   damage school real card advantage. **Priority: medium.**
4. **Tinker wizard-guard — replace Wire Trap with "Bolt-Hole"** (1m, Reflex):
   *"Swap positions with a construct you control within 3."* Construct-flavored
   defense, uses `swap_units` machinery that already exists, answers ambush
   routing. **Priority: medium.**
5. **Chronomancer economy — "Borrowed Mana"** (0m, Studied): *"Gain 2 mana. At the
   start of your next turn, lose 2 mana."* Time-debt flavor, gives the school a
   tithe-answer without net ramp. Needs a small persistent effect. **Priority:
   medium-low** (only if tithe rosters prove oppressive for the school).
6. **Ramp rehoming** — if Vein Tap is nerfed, consider printing the +3 version in
   *Druid* as a harvest-cost card (*"Consume a living tile: gain 3 mana"*), where
   ramp costs board. Moves the ramp identity where it has a price. **Priority: low.**

### 6.3 Explicit non-changes (things I considered and rejected)

- **Arcanist zero-control** — identity, keep.
- **Druid flat-damage zero** — identity, keep (the scaling curve is the school).
- **Tinker Reflex scarcity** — machines don't flinch; keep.
- **Adept curve floor** (29 halves at 1m) — teaching school, keep.
- **Requires-gating levels** — keep, with sculpt on (§S4).
- **Burn/stun absent from base halves** (3 base freezes are the only hard status
  at rank 0; burn and stun live exclusively in upgrade tiers) — this is actually a
  *good* progression rule; formalize it in the design doc rather than "fixing" it.

---

## 7. What the playtest must measure (per flag)

Instrument via CombatTelemetry where possible; the rest are guide checklist items.

1. **TTK per school, solo starter runs** — expected slowest: Enchanter, Chronomancer,
   Druid. If Enchanter TTK > ~1.5× median → the glyph/AI dependency failed (§4.6);
   fix enemy pathing interaction before touching Enchanter cards.
2. **Enemy pathing vs tiles** — do enemies (a) path around known glyphs, (b) get
   compelled onto them, (c) path-penalize storm/growth tiles at all? Decides
   Enchanter, Static Field, half of Druid's roots.
3. **Postpone lockdown** — log `PostponedTurns` totals per enemy per fight; any
   single enemy above ~3 stolen turns confirms §4.3 → ship alteration #18.
4. **Chain Lightning share of Elementalist damage** — if >35% of school damage in
   telemetry, the nerf was right (record even after nerfing to −2s).
5. **Necromancer dead-card rate** — % of turns 1–2 with ≥2 uncastable
   (requires-failed) cards in hand, sculpt on vs off. >30% with sculpt on →
   bootstrap needs a second Price-of-Knowing-style common.
6. **Elementalist gas-out** — cards in hand at turn 4+ vs other schools; if
   consistently ≤1, ship addition #3.
7. **Adept burst line frequency** — how often Gambit + Desperate Measure closes a
   fight ≤ turn 3; any nonzero regularity in the *teaching school* is a problem.
8. **Grief/Wilding decay feel** — do players report the decay banks as pressure
   (good) or tax (bad)? Numbers can't answer this one; the guide should ask.
9. **Construct aggro** — vs ambush-routing rosters, count wizard-targeted attacks
   that bypassed a valid construct body; if constructs don't soak, Tinker needs
   addition #4 immediately.
10. **Sustain across a 3-fight chain** — HP entering fight 3 per school; if
    Necromancer enters >20% healthier than median (§S3), price its drain package
    up in the next pass, not this one.
11. **Choice-modal fatigue** — with the new machinery live, time-per-turn on
    scry/seek/choose-one turns vs baseline; if modals push turns past ~2× median,
    revisit look-sizes (3→2) before adding more selection cards.

---

## 8. Priority order (if you do only five things before the playtest)

1. Tinker T1 upgrade tiers, or formally scope Tinker out of progression questions (§S1).
2. Alterations #1–5 (the five over-rate cards, two of which sit in starter decks).
3. Fix or reword the two lying Arcanist halves (§S2) — testers report lies as bugs.
4. The four base-half renames (§S5) — cheap, prevents polluted feedback.
5. Postpone same-round cap (#18) — one guard clause; removes the known degenerate line.

Everything else — including all §6.2 additions — can wait for what the playtest
actually shows. The wip batch (8 selection cards) should stay wip through this
playtest so the baseline is measured clean, then promote.
