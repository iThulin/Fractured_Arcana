# Session log — 2026-07-27 — U3a (intent cycle) + U3b (trigger call sites)

Implements phases U3a and U3b of `claude/enemy_identity_spec_v1.md`.
Branch **`u3-enemy-identity`**, cut off `Overworld-rework` (`09b613d`), tree was clean.
Work is **uncommitted** — review and commit from a normal terminal.

## User rulings that shaped this
- Scope: U3a + U3b only (the two prerequisite phases). No ability keys yet.
- New feature branch rather than editing `Overworld-rework` in place.

## Verification standing — read this first

### The static-only era is over — this branch COMPILES
**`dotnet build FracturedArcana.csproj -c Debug` → Build succeeded, 0 errors, 2 warnings,
3.67s.** Both warnings are pre-existing and in files this branch does not touch
(`PainterlyGrassTuner.cs` CS0108, `FogOfWarManager.cs` CS0162). **The six modified
files produce zero diagnostics.**

Setup, for every future session — this ends the caveat that has ridden the last four
session logs:

- **No .NET 8 install was needed.** The machine already had SDK **10.0.103**, which
  builds this project's `net8.0` / `Godot.NET.Sdk 4.6.2` target fine.
- **The Godot editor is not required.** `Godot.NET.Sdk` is an ordinary MSBuild SDK and
  `GodotSharp` restores from NuGet, so a plain `dotnet build` yields real C# errors
  including source-generator output. Output lands in `.godot/mono/temp/bin/Debug/`.
- **`tools/build-check.cmd`** (added this session) wraps the build, verifies `dotnet`
  is on PATH, and tees output to **`build.log`** at the repo root. `build.log` is
  gitignored and the repo root is the folder mounted into Cowork sessions — so an
  agent reads the compiler output directly, with no copy-paste. Confirmed working.
- Run it from anywhere; the script self-locates via `%~dp0..`. Invoking
  `dotnet build FracturedArcana.csproj` from a home directory fails with MSB1009 —
  that is a wrong-cwd error, not a project error.

What the build still does NOT cover: scenes, `.tscn` node paths, exported-property
wiring, signal connections, and everything else that only exists at runtime. **The
in-engine smoke test below remains mandatory.**

### Static validator (retained — it checks a different class of bug)
A symbol-level validator (run from a heredoc; no file added to the repo) replacing the
old bracket-delta check. **1224 checks, 0 failures.** It verifies data/code invariants
the compiler cannot see, against the live tree rather than against this document:

1. brace/paren/bracket deltas unchanged vs `HEAD` on all six touched files
2. every `_behaviorPlanners` key resolves to a defined `EnemyIntent Plan*(Unit)` method
3. `CycleToken` has an arm for every planner key, discard arm last
4. `UnitRegistry`'s `knownKeys ∪ cycleOnlyKeys` **==** the planner map (the doc's stated invariant, now machine-checked)
5. every `wiredTriggers` entry has its literal call site present in the named file
6. `OnStruck` is raised in `Unit` and subscribed at all three spawn sites; `FireEnemySpawnTriggers` called at both definition-spawn sites
7. every `knownAbilityKeys` entry has a dispatcher `case`; every `return new XEffect(` names a defined class
8. every `Data/Units/*.json` key matches a real `UnitDefinition` field; every `behaviorKey`, `intentCycle` beat, ability key and trigger legal; ability cap ≤2; `deathburst` unit params resolve
9. all seven triggers have at least one authored unit exercising them

Types, nullability, overload resolution and async correctness are now the compiler's
job (above), not this script's.

---

## U3a — the intent cycle

Six behaviour keys vary only *who* a unit walks at, which is invisible at decision
time and answered the same way every time (spec §1a). The cycle adds the axis that
was missing: a unit whose beat 3 differs from its beat 1.

### Schema (`UnitDefinition`)
```json
"intentCycle": ["hold_ground", "hold_ground"],
"cycleLoops": false
```
Both additive — absent fields deserialize to `[]` / `true`, so **every one of the 62
pre-existing units plans identically to before**. That parity is asserted in
`AssertParityAndRoundTrip`, not merely intended.

### Dispatch
`PlanIntent` now resolves its key through `CycleKeyFor(enemy)`:
- empty cycle → `BehaviorKey` (the entire legacy roster)
- looping → `IntentCycle[index % n]`
- non-looping and spent → falls back to `BehaviorKey` — this is what makes *openings*
  expressible (wind up once, then fight normally forever)

Cycle beats name planners from the **same catalog** `BehaviorKey` draws on, so a
script is written in the vocabulary the AI already speaks. This generalizes the
`mimic` key specced in `archmage_unique_units_v1.2` §4 and never built, rather than
special-casing one elite.

### Two decisions worth knowing
**The index advances at EXECUTION, never at plan time.** `PlanAllEnemyIntents` runs
at the tail of every enemy phase; advancing there would burn a beat per *planning
pass* instead of per *action*. More importantly, the stun/postpone branches `continue`
before the advance, so a fizzled beat is **retried next round rather than silently
skipped** — a Chronomancer stunning a scripted unit delays its script instead of
letting it cheat forward.

**A `Channel` does not advance the index.** A channel is half a beat; the `Release`
that follows completes it. So a `ranged_charge` entry in a cycle costs two
activations and cannot be severed mid-channel. `ExecuteIntent`'s improvise path now
writes its plan back to `enemy.CurrentIntent` so this read sees the kind that
actually executed (a mid-round spawn can improvise a Channel).

### New planner: `hold_ground`
Braces, strikes nothing — the wind-up beat. Deliberately **cycle-only**: a unit whose
base routine were `hold_ground` would stand still for the whole fight, so the
registry rejects it as a `BehaviorKey` with a distinct message. New concept in the
validator: `cycleOnlyKeys`.

### §7a compliance
This does **not** violate `combat_ui_v2.1` §7a's ban on exact-move intent preview. A
cycle is a *stated rule*, not a solved turn — no AI simulation, no drift surface, no
lockstep maintenance. It is the strongest version of the position §7a already took.

Per that doc's own mimic note the marker telegraphs **one step ahead**:
`CYC2/3>KIT` — beat 2 of 3, kiting next. `CYC-/2` = a spent opening. Tokens are
`GRD ADV BIG WEK HLD KIT CHN`, plain ASCII on purpose (the `Label3D` font is only
known to cover the six glyphs already in use; a tofu box is worse than no marker).
Legend updated.

### Files
| file | change |
|---|---|
| `UnitDefinition.cs` | `IntentCycle`, `CycleLoops` |
| `Unit.cs` | `IntentCycle`, `CycleLoops`, `IntentCycleIndex` |
| `CombatManager.cs` | copy both fields at **both** def→unit spawn sites |
| `CombatManager.EnemyIntents.cs` | `CycleKeyFor`, `PlanHoldGround`, planner-map entry, index advance, `CycleToken`, marker + legend |
| `UnitRegistry.cs` | `cycleOnlyKeys`, per-beat validation, deadlock check, round-trip probe extended |

### Fixtures
- `debug_cycle_opener` — "Slumbering Thing", `[hold_ground, hold_ground]`, `cycleLoops:false`, then `melee_advance` forever. The Lagavulin opening.
- `debug_cycle_rotator` — "Master of Three", `[melee_advance, ranged_kite, ranged_charge]` looping, range 3. The mimic; also exercises the Channel-doesn't-advance rule.

---

## U3b — the five missing trigger call sites

`archmage_unique_units_v1.2` §5 defines seven triggers. **Two** had enemy call sites.
The other five were authorable in JSON and validated clean while doing nothing —
the same silent-no-op trap that nearly put `shield_self`/`apply_bleed` onto unit JSONs.

| trigger | call site | mechanism |
|---|---|---|
| `onDeath` / `onAllyDeath` | `QueueDeathTriggers` | unchanged |
| `onSpawn` | `FireEnemySpawnTriggers` | fires **inline**, mirroring `FireItemSpawnTriggers` and §5's initial-state carve-out |
| `onAttack` | `ResolveStrike` tail | the one point both strike paths meet |
| `onStruck` | `Unit.OnStruck` → `HandleUnitStruck` | new event, subscribed at all three spawn sites |
| `onTurnEnd` | `RunEnemyTurn`, after `ExecuteIntent` | before the drain, so it shares the intent's resolution window |
| `everyNRounds` | `RunEnemyTurn`, head of activation | `roundNumber % n == 0` |

New shared helper `QueueAbilityTriggers(carrier, trigger, target)` — the single entry
point for every non-death trigger. `QueueDeathTriggers` keeps its bespoke form
because its context is a *corpse* (carrier is null, or is somebody else), which the
shared signature cannot express.

`QueuedTrigger` gains a dedicated `TargetUnit` rather than reusing the item path's
`ItemTarget`, so the enemy-Def path never reads item-only fields.

### Three choices to review
- **`onAttack` is hooked in `ResolveStrike`, not `StrikeTile`.** `StrikeTile` has two
  exit paths (stack route and direct route); both funnel through `ResolveStrike`, which
  is also where `LastStrikeVictim` is set. One call site that cannot be bypassed.
- **`onStruck` fires only when the unit lost HP and survived.** A fully-absorbed hit is
  not a wound; a fatal one is `onDeath`'s business. Ordered before the death check in
  `ApplyDamage` (82 callers, so it is the real choke point).
- **`everyNRounds` reads the GLOBAL round counter, not a per-unit tally.** Deterministic,
  save-safe, and legible — "every 3rd round" is readable off the phase banner, where a
  per-unit countdown would drift silently every time a unit lost a turn.

### Validator: the check that was missing
`wiredTriggers` now sits alongside `knownTriggers`. `knownTriggers` is what the
*schema* allows; `wiredTriggers` is what the *engine calls*. Authoring a trigger in
the first set but not the second now fails validation with
`Trigger 'X' has NO enemy call site — silent no-op` instead of shipping dead content.

### Fixtures
The ability cap is 2 per unit, so the seven triggers need three probes:
`debug_probe_alpha` (onSpawn + onAttack), `debug_probe_beta` (onStruck + onTurnEnd),
`debug_probe_gamma` (everyNRounds n=2 + onDeath — proves the new helper did not break
the old path). All carry the new `debug_echo` key, which does nothing but announce
its trigger, victim and round through `UIContent.FormatLogLine`.

---

## Deliberate deviation from the spec

**Auras and the three new `IntentKind` members (`Summon`, `Ritual`, `Shift`) were NOT
built.** The spec put `ApplyEnemyAuras()` in U3b and the intent kinds in U3a, but no
aura ability and no summoning/ritual ability exist yet, so both would be dead code —
against this project's standing rule that no ability ships without a unit that uses
it. Each lands in the same diff as its first consumer: `Shift` with `mode_shift`
(U3c), `Summon`/`Ritual` and the aura recompute with `summon_cadence`/`ritual` and
`chitin` (U3c/U3d). The U3a exit criterion does not depend on them.

## Smoke test — required before U3c
Open the Combat Debug Launcher (now lists **67** units) and:

1. **`debug_cycle_opener`** — rounds 1–2 it braces (`◆`, marker `CYC1/2>GRD` then
   `CYC2/2>ADV`); round 3+ it advances and swings, marker `CYC-/2`. If it braces
   forever, the non-looping fallthrough is broken.
2. **`debug_cycle_rotator`** — melee → kite → channel → release → repeat. Confirm the
   **channel round does not advance the index** (`CYC3/3` should persist across both
   the channel and the release).
3. **Stun a scripted unit** (Adept/Chronomancer) mid-cycle — it must **repeat** the
   fizzled beat next round, not skip it.
4. **`debug_probe_alpha/beta/gamma`** — read the action log. Each `Echo` line must
   appear exactly once at its moment: alpha on deployment and after each strike, beta
   when wounded (and *not* on a hit its armour ate whole) and at the end of each of its
   actions, gamma on rounds 2/4/6 and once on death.
5. **Regression** — play one ordinary encounter with no scripted units. Behaviour must
   be identical to `HEAD`; the parity assertion covers the data, not the fight.

## Still open
- Nothing has been played. The branch compiles clean, but `mode_shift` and `bodyguard`
  (U3c/U3d) mutate live combat state and remain the two most likely to break in ways
  neither the compiler nor the validator can see.
- Auras, the three intent kinds, and all 16 ability keys are unbuilt — U3c onward.
- `roundNumber` is private to `CombatManager`; if `everyNRounds` ever needs to survive
  a save/load mid-combat, that field's persistence should be checked.
- The 5 new debug fixtures are scaffolding. Removal checklist: the 5 JSONs,
  `DebugEchoEffect`, the `debug_echo` dispatcher case, and its `knownAbilityKeys` entry.
