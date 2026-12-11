# Session log 2026-12-08: procedural combat PC1 (the encounter director)

**Spec:** `docs/procedural_combat_pc1_templates_v1.md`. Rulings PD1 to PD4 taken at their defaults when Magos said to continue; PD4 (run the C10 and C11 verification lists first) was not done by Claude, since those are played, not read.

**State:** written to the Mac checkout (`~/Development/Fractured_Arcana`, branch `combat/c3-posts`, on top of `fde9551`). Uncommitted. **Not compiled, not played**: the session's shell has no dotnet or Godot.

## Files

New:
- `Scripts/Systems/Combat/Encounters/EncounterTemplate.cs`
- `Scripts/Systems/Combat/Encounters/EncounterDirector.cs`
- `Data/Encounters/encounter_templates.json` (Mountain Pass, Occupied Village, Siege Battery)

Patched (find and replace, each asserted to match once):
- `BattlefieldRoster.cs`: `BuildPressure` lifted out of `RollPressure`; `RecipeFitsTerrain`; `WasRecent`.
- `CombatManager.cs`: `EncounterDirector.Resolve` at the top of `ConfigureAndGenerateMap`; the template's deployment; the pressure block reads the template first; telemetry id.
- `CombatManager.Obstructions.cs`: the template's obstruction, after the debug and scripted checks.
- `CombatOutcome.cs`, `CombatManager.Outcome.cs`: `TemplateId`.
- `PlayerSession.cs`: `DebugTemplateId`.
- `CombatDebugLauncher.cs`: a Template dropdown ((none), (roll), then each id), set on launch and cleared on return.

## Where the build departs from the spec

1. **Telemetry.** No new column in the fights file, because existing files would stop lining up with their header. The template rides on the encounter id as `+tpl:<id>`.
2. **Inline pressure uses the pool's key names** (`repeat_every`, not `repeatEvery`), so one shape serves both files. The director parses it itself; `ParsePressurePools` is untouched.
3. **Arrivals in a debug fight** draw from the fight's own roster when the region has no pool (the launcher's region has none). This can bring a second copy of the leader into a debug slay fight.
4. **A fight with no region id never gets a template** (the Convergence hall is Siege tier with terrain Plains and would otherwise qualify).
5. **A template named in the launcher skips tier, terrain, roster and history checks.** It still stands down if the form set a different objective or forced a map the template does not list.

## Known consequences of existing rules

- Occupied Village on Warren gets no pursuit arrivals: Warren already has an arrival event, and rolled or template pressure never stacks on a recipe's own.
- A composition with authored waves drops the template's pressure.

## Verification owed (Magos)

The spec's section 9 list, unchanged, after a clean build. Then the gate in section 10: each template played twice and named blind.

## Not checked

- Whether `repeat_every` on an arrival draws fresh units each time.
- What `midpoint` resolves to on Spine and Terraces.
- That a forced barrier posts the slay leader behind the palisade.
