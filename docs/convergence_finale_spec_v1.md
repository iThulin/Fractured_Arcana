# Fractured Arcana — Convergence Finale Implementation Spec (v1.1)

**Status:** DRAFT for ruling — becomes CANONICAL on user sign-off.
**Date:** 2026-08-06 (v1), amended same day to **v1.1**: the combat-objectives
substrate (`docs/combat_objectives_spec_v1.md`, the "O-track") was ruled to
land before finale encounter work, so the Fracture and the Restoration
Threshold are re-upgraded from plain kill-fights to the real defense/hold-out
encounters `convergence.docx` always specified. Changes are marked **[v1.1]**;
changelog in §14. Grounded in a full code-surface audit of HEAD `8bcb684`
(post campus-3D merge, post Adept-start). Supersedes nothing; it *implements*
`convergence.docx` + `docs/narrative_frame_intro_finale_v1.md` §6 under the
rulings below, and closes Phase F of `docs/archive/build_order_v4.md`.

Cross-references: `claude/progression_persistence_model_v1.md` (persistence law),
`docs/narrative_frame_intro_finale_v1.md` (fiction, mirror staging),
`convergence.docx` (three paths, companion fates), `docs/archive/build_order_v4.md` §4
(deliverables F1–F6).

---

## 0. Rulings (settled 2026-08-06)

| # | Ruling | Decision |
|---|---|---|
| **R-F1** | Convergence scaling | **Fixed wall + prep modifiers.** The encounter's base is constant — it does NOT scale with player power and does NOT take the `CampaignEscalation` year multiplier. All variance is player-side: fragments, dispositions, campus, companions. §5. |
| **R-F2** | Continue gate | **Hybrid.** While `AllArchmagiResolved() == false`, surviving to the Conjunction offers Continue (today's behavior). Once all seats are resolved, the Conjunction *becomes* the Convergence: Continue is only offered on a Convergence **victory**; defeat forces the reset. §3. |
| **R-F3** | Escalation steepness | **Proposed (ratify with the spec):** corruption tide escalates per year — `6 + 4×(CampaignYear−1)` per tile per year (year 2: 10, year 3: 14, year 4: 18) replacing the flat 8. `ThreatDifficultyStep` stays 0.10. Target chain length 2–4 years. §9. |
| **R-F4** | Fragment powers | Each collected fragment grants a **Seal Invocation** at the Convergence — a school-flavored, phase-scoped power. Designs in §6. The Binding Thread amplifies the others, per `convergence.docx` §3. |
| **R-F5** | Druid's missing fragment | **Druid = the living warden.** The Sixfold Seal stays sixfold; the Druid school bound *itself*, not a shard. A bespoke Warden arc grants the **Warden's Communion** boon (§6.3). No rename pass. |
| **R-F6** | Lunation clock | **Hold at 12; measure, don't retune.** Arithmetic in §10 shows the finale is reachable in 2–3 timelines or a 2-year chain under the hybrid gate — which is the design intent for a roguelite capstone. `LoopRecord.LunationsElapsed` already records what we need; revisit only after one full recorded campaign. |

Naming canon: the second path's **code id is `Harness`** (already baked into
`LoopRecord.ResolutionPath`, `SaveManager.BeginNewCycle` docs); its **display
name is "Dominion"** per `convergence.docx`. Never write "Dominion" into save
data.

---

## 1. Architecture overview

One new scene, one new director, one new save-state block, zero changes to
`CombatManager`'s core loop.

```
StrategicView.ShowConjunction()          CampusScreen (unchanged paths)
        │ all seats resolved                      ▲
        ▼                                         │ Bank / Defeat
Scenes/Overworld/ConvergenceScene.tscn  ──────────┤
  └─ ConvergenceDirector.cs  (one-node scene, house style)
        │  phases 1→5, state machine on CycleState.Convergence
        │
        ├─ narrative beats: ad-hoc modal idiom (ShowConjunction template)
        │                   + NarrativeEncounterPanel for choice beats
        └─ combat phases:   EncounterRouter.ReturnSceneOverride =
                            "res://Scenes/Overworld/ConvergenceScene.tscn"
                            → Battlefield.tscn → return → next phase
```

**The multi-phase set-piece is N sequential `EncounterDefinition`s** stitched by
the director through the proven campus round-trip pattern
(`CampusScreen.LaunchCampusCombat` → `ConsumeCampusCombatReturn`). Phase
transitions happen *between* combats; in-fight transformation uses the existing
`mode_shift` ability (once-per-combat, already wired end to end). **[v1.1]**
Within a combat, the O-track substrate supplies waves and non-kill objectives
(`survive` / `protect` / `hold_zone` per `combat_objectives_spec_v1.md` §2) —
the finale requires **O1–O3**; O4 (`hold_zone`) is not finale-blocking. No
mid-combat narrative interjections in v1 either way.

### New files

| File | What |
|---|---|
| `Scenes/Overworld/ConvergenceScene.tscn` | One-node scene, root hosts the director (mirror `StrategicScene.tscn`). |
| `Scripts/Systems/Convergence/ConvergenceDirector.cs` | Phase state machine, beat presentation, combat launch/return, outcome routing. |
| `Scripts/Systems/Convergence/ConvergenceState.cs` | Serialized progress block (§2). |
| `Scripts/Systems/Convergence/ConvergenceModifiers.cs` | Computes the prep ledger (§5) from save state; pure + testable. |
| `Scripts/Systems/Convergence/ConvergenceEncounterBuilder.cs` | Builds each phase's `EncounterDefinition` from `Data/Encounters/convergence.json`. Retires the generic-array pattern for the finale (F4). |
| `Data/Encounters/convergence.json` | Authored encounters: Fracture, per-path Threshold, per-path Reckoning — real unit ids, no `Brute`/`Wizard` aliases. |
| `Data/Encounters/convergence_beats.json` | Narrative beats (Gathering council, path commitment, bridges, Aftermath) in the `NarrativeEncounterData` schema where choice-driven, plus plain panels. |
| `Data/Units/astrologer_ascendant.json` + 3 path-variant "awakened" profiles + `void_titan.json`, `immune_response.json` | Boss substrate (§7). |

### Touched files (the complete list)

| File | Change |
|---|---|
| `Scripts/Systems/Strategic/StrategicView.cs` (`ShowConjunction`, L2067–2169) | Gate rework (§3). The L2127 TODO dies here. |
| `Scripts/Data/SaveState/SaveManager.cs` | `ContinueCampaign()` unchanged mechanically; the L544 TODO comment resolves to "caller-gated per spec §3". `CURRENT_VERSION` 101 → **102** (new `CycleState.Convergence` block). |
| `Scripts/Data/SaveState/CycleState.cs` | `+ public ConvergenceState Convergence = new();` |
| `Scripts/Systems/Campus/CampusScreen.cs` (`BeginNextCycle`, L616–639) | Reads the real outcome from `CycleState.Convergence` instead of hardcoding `"ConvergenceDefeat"` (§8). |
| `Scripts/Systems/Campaign/CampaignState.cs` | `FinalBattleUnlocked`, `CampaignComplete`, `CampaignOutcome` finally get writers. Fix the stale `CoConspirator` comment (generator picks last tier-3 region, not "adjacent to Convergence"). |
| `Scripts/Systems/Overworld/Expedition/EncounterRouter.cs` | `+ public int SavedConvergencePhase = -1;` (attribution field, reset in `CommitCombat`-equivalent, set after launch — house pattern). |
| `Scripts/Systems/HudManager.cs` | Suppress Return-to-Campus / Council / Quests buttons while the active scene is ConvergenceScene. The finale has no escape hatch except the pause menu. |
| `Scripts/Systems/Campaign/CampaignEscalation.cs` | R-F3 curve (§9). |
| `Data/Archmagi/*.json` | `+ "finaleRedemptionLine"`, `+ "finaleSecondBetrayalLine"` per archmage (narrative frame §9.5 sibling fields; `introBetrayalLine` ships with F6, not this spec). |

**Explicitly NOT in v1** (recorded so it is a decision, not an omission):
~~mid-combat reinforcement waves; non-kill objectives~~ **[v1.1] now provided
by the O-track — the finale consumes them, it does not build them**; allied
archmagi as on-grid units (they act as *boons*, §5); fragment corruption meters
(`convergence.docx` §3 "Fragment Corruption" — no meter exists in code; all
collected fragments count as clean); the Synthesis "combat-puzzle" as a bespoke
mechanic (v1 renders it as combat + gated dialogue beats); post-Convergence
content beyond routing + copy (§8); Guild Charter selection (the
`CycleState.CharterAlignment` field exists and is written nowhere — the
influence panel treats it as absent when empty).

---

## 2. `ConvergenceState` (save block, tier 2 — dies with the timeline)

```csharp
public class ConvergenceState
{
    /// -1 = not started; 1..5 = the phase the player is IN.
    public int Phase = -1;
    /// "", "Restoration", "Harness", "Synthesis". Committed at end of Phase 1.
    public string Path = "";
    /// "", "Victory", "Defeat". Written only by the director.
    public string Outcome = "";
    /// Companion ids assigned to secondary fronts in Phase 2 (non-party).
    public List<string> FrontAssignments = new();
    /// Aggregate morale from the Gathering (bounded ±3), applied as a combat mult tweak.
    public int Morale = 0;
    /// One-use shard invocations remaining (archmage ids, from Overthrown seats).
    public List<string> InvocationsRemaining = new();
    /// Seal Invocations (fragment keys) not yet spent this event.
    public List<string> FragmentInvocationsRemaining = new();
    /// Set true when the co-conspirator's second-betrayal / redemption beat has played.
    public bool MirrorBeatPlayed = false;
    /// Per-phase combat results for the Aftermath recap ("won_clean", "won_bloodied", ...).
    public Dictionary<int, string> PhaseResults = new();
}
```

Mid-finale quit/reload: `ConvergenceScene` boots, reads `Phase`, resumes at that
phase's opening beat. Abandoning mid-finale (pause → quit) leaves `Phase` set;
the Conjunction UI (§3) routes straight back into the finale — **the Convergence,
once entered, is the only thing left in that timeline.**

---

## 3. F1 — Trigger, gate, and outcome routing (the closed loop)

### `StrategicView.ShowConjunction()` rework

```
ConjunctionReached:
  resolved = cycle.Campaign.AllArchmagiResolved()
  inFinale = cycle.Convergence.Phase is >= 1 and Outcome == ""

  if (inFinale)          → single button: "Return to the Convergence"  → ConvergenceScene
  if (!resolved)         → TODAY'S TWO BUTTONS, verbatim (hybrid gate, R-F2):
                            "Perfect the Timeline (Year N+1)" → SaveManager.ContinueCampaign()
                            "Let It Unmake"                   → campus, school picker, BeginNewCycle
  if (resolved)          → title becomes "The Convergence" (copy in §11):
                            "Open the Anchorhold"  → set Convergence.Phase = 1 → ConvergenceScene
                            "Let It Unmake"        → decline; normal Bank path (outcome "Abandoned"
                                                     — you saw the door and walked away)
```

Set `Campaign.FinalBattleUnlocked = true` the first time `resolved` is observed
true (it finally gets its writer). Note the existing corruption-loss path is
untouched — a timeline can still die before its Conjunction.

### Outcome routing (the three TODOs resolve together)

- **Victory** (director, end of Phase 5): `Convergence.Outcome = "Victory"`,
  `Campaign.CampaignComplete = true`, `Campaign.CampaignOutcome = "Victory"`,
  then ONE post-victory choice screen:
  - **"Perfect the Timeline"** → `SaveManager.ContinueCampaign()` — the only
    place Continue is offered post-resolution (R-F2). Sets a permanent flag
    `convergence_won_<path>` on `MetaNarrativeFlags` first.
  - **"Let It Rest"** → campus with `CycleEndedByConjunction = true`; the school
    picker's `BeginNextCycle` reads the real outcome (§8) and archives
    `LoopRecord { Outcome: "Victory", ResolutionPath: <path> }`.
- **Defeat** (any finale combat lost): `Convergence.Outcome = "Defeat"`; a short
  defeat beat (the anchor reels you back — copy §11); forced route to campus,
  `CycleEndedByConjunction = true`; `BeginNextCycle` archives
  `Outcome: "ConvergenceDefeat"`. **No retry within the timeline** — the wall is
  fixed; the answer to defeat is another timeline with more permanent power.
  (This is the press-your-luck downside the persistence model promises.)

### `CampusScreen.BeginNextCycle(school)` (L616–639)

```csharp
var conv = SaveManager.ActiveSave.Cycle.Convergence;
string outcome = conv.Outcome switch {
    "Victory" => "Victory",
    "Defeat"  => "ConvergenceDefeat",
    _         => "Abandoned"           // Conjunction passed or declined, no finale fought
};
SaveManager.BeginNewCycle(school, outcome, conv.Path);
```

`BeginNewCycle` already accepts and archives both parameters — zero changes
there. The `EchoSeeder` echo 5.4 ("The Song Nobody Wrote") starts firing for
real once genuine `Victory`/`ConvergenceDefeat` records exist.

---

## 4. F2 — The five phases

Phase copy tone: `narrative_frame_intro_finale_v1.md` §8 crib. The event is the
**Sundering, take two, roles mirrored** — same hall, same blocking. All beats
below live in `Data/Encounters/convergence_beats.json`; the director only
sequences.

### Phase 1 — The Gathering (narrative, no combat)

1. **Assembly panel** — who stands on the dais: allied archmagi (by
   disposition), recruited companions, the honored dead (from
   `Ledger.HonoredDead`). Mirror staging per narrative frame §6.
2. **The prep ledger, shown to the player** (§5) — every modifier with its
   source. This is `convergence.docx` §5.3's "surface the influences" demand.
3. **Council vote** — each recruited companion voices a path preference
   (derived: school → path affinity table from `convergence.docx` §4, adjusted
   by arc completion). The vote is *advisory*; the player commits freely.
   Companions whose opposed path is chosen and whose loyalty tier < Trusted
   become **Dissenting** (fight at 0.75 effectiveness in fronts, no unique
   moment). This is the v1 cut of the four-state fate matrix (§4, Phase 5).
4. **Path commitment** — three-card choice screen; commitment writes
   `Convergence.Path` and is irrevocable. Morale computed here:
   +1 per Devoted+ companion, +1 if vote majority matches the chosen path,
   −1 per Dissenter (clamped ±3).
5. **Front assignment** — non-party companions auto-assigned to named fronts
   (Observatory Approach, the Long Stair, the Provost's Door); the player may
   shuffle. Stored in `FrontAssignments`.

### Phase 2 — The Fracture (combat — the anchor releases)

Per the narrative frame recast: **the Long Second resumes and the Sundering
plays out again in the ceremony hall.** Identical for all three paths.

- **[v1.1] Encounter: `convergence.json` id `fracture_hall` — a real defense.**
  `objective: { kind: "protect", wardUnitId: "anchor_moment" }` — the ward is
  **the Anchor itself**: the frozen conferral instant, rendered as a 0-speed
  objective unit (new `Data/Units/anchor_moment.json`, high HP, 0 damage; the
  thing he came back to finish). Initial roster: `astrologer_foregone`,
  `astrologer_sealkeeper` ×2, `astrologer_read_ahead` ×2. Two waves:
  round 3 (`astrologer_read_ahead` ×2 + `caster_hourglass_magus`, announce:
  "He does not hurry. He was always going to arrive now.") and round 5
  (`astrologer_sealkeeper` + `caster_hourglass_magus`). Tier `Siege`, fixed
  `DifficultyMult` (§5 table), terrain `Plains` with the densest recipe
  (bespoke hall map is a polish item — logged, not promised). The Sundering,
  take two — and this time the deathblow has a health bar you can stand in
  front of.
- **The mirror beat** (pre-combat): the co-conspirator (`Campaign.CoConspirator`)
  either stands with you — disposition `Allied`/`Coerced`/`Overthrown`
  (redeemed/resolved; plays `finaleRedemptionLine`) — or arrives with the enemy
  (`Corrupted` or unresolved-at-generation edge case; plays
  `finaleSecondBetrayalLine` and their unique unit set joins the Fracture
  encounter, +1 slot). `MirrorBeatPlayed = true`.
- **Secondary fronts resolve off-grid** during the fight, deterministically:
  each front rolls companion `(level proxy: BaseHP + loyalty tier bonus) ×
  (Dissenting ? 0.75 : 1.0)` vs a per-front threshold. Results surface as
  between-phase news lines and feed Phase 5 fates. Campus buildings contribute
  flat front bonuses by tier (Tinker's `schema` invocation doubles them, §6).
- Loss here = finale Defeat (§3).

### Phase 3 — The Threshold (per path)

The breach opens from inside the resumed moment (narrative frame §6). One combat
plus one gated narrative beat per path in v1:

| Path | Encounter (`convergence.json` id) | Flavor + mechanical wrinkle |
|---|---|---|
| Restoration | **[v1.1]** `threshold_ritual` — the hold-the-line ritual `convergence.docx` specified. `objective: { kind: "survive", rounds: 6 + (6 − fragmentsCollected) }` — the seal resists reforging with missing pieces, so every absent fragment is two more rounds in the breach. A wave every 2 rounds, each drawn from a *collected* fragment's opposing force (activation order = collection order; each activation gets its bridge line); with few fragments the waves instead repeat the strongest hostile pool. Builder computes rounds/waves at launch from `MetaNarrativeFlags` — the encounter JSON authors the wave *pools*, `ConvergenceEncounterBuilder` assembles. | The ritual space. Each activation gets a line; missing fragments get their absence noted in rounds you have to stand there — the wall is honest about your prep. |
| Harness (Dominion) | `threshold_voidscape` — assault; Void-flavored host from `the_convergence.json`'s authored pools (`nexus_ascendant`, `all_schools_war` units). | Fragments transform into weapons: each Seal Invocation (§6) is upgraded (+50% effect) on this path, this phase. |
| Synthesis | `threshold_liminal` — one Battle-tier combat, then a `NarrativeEncounterPanel` gauntlet: three choice beats gated by `RequiredFlag`/`RequiredSchool` (lore discovered, arcs completed) where wrong/unavailable answers add +0.1 to the Reckoning's mult instead of failing outright. | The negotiation begins before the fight ends. Uses only existing `EncounterChoice` verbs. |

### Phase 4 — The Reckoning (boss, per path — the Astrologer in the Second)

All three paths confront **the Astrologer** — narrative frame §6 staging — but
what he *is* differs by path (this reconciles `convergence.docx`'s three bosses
with the mirror-staging ruling; reconciliation note in §12):

- Boss unit: **`astrologer_ascendant`** (new JSON): role `boss`,
  `mode_shift` → path-variant awakened profile:
  - Restoration → `astrologer_voidcrowned` — he stops directing the Void titan
    and *wears* it (the titan IS his second phase; bigger HP, `deathburst`).
  - Harness → `astrologer_immune` — the Void's immune response answers through
    him (`retaliate` + `action_tax`).
  - Synthesis → `astrologer_unwritten` — the fight-and-dialogue: at the shift,
    combat pauses for a mid-beat (the one scripted interjection v1 allows
    itself, implemented as the shift's `mode_shift` swap + a modal on the
    following turn boundary — no CombatManager surgery: the director inserts
    the beat *between* Reckoning stage 1 and stage 2, which are two combats on
    this path only).
  - Retinue: his three authored units. Axis-A denial abilities are legal on
    `boss` role — give him `binding_geas` (his certainty, made rules) at
    `amount: 1` per the U3e caution.
  - `Data/Archmagi/Chronomancer.json` `betrayalHasSecondPhase: true` is
    honored at last.
- **Corrupted archmagi** (`Campaign.GetEnemies()`) each add their strongest
  authored unit to the Reckoning encounter (cap 2, prioritize by region tier) —
  dispositions literally set who is in the room, both directions.
- Invocations (§5, §6) are spendable here and in Phase 2/3 combats via the
  existing item-passive trigger surface (implementation note §6.4).
- Loss = finale Defeat. Win → Phase 5.

### Phase 5 — The Aftermath (narrative)

1. **Path resolution beat** — per `convergence.docx` §4 post-world copy,
   compressed; `PhaseResults` seasons the text (clean sweep vs bloodied).
2. **Companion fates** — v1 matrix: Completed arc + Trusted+ → unique line +
   epilogue sentence; Completed + below Trusted → survives, distant; Incomplete
   + Trusted+ → survives, unfinished note; Dissenting → leaves the guild
   (timeline-scoped anyway). **Restoration only:** the seal anchor volunteer =
   highest-loyalty completed-arc companion (or the wizard's own sacrifice if
   none qualifies — ends the timeline as Victory with a distinct
   `LoopRecord` note; `HonoredDead` gains the anchor either way, and the
   Remembrancer's Hall fields — `HallEligible`/`HallAnchorFlag` — finally
   consume it).
3. **The Conferral Completes** — the ending beat, all paths, per narrative frame
   §6: Restoration formal/elegiac, Harness guild-rite/unsettling, Synthesis
   witnessed/bittersweet.
4. Permanent flags: `convergence_won_<path>`, lore entry
   `the_conferral_completed`, then the routing choice (§3).
Credits montage over `Ledger.LoopHistory` is a polish item — v1 ships a
text recap of the guild's loop history (the data is all there).

---

## 5. The prep ledger (R-F1: the wall is fixed, YOU are the variable)

Base encounter mults are **constants**, deliberately above anything in the game
(guardians 1.6, resolutions 1.8):

| Phase encounter | Base mult |
|---|---|
| Fracture | **2.0** |
| Threshold | **2.2** |
| Reckoning | **2.4** (boss HP additionally ×2.0 via the Astrologer's `standardBossHealthMult`) |

`CampaignEscalation.CombatDifficultyMult` is **NOT applied** to finale
encounters. Waiting extra years doesn't harden the wall — corruption pressure is
already the cost of waiting.

Player-side modifiers, all computed by `ConvergenceModifiers` and **all shown in
the Phase 1 ledger panel**:

| Source | Effect |
|---|---|
| Each collected fragment | Its Seal Invocation (§6) + flat −0.05 effective mult (max −0.30 at six: the seal itself resists the breach) |
| Warden's Communion (Druid arc, R-F5) | The seventh boon (§6.3) |
| Each **Allied** archmage | Their `allyAbilityDescription` power, active in all finale combats (v1 implementation: §6.4) |
| Each **Coerced** archmage | Same power at half strength (`coercedStrength` fields exist per JSON) |
| Each **Overthrown** archmage | One-use **shard invocation** (`shardInvocationDescription` — already authored in all 8 JSONs) |
| Morale (±3) | ±0.03 effective mult each |
| Campus buildings | Existing permanent effects already apply in combat; plus per-tier front bonuses in Phase 2 |
| Companion loyalty | `LoyaltyPoolBonus()` already flows into the resource pool; Dissenters −25% in fronts |

A zero-prep attempt faces 2.0/2.2/2.4 with no boons — the "impossible at the
start" foe, exactly as the persistence model demands. A six-fragment,
four-ally, high-loyalty guild fights an effective ~1.7–1.9 with powerful
invocations — hard but earned.

---

## 6. F3 — Fragment powers (Seal Invocations)

One per fragment, usable **once per Convergence** (not per combat), spent from
`FragmentInvocationsRemaining`. School-true, and each is the *fiction of the
fragment* made mechanical:

| Fragment (school) | Invocation |
|---|---|
| **Axiom Stone** (Arcanist) | *The Corrected Text* — for one round, all enemy abilities are suppressed (their rules stop applying). |
| **Moment Eternal** (Chronomancer) | *The Long Second* — negate one killing blow against any ally; the unit is instead restored to half HP. Auto-prompts on trigger. |
| **Binding Thread** (Enchanter) | *The Connective Piece* — passive, no activation: all other invocations may be used **twice**. (The Thread amplifies; `convergence.docx` §3's special role.) |
| **Schema Core** (Tinker) | *The Governed Engine* — Phase 2 front bonuses double, and a Grand Turret deploys in the current combat (reuses the Workshop Shard implementation). |
| **Deathless Covenant** (Necromancer) | *The Long Table* — the honored dead answer: summon spirit units of up to 2 permadead/honored companions for the rest of the combat (the `convergence.docx` §8 spirit beat, made spendable). |
| **Primal Shard** (Elementalist) | *The First Argument* — every tile imbued; all enemies take elemental damage by tile (mirrors the Vessel Shard's authored text). |

### 6.3 The Warden's Communion (Druid, R-F5)

Not a fragment — a standing boon if the Warden arc is complete (permanent flag
`warden_communion_earned`): **at the start of each finale combat, the land
itself holds one enemy** (strongest non-boss enemy is rooted for the first two
rounds — Hess's "the land keeps watch," scaled up). Arc content itself (3–4
beats in the fragment-arc format, `requiredSchool: Druid`, sited at the
university's fallen seat region if §12's siting question resolves that way) is a
**Phase G content deliverable** — this spec reserves the flag and the boon only.

### 6.4 Implementation note — invocations and ally boons ride the item-trigger surface

`shield_self`/`apply_bleed` prove the pattern: player-controlled triggered
effects dispatched through `QueuedTrigger` with `ItemKey`/`ItemTarget` fields
(`CombatManager.Triggers.cs:397/399`, with the `TargetUnit` split already
guarding the item-vs-unit field confusion). v1 implements each invocation and
ally boon as a **combat-scoped granted passive/activatable** injected at
`QueueEncounterFromContext` time from `EncounterContextCarrier` (new optional
`List<string> GrantedPowers` on the carrier — NOT on `EncounterDefinition`,
keeping the JSON schema untouched). Powers that map cleanly to existing
handlers (turret = summon, imbue-all, suppress, root) reuse them; the two that
don't (`Moment Eternal` death-negation, `Long Table` spirit summon) are the only
two new trigger handlers in the whole build. If any single power fights the
trigger surface, its v1 fallback is a pre-combat static effect (e.g. Axiom →
enemies start with abilities disabled for round 1) — the ledger panel text is
the contract, the mechanism may degrade gracefully.

---

## 7. F4 — Boss substrate

- New units: `astrologer_ascendant` + 3 awakened profiles (`_voidcrowned`,
  `_immune`, `_unwritten`), `void_titan` (Restoration Threshold miniboss slot,
  optional), all with real `intentCycle` scripts (`CycleLoops: false` opening
  wind-up per the U3 toolkit) and ≤2 abilities each. Run
  `UnitRegistry.AssertParityAndRoundTrip()` (CampusScreen debug panel) after
  authoring — it catches every known foot-gun (Axis-A role gates, aura/trigger
  mismatch, deadlocked cycles).
- `ConvergenceEncounterBuilder` reads `Data/Encounters/convergence.json` (the
  region-pool schema: `{ name, enemies: [ { archetype } ] }` resolved through
  `UnitRegistry.TryResolveId`) — **no hardcoded arrays.**
- Scope cut: retiring the *guardian/resolution* generic arrays
  (`ExpeditionManager:2011`, `CampusScreen:1326`, `ResolutionEncounterBuilder:202`)
  is F4's second half and can land as a fast-follow using the same
  builder-from-JSON pattern; the finale must not wait on it. The ~14
  `"Brute"/"Wizard"` hits are inventoried and stay on the Phase-H list if
  deferred.

---

## 8. F5 — Post-Convergence routing (v1 = routing + copy, not content)

- Victory + Continue → year N+1 in the same timeline with permanent flag
  `convergence_won_<path>` and `Campaign.CampaignComplete = true`. The
  escalation pass runs as normal. Post-victory era *content* (new threat tiers,
  campus transformations, altered card pools per `convergence.docx` §9) is
  **Phase G/H work** — v1 ships the flags, a one-line era banner on the
  strategic view, and nothing else. Honest > hollow.
- Victory + Rest / any Defeat → `BeginNewCycle` with true outcome + path (§3).
  NG+ already works (it's the existing cycle loop); `LoopRecord.ResolutionPath`
  finally gets real values; `EchoSeeder` 5.4 activates.
- Remembrancer's Hall: unlock already gated on Moment Eternal
  (`CampusLandmarkData.cs:135`); Restoration's seal-anchor writes the first
  Hall-eligible entry (`HallAnchorFlag` consumed at last).

---

## 9. R-F3 — Escalation curve (proposed numbers)

`CampaignEscalation.Apply`:

```csharp
int tide = 6 + 4 * (cycle.CampaignYear - 1);   // year2:10, y3:14, y4:18, y5:22
```

(replaces flat `CorruptionTidePerYear = 8`; year-2 chains get slightly *gentler*
than today, year-4+ chains get sharply worse). `SeasonalThreatLevel += 1` and
`ThreatDifficultyStep = 0.10` unchanged — ordinary-world combat still hardens
+10%/year; only the finale is exempt (R-F1). Rationale: corruption, not enemy
stats, is the canonical forcing clock (persistence model §6), so the *clock*
is what compounds. Expected chain length 2–4 years for a strong guild; the
knob to revisit after one recorded campaign is the `4`.

---

## 10. R-F6 — Lunation arithmetic (done, holds)

Budget: 12 lunations/cycle × 1 deploy each = **~12 expeditions per timeline**
(minus straggle debt). To reach the finale a player needs 7 seats resolved + (as
much of) 6 fragments (as they can). Costs: a fragment arc ≈ 2–3 deploys
(discovery/seek fold into ordinary expeditions; trial + recover ≈ 1–2 dedicated);
an archmage resolution ≈ 1–2 (dossier progress happens en route; corruption
auto-resolves neglected seats to `Corrupted` — the tide *closes seats for you*,
at the price of stronger finale enemies). Total ≈ 22–32 deploy-equivalents →
**2–3 timelines, or one timeline + a 1–2-year chain** — with shards banking
permanently, exactly the roguelite capstone cadence the persistence model
describes. The hybrid gate (R-F2) means early timelines lose nothing by not
finishing. **Verdict: 12 holds; no retune before one full recorded campaign.**
The stale `PhasesPerDeploy` step-budget concern affects shard/warfront *pacing
feel*, not reachability — measure it in the same campaign.

---

## 11. Copy blocks (finale-critical only; tone per narrative frame §8)

**Conjunction, all seats resolved (replaces the standard body):**
> The sky has finished reading itself. Every seat is answered — allied, bought,
> emptied, or lost. The script has one passage left, and it converges on a
> second that was never written. The Anchorhold can open its door exactly once.
> He will be through it before it closes. So will you.

Buttons: **"Open the Anchorhold"** / "Let It Unmake (Return to Campus)".

**Defeat (the reel-back):**
> The anchor takes you back before the blow lands. The timeline closes over the
> Convergence like water. He does not gloat; he schedules. Somewhere behind
> your eyes, the Long Second holds — and everything carried inside it holds
> with you.

**Victory choice screen:** "Perfect the Timeline (Year N+1)" / **"Let It Rest"**.

The Astrologer's entrance line, the Erratum's absence, the three conferral
variants: already canonical in `narrative_frame_intro_finale_v1.md` §6 — use
verbatim, do not redraft.

---

## 12. Reconciliation + open items

1. **`convergence.docx` Phase 4** — the three path bosses are now *aspects of
   the Astrologer's second phase* (mode_shift variants), reconciling with the
   narrative frame's "Astrologer confrontation staged inside the Second."
   Update the docx entry when next touched; this spec is the ruling.
2. **Fragment corruption** (`convergence.docx` §3) — descoped v1 (no meter in
   code). If wanted later: a `fragment_<key>_corrupted` meta-flag set on
   collected-under-duress, purified via campus ritual — schema-compatible.
3. **`CampaignState.CoConspirator` comment** — stale ("adjacent to The
   Convergence"); generator actually picks the last tier-3 region
   (`CampaignGenerator.cs:104–111`). Fix comment; behavior is fine.
4. **Unresolved-at-finale co-conspirator** — cannot happen (finale requires all
   seats resolved), except `Corrupted` — which is the second-betrayal branch.
   Clean.
5. **Warden arc content** (R-F5) + **occupied fallen-seat region** (narrative
   frame §10) — natural pairing: site the Warden arc there. Phase G.
6. **F6 (intro frame)** — untouched by this spec, per build order it can trail.
7. **Save schema** — v101 → v102; old saves get a default `ConvergenceState`
   (Phase −1), fully backward compatible.
8. **Build-order risk note stands:** nothing in this spec has been compiled.
   Phase E (build + play the 07-29/07-30 backlog) remains the standing
   precondition before finale code lands on a foundation nobody has run.

---

## 13. Implementation order (each step ends runnable)

**[v1.1] Dependency:** Phase E (compile the 07-29/07-30 backlog) → **I1** →
**O1–O3** (`combat_objectives_spec_v1.md` §7) → **I2–I6**. I1 touches no
combat internals and must not wait on the O-track; O4 (`hold_zone`) can land
any time after O3 without blocking anything here.

1. **I1 — State + gate.** `ConvergenceState`, schema bump, `ShowConjunction`
   rework, `BeginNextCycle` outcome read, `FinalBattleUnlocked` writer.
   *Placeholder finale:* "Open the Anchorhold" → single authored Siege combat
   (`fracture_hall`, objective-less placeholder form) → Victory/Defeat
   routing. **The game is finishable at the end of I1.**
2. **I2 — Director + scene.** ConvergenceScene/Director, phase machine,
   Fracture as Phase 2 proper (**[v1.1]** protect-the-Anchor + waves, per §4),
   Gathering v0 (ledger panel + path commitment, no vote yet), Aftermath v0
   (path text + routing). Three paths share encounters temporarily.
3. **I3 — Prep ledger + modifiers.** `ConvergenceModifiers`, morale, fronts,
   mirror beat, dais boons v1, mult table.
4. **I4 — Boss substrate.** `astrologer_ascendant` + awakened variants,
   `convergence.json` authored encounters, per-path Threshold/Reckoning.
5. **I5 — Invocations.** Fragment powers + shard invocations on the trigger
   surface; Binding Thread doubling; Warden boon hook.
6. **I6 — Fates + polish.** Council vote, companion fate lines, seal-anchor
   sacrifice, conferral beats, defeat/victory copy, HUD suppression audit.

Each of I1–I6 is one to two sessions. I1 alone retires the three TODOs and
build-order fact #1 ("the game cannot be won").

---

## 14. Changelog

**v1.1 (2026-08-06)** — O-track integration. The combat-objectives substrate
(`docs/combat_objectives_spec_v1.md`) was ruled to precede finale encounter
work, so:
- §1: waves/objectives removed from the descope list (now consumed, not
  built); architecture note updated; O1–O3 declared a finale dependency.
- §4 Phase 2: the Fracture is a `protect` mission — the Anchor
  (`anchor_moment` ward unit) + two Keeper waves. The "off-grid fronts" system
  is unchanged.
- §4 Phase 3, Restoration: the Threshold is the sequenced-activation hold-out
  from `convergence.docx` — `survive` for `6 + (6 − fragments)` rounds with
  per-fragment waves, assembled at launch by `ConvergenceEncounterBuilder`.
- §13: dependency order now Phase E → I1 → O1–O3 → I2–I6.
- Harness/Synthesis Thresholds and all Reckoning encounters deliberately
  unchanged — one objective mission per path phase is enough; more is
  authoring appetite, not substrate need.

**v1 (2026-08-06)** — initial spec; rulings R-F1..R-F6 settled.
