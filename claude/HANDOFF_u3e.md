# Handoff prompt — Fractured Arcana, U3e

*Paste everything below the line into a new Cowork session on the Mac.*

---

I'm continuing work on **Fractured Arcana** (Godot 4.6, C#, `net8.0`, `Godot.NET.Sdk/4.6.2`).
Repo on this machine: `/Users/ianthulin/Development/Fractured_Arcana`
(note: underscore here; the Windows clone uses a space — `D:\Development\Fractured Arcana`).

## Start here

1. Connect the repo folder to this session ("Add folder" in the desktop app).
2. `git fetch && git checkout u3-enemy-identity` — pushed, HEAD should be **`f4314c1`**.
3. Read these project docs before writing anything:
   - `claude/enemy_identity_spec_v1.md` — the plan. **§5a is U3e, the next phase.**
   - `claude/u3_playtest_results_2026-07-28.md` — what's built, what broke, what was learned.
   - `claude/session_log_2026-07-27_u3c_defensive_shapes.md` and `..._u3d_composition_keys.md`
     for the mechanics already shipped.

## Where the work stands

Branch `u3-enemy-identity`, commit `f4314c1` — **compiled clean and fully playtested,
all six runs pass.** Delivered so far:

- **U3a** intent cycles — `intentCycle` / `cycleLoops` on `UnitDefinition`, dispatched
  through `CycleKeyFor` in `CombatManager.EnemyIntents.PlanIntent`. Index advances at
  execution, not plan time. A `Channel` is half a beat and does not advance it.
- **U3b** trigger call sites — all seven triggers wired (`onSpawn`, `onDeath`,
  `onAllyDeath`, `onAttack`, `onStruck`, `onTurnEnd`, `everyNRounds`) plus `aura`.
  `UnitRegistry.wiredTriggers` fails validation for any trigger without a real call site.
- **U3c** defensive shapes — `chitin`, `veil` (auras), `retaliate`, `regrowth`, `mode_shift`.
- **U3d** composition — `bodyguard` (radius aura, `ApplyEnemyAuras`), `ritual` (capped +3),
  `summon_cadence`, `field_repair`.
- **Three fixes to pre-existing code:** companions never had `IsMartial` assigned;
  `Unit.AmbientDamageSource` pinned in `RulesManager.ResolveTop`; Riposte re-hooked onto
  `Unit.OnStruck` and the orphaned `PerformAttack` deleted.

## What I want to do next

**Phase U3e — the six resource-denial keys** from spec §5a: `tithe_aura`, `redact`,
`school_grudge`, `action_tax`, `binding_geas`, `overdraw_ward`.

This is the highest-value and by some margin the riskiest group — it attacks the
player's hand, mana and action economy, in a game whose round-to-round variance already
lives in the card draw. **Elite-gate all of them**, and expect to tune rather than
land them right first time. Two open decisions from spec §9 need rulings first:
`tithe_aura`'s targeting (entity-level `GameState.Mana` vs per-unit `Unit.Stats.Mana`),
and whether `redact` survives contact with playtest at all.

Note `GameState.EnemySpellCostIncrease` already exists — the player-side tax is a
sibling field, not a new system.

After U3e, **U3f** is chassis inheritance (spec §6): a `Chassis` field on
`UnitDefinition` collapsing 56 authored units onto ~20 tuned stat blocks with zero
change to the 953 pool slots.

## Build + verify loop

```bash
./tools/build-check.sh        # writes build.log to the repo root
```
Requires the .NET SDK (`brew install --cask dotnet-sdk`); .NET 10 builds the `net8.0`
target fine. **The Godot editor is not required for the build.** `build.log` lands in
the repo root, which is mounted into the session — so tell the agent "built it" and it
reads the compiler output directly, no copy-paste.

The build does NOT cover scenes, `.tscn` node paths, exported properties, or signal
wiring. In-engine smoke test is still mandatory. The harness is:
Campus → **"Combat Debug"** button → set every unit to 0 except the ones under test →
tick **"Stop on enemy triggers"** → Launch. Pattern to follow:
`claude/u3_playtest_guide.md`.

## Environment gotchas — please respect these

- **Never run git commands that touch the index from the agent session.** The device
  bridge mounts the folder without delete permission, so git creates `.git/index.lock`
  and cannot remove it, which blocks all my subsequent writes. This bit twice.
  `git add`/`commit`/`checkout` are obviously out — but **so are plain `git status` and
  `git diff`**, which refresh the index. Use `git --no-optional-locks status` / `diff`.
  `git log`, `git show`, `git remote -v`, `git rev-parse` are safe.
- **The cloud container has no outbound network** — apt, PyPI, npm, NuGet and Microsoft
  all refuse. Nothing can be installed there. All builds happen on this machine.
- There are 16 `debug_*` fixtures on this branch. They are scaffolding.

## Lessons from the last session — these cost real time

1. **Verify symbol names against the tree before asserting anything about a call graph.**
   I claimed `ResolveRetaliation` had zero callers based on grepping two invented names;
   it had two. Acting on that would have double-fired Riposte. A code comment also
   referenced `PerformMartialAttack`, which does not exist (`TryMartialAttack` does).
   Grep the real symbol, every time.
2. **Anything added to `Unit.ApplyDamage` must be checked against `CombatSim.Active`
   first.** Two bugs of this exact shape shipped into the file: `chitin` defaulted to 0
   at the R22 preview call site, and `bodyguard` sat after the sim gate. Both compiled,
   both ran correctly in a real fight, and both made the drag preview lie to the player
   at the moment of decision.
3. **No silent early-returns in trigger effects.** `ThornsEffect` returned quietly on a
   null striker, which made "the damage path didn't name a source" and "the ability is
   broken" indistinguishable from outside. It cost a full playtest cycle. Every
   early-return should log why.
4. **Prefer one central capture over threading a parameter through N call sites.**
   `source` was threaded through 9 of 84 `ApplyDamage` sites and quietly broke `veil`.
   Pinning it once in `RulesManager.ResolveTop` fixed all 75 untouched sites and keeps
   future effects correct for free.
5. **A refactor can orphan a live call site** by bypassing its container, not just by
   deleting a call. The U2 intent-AI migration stranded Riposte that way. Worth a sweep
   for other combat-layer methods with no callers.

## Scaffolding removal checklist (before ship, not now)
16 `Data/Units/debug_*.json`; `DebugEchoEffect`; the `debug_echo` case in
`CombatManager.Triggers.BuildTriggeredEffect`; its entry in
`UnitRegistry.knownAbilityKeys`; and the `ShowDebugIntentMarkers` marker line per
`claude/placeholder_intent_markers_2026-07-27.md`.

## Housekeeping
`tools/build-check.sh` is new and untracked — commit it with the U3e work.
`.git/index.lock` may still exist from the last session; `rm -f .git/index.lock` before
your first write if git complains.
