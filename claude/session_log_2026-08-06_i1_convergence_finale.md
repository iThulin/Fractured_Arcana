# Session log — 2026-08-06 — I1: the campaign can now be won

Second half of 2026-08-06. Built **I1** from `docs/convergence_finale_spec_v1.md`
§13 step 1, added a `Resolve All Seats` debug lever to make it testable, and
verified **all three outcome paths in-engine**.

Companion doc: `claude/session_log_2026-08-06_phase_e_audit_and_negotiation_fixes.md`
(Phase E completion, strategic debug harness, five gameplay fixes).

**Headline:** `SaveManager: Cycle 2 archived (Victory). Cycle 3 begun (school: Adept).`
That is the first non-defeat `LoopRecord` this project has ever written. Before
I1 there was no code path that could produce one.

---

## What I1 shipped

| File | Change |
|---|---|
| `Scripts/Data/SaveState/ConvergenceState.cs` *(new)* | Full block per spec §2: `Phase` (−1 = never entered), `Path`, `Outcome`, `FrontAssignments`, `Morale`, `InvocationsRemaining`, `FragmentInvocationsRemaining`, `MirrorBeatPlayed`, `PhaseResults`. Computed: `InProgress => Phase >= 1 && Outcome is empty`, `Resolved => Outcome is non-empty`. |
| `Scripts/Data/SaveState/CycleState.cs` | `+ public ConvergenceState Convergence = new();` |
| `Scripts/Data/SaveState/SaveManager.cs` | `CURRENT_VERSION` 101 → **102**, no migration (ruling 1 of the Phase E log). The `ContinueCampaign` "NOT YET SCOPED" TODO replaced with the resolved R-F2 reasoning — gating lives in the caller, not here. |
| `Scripts/Systems/Strategic/StrategicView.cs` | The bulk. `ShowConjunction` (`:2447`) reworked into a **three-way gate**; `OpenAnchorhold` (`:2599`); `BuildAnchorholdPlaceholder` (`:2652`); `ConsumeConvergenceReturn` (`:2679`); `ResolveConvergence` (`:2699`); `ShowConvergenceOutcome` (`:2735`). Plus `StrategicScenePath` / `CampusScenePath` consts (`:69`–`:70`) and a mid-finale reload guard in `_Ready`. |
| `Scripts/Systems/Campus/CampusScreen.cs` | `BeginNextCycle` reads `Convergence.Outcome` instead of hardcoding `"ConvergenceDefeat"`. |
| `Scripts/Dev/StrategicDebug.cs` | `+ ResolveAllSeats()`. |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `+ Resolve All Seats` button (fifth debug action). |

### The gate (R-F2 hybrid, spec §3)

`ShowConjunction` now branches three ways instead of one:

- **`inFinale`** (`Convergence.InProgress`) → *"You left the Anchorhold open. It
  is still open."* One button: **Return to the Convergence**. This is the
  mid-finale reload guard's landing pad; `_Ready:138` routes here so a player who
  alt-F4s inside the finale cannot wander a map with nothing left on it.
- **`!resolved`** → the **canonical press-your-luck choice, verbatim and
  unchanged**. While seats remain unresolved the Conjunction is still a pure
  deadline and *Perfect the Timeline* is still earned by surviving to it. I1
  touched none of this copy or behaviour.
- **`resolved`** (`AllArchmagiResolved()`) → *"The sky has finished reading
  itself."* **Open the Anchorhold** / **Let It Unmake**.

`CampaignState.FinalBattleUnlocked` gets its **first writer** here — it had a
definition and zero writers since the campaign layer shipped. Same shape as
`ConjunctionForced` before the Phase E harness. `AllArchmagiResolved()` gets its
first call site.

### The placeholder fight

`BuildAnchorholdPlaceholder()` — id `fracture_hall`, **Siege** tier,
`DifficultyMult = 2.0f`, roster `astrologer_foregone` + 2× `astrologer_sealkeeper`
+ 2× `astrologer_read_ahead`.

**No `CampaignEscalation` applied, per R-F1 (fixed wall).** The finale is the one
fight in the game that must not scale with how well the run went — it is the wall
the campaign is measured against, not a mirror of it.

Routes through the proven campus round-trip
(`EncounterRouter.ReturnSceneOverride` + `EncounterContextCarrier`), the same
pattern `CampusScreen.LaunchCampusCombat` uses.

**Dead-end guard:** if the roster fails to resolve, `OpenAnchorhold` *awards* the
finale rather than stranding the player at the one door the whole campaign points
at. A content bug should not become an unwinnable save.

### Outcome routing

`ResolveConvergence(bool won)` writes three fields that had carried TODOs for
weeks: `Convergence.Outcome`, `CampaignState.CampaignComplete`,
`CampaignState.CampaignOutcome`. On a win it also stamps the permanent ledger
flag `convergence_won` (and `convergence_won_<path>` once paths exist in I2+).

`CampusScreen.BeginNextCycle` then maps:

```
Victory  → "Victory"
Defeat   → "ConvergenceDefeat"
_        → "Abandoned"        // includes declining an open Anchorhold
```

---

## Verification — all three paths, in-engine

### Schema bump

```
ERROR: SaveManager: Slot 0 ledger is v101, expected v102
```

The v101 save was **rejected**, not half-loaded. Intended behaviour for a
pre-release schema under ruling 1.

### The seat lever

```
[StrategicDebug] boreal_march / wenna: Unknown -> Allied
[StrategicDebug] dustreach / namer: Unknown -> Coerced
[StrategicDebug] cogwork_reach / hess: Unknown -> Overthrown
[StrategicDebug] the_crags / conductor: Neutral -> Corrupted
[StrategicDebug] AllArchmagiResolved = True
```

Deterministic spread over `{Allied, Coerced, Overthrown, Corrupted}` by index,
skipping already-resolved seats. **The skip guard has to live in the lever** —
`CampaignState.SetDisposition` only blocks downgrades *to* Neutral, so a second
press would happily rewrite a seat the player earned.

**Side effect worth knowing:** resolving seven seats in one frame fires
`ProgressionSweep` immediately — 11 awards, SchoolMastery milestones and 5
Regalia grants in a single burst. The lever is a **reachability** tool, not a
substitute for a real playthrough when judging pacing.

### Victory and Defeat (cycles 1–2)

```
[Convergence] Every seat is resolved — the Anchorhold can open.
[Convergence] The Anchorhold opens — the Fracture begins.
[Encounter] Loaded 'The Fracture' — 5 enemies from /Siege

=== DEFEAT ===
[Convergence] Resolved: Defeat.
SaveManager: Cycle 1 archived (ConvergenceDefeat). Cycle 2 begun

=== VICTORY ===
[Convergence] Resolved: Victory.
SaveManager: Cycle 2 archived (Victory). Cycle 3 begun (school: Adept).
```

### Abandoned (cycle 3)

```
[Calendar] The Grand Conjunction has come. The cycle ends.
[SchoolMastery] Adept +25 → 97  (cycle 3 completed (Abandoned))
SaveManager: Cycle 3 archived (Abandoned). Cycle 4 begun (school: Tinker).
```

Seats resolved, Conjunction forced, gate shown in its **resolved** form, *Let It
Unmake* pressed without opening the door. `Convergence.Outcome` stayed empty and
the switch fell through to `"Abandoned"` — declining the finale is **not** filed
as a defeat, exactly as spec §3 asks. Cycle 4 then regenerated a fresh timeline
(new seed, new co-conspirator `hess`, 7 seats back to Unknown), which is correct.

Note the *absence* of `[Convergence] Every seat is resolved…` on this run: that
line is guarded by `!FinalBattleUnlocked`, which cycle 3 had already set. The
guard is idempotent, not broken.

### Idempotence

```
[StrategicDebug] The Conjunction is already reached (lunation 3 / 12, forced=True).
```

### Bonus: the deathburst fix confirmed live

```
Dagny Thornhelm attacks The Foregone Conclusion for 7 damage.
The Foregone Conclusion has died.
[Stack] Deathburst (The Foregone Conclusion) enters the stack (size 1).
```

A **martial** kill — the exact path that previously waited for the next cast to
pump the queue. The `KickTriggerDrain()` in the `_Process` prune block works.

---

## Findings from the verification logs

### 1. `SummonSpirit` is the same silent-no-op class as the glyph bug

`Scripts/Systems/Combat/Effects/NecromancerEffects.cs:59-61`

```csharp
if (tile == null || !tile.HasMemorial) {
    s.Log("[SummonSpirit] Target tile has no memorial — cannot summon here.");
    return;
}
```

Fires **after** mana is spent and the card is discarded. Seen twice in one
fight (Spirit Wall, Final Escort) — two turns burned for nothing.

**Severity higher than the glyph bug**, because memorials are rarer than
un-glyphed tiles, so the failure rate is worse. Same fix shape as
`GlyphPlacementWouldLand`: a pre-cast legality probe that walks the effect tree
for the summon effect and refuses before `CheckCastRequirements` commits
resources. **Open.**

### 2. Winning the Convergence is mechanically indistinguishable from losing it

Verified across all three archives: `Victory`, `ConvergenceDefeat` and
`Abandoned` each award exactly `+25` school mastery.

The base award being outcome-blind is **documented design**
(`SaveManager.cs:484` — *"a lost timeline still taught you the school"*) and is
defensible. The gap is that there is no **additional** victory-only consequence
anywhere in the tree:

- `LoopRecord.Outcome` has exactly one non-UI reader — `EchoSeeder.cs:114` — and
  it treats `Victory` and `ConvergenceDefeat` **identically** (`||`).
- No UI anywhere lists past cycle outcomes.
- `convergence_won`, the permanent flag `ResolveConvergence` writes, has **one
  writer and zero readers** — I1 created a fresh dangling flag of exactly the
  kind this project keeps accumulating.

So today a player who beats the Fracture and a player who is wiped by it receive
the same points, the same echoes, the same next cycle, and no acknowledgement.
**Design decision needed before I6** (the conferral beat) — that is the natural
place for it to land, but it should be an explicit call, not a leftover.

### 3. Cosmetic: doubled Regalia carry line

```
[Regalia] Carrying 1/1 into cycle 4: enchanter_sovereign_will
[Regalia] Carrying 1/1 into cycle 4: enchanter_sovereign_will
```

Not a double-grant. `SeedCarriedIntoDeck` calls `SetCarried` twice on purpose —
once to consume the staging, once to **re-validate at seed time** (`MaxCarry` can
move if a shard was lost). Both calls print. `[Regalia] Seeded 1 Regalia into the
cycle deck (deck now 11 cards)` confirms one artifact, one seed. Log noise only.

---

## Outstanding

1. **`build.log` is 02:53 and predates every I1 file.** I1 demonstrably runs in
   the editor across three cycles, so it compiles — but there is no clean build
   record. **8 files uncommitted** against `f7a3dea`. Run
   `& .\tools\build-check.cmd`, then commit.
2. Fix `SummonSpirit` (finding 1).
3. Decide the victory consequence (finding 2).
4. **O1–O3** — the three Convergence paths, per spec §13 step 2. I1's
   `Convergence.Path` field is written by nothing yet; O1 is its first writer.
5. Still open from the Phase E half: glyph veto unverified in-engine (needs an
   Enchanter deck); `StepsDelta` unverified at a live table; `patrol_intel` inert;
   `LoreUnlock` dead; `DealRecord` has no `Steps` field.

### Additions to build_order_v4 §7 (scaffolding removal)

- `StrategicDebug.ResolveAllSeats()` and its `Resolve All Seats` button in
  `CampusGuildPanel.BuildDebugPanel` (joins the four already listed).
