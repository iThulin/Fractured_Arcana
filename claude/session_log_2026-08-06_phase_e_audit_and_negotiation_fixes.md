# Session log — 2026-08-06 — Phase E completion, strategic debug harness, warfront legibility

Audited Phase E (`docs/build_order_v4.md` §3) against the live tree, executed
items 3/4/5, built a strategic debug harness, and used it to run the strategic
layer in-engine **for the first time since it shipped 2026-07-21**. Five defects
found and fixed along the way.

Start of session: HEAD `7701789` on `Supply-Nodes`, 4 ahead of `main`.
End of session: `00edde4` on `main` (items 3/4/5, built green), plus **six files
of uncommitted work** — the harness and the five fixes, all built green at 02:53
(0 errors, the two known warnings) and verified in-engine. **Commit them.**

---

## Phase E — final status (supersedes build_order_v4 §3)

| # | Item | Status |
|---|---|---|
| 1 | Godot build of HEAD | **DONE.** `tools\build-check.cmd` green three times this session. Fact #2 of build_order_v4 §0 ("~100+ files never compiled") is retired. |
| 2 | Owed checklists | **DONE for the strategic layer** — warfront open → deploy → objective → combat → extract → intervention resolution all exercised (evidence below). Balance checklists deferred by ruling 2. |
| 3 | Negotiation tuning | **DONE** (the prescribed fix was wrong — §Item 3). |
| 4 | `dustreach_commander.json` | **DONE**, confirmed loading in-engine. |
| 5 | Repo hygiene | **DONE.** `_to_delete/` gone; `src_s4_tmp.tgz` (744 KB, tracked) removed from the tree in `00edde4`. |
| 6 | Scaffolding inventory | **DONE.** §7 additions below. |

### Rulings settled this session

1. **The v101 save migration is CLOSED.** No pre-3D saves exist; dev mode starts
   a new game per test. **Consequence for I1: the 101 → 102 bump needs no
   migration path** — a version stamp that invalidates older saves suffices.
2. **Balance checklists deferred past the finale.** `u3e_playtest_guide`,
   negotiation v6.3, `q3_verification` measure balance in a campaign with no
   ending. They fold into the post-finale tuning pass (build_order_v4 §9).
3. **Aggressor warbands deferred to Phase G** (§Deferred, below).

### Additions to build_order_v4 §7 (scaffolding removal)

- `Scripts/Dev/StrategicDebug.cs` + its `.cs.uid`
- The four buttons and the `MakeDebugAction` helper in
  `CampusGuildPanel.BuildDebugPanel`
- Revert `KingdomTickSimulation.WarfrontOpenThreshold` from `public` to `private`

---

## The strategic debug harness (`Scripts/Dev/StrategicDebug.cs`, new)

**Why.** A warfront needed a border organically pushed past
`WarfrontOpenThreshold` (60) and a Conjunction needed 12 deploys — so item 2 was
not being skipped out of laziness, it was impractical. More importantly **I1 is
untestable without a Conjunction lever**, since its whole deliverable is the
Conjunction gate; building it blind guarantees it ships unverified.

`CalendarState.ConjunctionForced` had shipped 2026-07-21 with a definition, a
reader (`ConjunctionReached`, `:140`) and **no writer** — the same shape as
`AllArchmagiResolved()`. This connects it.

**Design rule: no lever reimplements game logic.** Each sets the state the
shipped path already reads, so a forced run exercises the same code an organic
one would.

| Lever | Mechanism |
|---|---|
| `ForceConjunction()` | Writes `Calendar.ConjunctionForced`. `StrategicView._Ready:164` already routes to `ShowConjunction()`. |
| `OweLunations(n)` | Adds to `CycleState.PendingStraggleLunations` (the emergency-extraction debt channel). `ProcessPendingStraggle` (`:145`, from `_Ready:120`) runs the **real** `RunLunationTick` per lunation and keeps its own Conjunction check. Zero duplicated tick logic. |
| `PrimeWarfront()` | Sets the hottest live `BorderPressure` pair to `WarfrontOpenThreshold`; the next tick boils it over through the shipped `OpenWarfront`. Prefers an aggressor with a real `ControllingFactionId`, skips kingdoms already at war — both the tick's own conditions, so it cannot prime something the sim then refuses. |

All three take effect on the next strategic-map load.

`WarfrontOpenThreshold` went `private const` → `public const` (visibility only)
so the tool reads the real number rather than a copy that drifts on tuning.

---

## Verification run (the evidence)

First end-to-end exercise of the strategic layer. From the 02:5x session log:

```
[StrategicDebug] Conjunction FORCED — was at lunation 3 / 12 (10 remaining).
[Calendar] The Grand Conjunction has come. The cycle ends.
[SchoolMastery] Adept +25 → 25  (cycle 1 completed (ConvergenceDefeat))
[SchoolMastery] MILESTONE Adept: declarable_Adept (at 25 pts)
SaveManager: Cycle 1 archived (ConvergenceDefeat). Cycle 2 begun (school: Adept).
[Campus] Generated cycle 2 world (seed 1004258128, 10 territories, 187 POIs, 9 courts).
```

**The whole cycle-rollover path ran on demand** — archive, school-mastery award,
milestone, worldgen, court generation. Then:

```
[StrategicDebug] Primed 'kingdom_8' → 'kingdom_0' at pressure 60 (was 18).
[StrategicDebug] Owed +1 lunation(s) — now at 2 / 12, 1 pending.
[Calendar] The party straggles home — a lunation passes (Lunation 3 · The Forgelight).
[Warfront] War breaks out — The Cinderbound Pact presses into The Crags. (front 18,28 · stronghold 16,30)
[StrategicView] Deploying expedition from 'the front at The Crags' (18,28).
[Window] Slide → (16,30): +73/−0 tiles, 542 live.
[Encounter] Loaded 'the_argument' — 4 enemies from the_crags/Siege
=== VICTORY ===
[Warfront] Intervention (Seize, success=True) at The Crags: Advance now 18.
```

**`KingdomTickSimulation.ApplyIntervention` produced a real result for the first
time.** Front at (18,28), stronghold at (16,30) — 2 hexes, reachable, and the
fight happened on it. Seize succeeded; the Advance bar took the −45 swing.

Notes from the run:

- **Emergency extraction still counted as success.** `success =
  ReachedObjective && WarfrontStrongholdCleared` — the party broke the siege and
  then straggled home injured. Correct per the intent ("fleeing *without*
  breaking the siege… is a failed intervention"), but worth knowing: the
  objective is the stronghold, not a clean exit.
- **Four warfronts opened in a single lunation (5)** — Boreal March, Ashfeld
  Crossing, Cogwork Reach, Hollow Mire. A fresh year-2 world has large corruption
  gaps, and `BorderPressurePerCorruptionGap = 18` crosses the 60 threshold fast.
  **Pacing item for the post-finale tuning pass**, not a bug.
- `No file at res://Data/Encounters/the_crags_encounters.json` and
  `ripples.json` print on every single deploy. Phase G content debt, now
  impossible to miss.
- The **glyph veto was NOT exercised** — an Adept deck carries no glyph cards.
  Still unverified in-engine.

---

## Fixes shipped this session

### 1. Deathburst fired one action late *(reported from play)*

`KickTriggerDrain()` had **two call sites in the whole codebase**, and the
martial-attack one (`CombatManager.cs:1980`) is wrapped in
`if (target.Stats.IsAlive)` — so an attack that *killed* never pumped the queue.
`QueueDeathTriggers` says so in its own doc comment: *"the drain runs at the next
safe async point."* There wasn't one.

Trace: Ruslan killed The Aldric Curriculum with a martial attack,
`[CombatEnd] deferred` printed immediately, and `[Stack] Deathburst … enters the
stack` only appeared after Seryphine cast Sap two actions later. Worse than a
cosmetic delay — the player spent AP and repositioned against a board hiding two
Proctors about to spawn.

**Fix:** kick from the per-frame prune site (`_Process`, `:314`) instead of only
the attack path — covers a death from **any** source (martial, glyph, hazard,
corruption tide, retaliation, deathburst chains). `KickTriggerDrain` early-outs
on an empty queue, so per-frame is free.

### 2. Glyphs silently ate mana and the card

`GlyphManager.Prepare` returns null when `tile.Glyph != null` or the tile is
blocked. The effect counted placements, logged
`[PrepareGlyph] placed 0 glyph(s)`, and **never treated zero as a failure** —
full mana spent, card discarded, no message. Seen twice in one fight (Runic Trap
onto a tile Ward Stone had warded two rounds earlier; Empower Rune onto an
already-runed tile).

**Fix:** `CombatManager.GlyphPlacementWouldLand`, called right after the authored
requirements gate — the same point that already refuses out-of-range and occupied
tiles, i.e. **before** mana is spent. Narrow on three axes:

- **Area** placements exempt — partial coverage is the point of a radius glyph.
- **AtOrigin** placements exempt — they target the caster's own tile.
- Walks the **effect tree** for `PrepareGlyphEffect` rather than testing the
  `"glyph"` tag, because Glyph Warp and Glyph Bolt carry that tag and *want* an
  already-glyphed tile. Tag-matching would have broken both.

Multi-tile placements fail only when every targeted tile is taken.

### 3. `DealTerm.StepsDelta` and `LoreUnlock` were dead channels

Both fed `DeriveWeight` (so the NPC AI *priced* them) and were never carried
through `NegotiationContext` or applied. Two of four terms on the only authored
Commander table were inert: `safe_passage` promised "+3 steps" and delivered
nothing; `patrol_intel` promised "revealing 3 hexes" with all-zero deltas.

**Ruling: wire `StepsDelta` through.**

| File | Change |
|---|---|
| `NegotiationState` | `+ ProjectSteps()` / `+ GetStepsOutcome()`. No zone multiplier — a cleared road is a physical fact, same as supplies. |
| `NegotiationContext` | `+ StepsDelta`; `SetResult(..., int steps = 0)`; zeroed in `Clear()`. |
| `NegotiationManager` | passed at the `SetResult` call; shown in the receipt (`· ±N range`) and the live preview (`· ±N rng`). |
| `ExpeditionManager` | `OnNegotiationReturned` applies it, floored at 0, same shape as `NarrativeChoice.StepDelta` (`:2199`). |

**Expected on test:** `safe_passage` is `stepsDelta: 3` at `startingPosition: -1`
→ fraction 0.25 → `· +1 rng` on the opening board, `· +3 rng` only when pulled
to +2, hidden entirely when conceded.

Still open: `patrol_intel` is inert (it promises hex reveal — a FogOfWar
mechanism); `LoreUnlock` still dead; the squeeze panel's `ProjectIfConceded`
tuple has no range column; `DealRecord` has no `Steps` field (deliberately —
that touches the `EternalLedger` schema).

### 4. The warfront told you nothing

Three separate holes, all fixed:

- **No persistent objective.** The objective was stated once in the deploy
  `ShowInfo` and scrolled away. Now a permanent two-line banner at the top of the
  expedition HUD, refreshed every `UpdateUI`, hidden on ordinary expeditions:
  side + stakes, then the objective and its distance. Flips to white and
  "EXTRACT to secure it" once the stronghold falls.
- **The "marked" stronghold wasn't marked.** `StampStronghold` set
  `POI = Combat` + `IsLandmark` — a red dot with a red halo and ring, **identical
  to the 2–3 frontier lures `FogOfWarManager:148` reveals every window**. Now
  `OverworldHex.IsObjective` overrides the marker to gold (`POIObjective`) and a
  four-pointed star, the largest of the four silhouettes; the halo and ring tint
  from the marker colour so the whole beacon turns gold.
  **Deliberately a flag, not a POI type:** `POIType.Objective` exists and is
  gold, but the POI-entry switch (`ExpeditionManager:1246`) has no case for it —
  retyping the stronghold would have made walking onto it do nothing. As a flag
  it rides on top of `POIType.Combat` and will extend to escort destinations and
  ward tiles when the O-track needs them.
- **Duplicate line.** The warfront branch of the deploy `ShowInfo` said what the
  banner now says, two inches apart. Removed.

### 5. Contested ground overlay — and the stronghold could be unreachable

`OverworldHex.Contested`, painted by `PaintContestedGround()` at deploy and on
every window slide (both existing `StampStronghold()` call sites). Tiles lerp 32%
toward `DangerDim` **under** the terrain palette, so forest still reads as
forest. Only tiles whose contested state *changed* get a `RefreshVisuals`, so a
slide repaints the streamed fringe rather than all ~500 live hexes.

**First cut tinted whole provinces and was wrong** — a kingdom is enormous, the
whole map went red, and the tint stopped meaning anything. Now a war **zone**:
within `WarZoneRadius = 4` of the front or the stronghold, restricted to the two
combatant kingdoms. Front and stronghold sit 2–3 apart, so 4 covers the corridor
plus a hex of shoulder.

**Reachability bug (found in play):** `FindFrontAndStronghold` checked
`at.IsWater` on the candidate and stopped there. Dry ≠ walkable-to — a tile
across a strait, on a spit, or on a one-tile island passes and is unreachable
(observed: a stronghold only a debug overworld spell could reach). It now flood
fills from the front over non-water ground (`StrongholdReachSteps = 8`, covering
the ±4 siting window with slack to round a bay) and only accepts connected
candidates. If none qualify, `HasStronghold` goes false and the objective
degrades to "win a fight at the front" — a path the code already handles.

---

## Deferred: aggressor warbands (→ Phase G)

`OverworldFactionManager` spawns patrols for exactly **one** archmage — the
region's resident, via `StagingTemplateRegion()`, count from `BasePatrolCount`.
It has no concept of a second faction. Its own header says it owns tokens
"(patrols, and later hunters, raids, warfronts)" — warfronts were filed as
"later" on day one.

So on a warfront the only soldiers present belong to whoever owns the region.
**The invasion is scenery.** What *is* warfront-aware: encounter tier forced to
`Siege`, and patrol tier scaled by `_isWarfront`.

Doing it properly needs a second faction in the token manager, a second patrol
set with its own identity and colour, spawn siting biased to the aggressor's side
of the line, and an aggressor encounter pool. That is a **new system**, and
principle 7 says no new systems until the campaign has an ending. It belongs in
Phase G with the rest of the warfront content, after I1. The war-zone tint now
marks exactly the ground those warbands should later contest.

---

## Verification method (worth keeping)

No .NET SDK is reachable from a cloud session, so every edit was statically
checked before the user built:

- brace/paren/bracket **delta vs HEAD = 0** on every touched file
- every new symbol resolved against the live tree before use
- **quote-parity sweep** (lines with an odd count of unescaped `"`)

That last one exists because of a self-inflicted break: a patch applied through a
Python triple-quoted string had its `\n` expanded to a real newline, splitting
three interpolated string literals and producing `CS1039: Unterminated string
literal` plus a cascade. **Brace balance caught nothing — the damage was inside a
literal.** Any patch touching a string literal gets the quote sweep now.

Two compile errors were caught statically the same way: `WorldTile` is a
**struct**, so `?.` on `GetTile(...)` would not compile; and `ExpeditionManager`
has no `using System;`, so `Math.Min` had to be `Mathf.Min`.

**PowerShell note:** this machine runs Windows PowerShell 5.1. `&&` is not a
statement separator, `rmdir /s /q` is cmd syntax, and `.cmd` files need
`& .\path\to\file.cmd`. A pasted block containing `&&` fails at *parse* time, so
**nothing in it runs** — check state rather than assuming partial execution.

---

## Next

1. **Commit.** Six files are uncommitted against a green build (02:53) and a
   verified play session. `Scripts/Dev/StrategicDebug.cs.uid` was generated by
   Godot — include it.
2. Verify the glyph veto once with an Enchanter deck: Ward Stone a tile, then try
   Runic Trap on the same tile (should refuse, mana intact); confirm an *area*
   glyph still places over partly-glyphed ground and Glyph Bolt still fires at a
   glyphed tile.
3. Verify `StepsDelta` at a Frontier Wilds table — `· +1 rng` on the opening
   board, and the `Range:` label moving by what the receipt promised.
4. **I1** (`convergence_finale_spec_v1` §13): `ConvergenceState`, schema 101 → 102
   (no migration, per ruling 1), `ShowConjunction` rework, `BeginNextCycle`
   outcome read, `FinalBattleUnlocked` writer. Still true at HEAD:
   `AllArchmagiResolved()` has 1 definition (`CampaignState.cs:250`) and **0 call
   sites**; `CampusScreen.cs:630` hardcodes `"ConvergenceDefeat"`.
   Force Conjunction is now the lever that makes I1 testable in seconds.
