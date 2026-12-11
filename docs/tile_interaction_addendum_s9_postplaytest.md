# Tile Interaction — §9 Post-Playtest Fixes (2026-08-06)

*Supplements `docs/tile_interaction_spec_v1_1_addendum.md`. First live playtest
(it compiled and ran on Godot 4.6.2) surfaced two problems with the enemy
imbue. Both fixed directly on disk (`D:\Development\Fractured Arcana`) via
context-based edits — a fifth patch (`_imbue_fixes.patch`) failed to apply
because the `CombatManager.cs` spawn context had shifted under Magos's local
objective edits, so the changes were written straight into the on-disk files.*

## Symptom
An Ember Adept (`intentCycle: ["ranged_charge","imbue"]`) channelled, released a
blast onto empty ground, and later landed an 8-damage shot — but **never imbued a
tile**, and the imbue-intent beat executed as a plain shot.

## Bug A — `ImbueOnHit` unset on two of three spawn paths
`Unit.ImbueOnHit` was wired only in `CombatManager.EnemyIntents.cs` (the
`ConfigureEnemy` path). Two other def→unit copies never set it:
- `CombatManager.cs` ~4492 — the **reactive/debug formation spawn** (the path the
  test fight used).
- `CombatManager.cs` ~5026 — the **mid-fight summon** spawn.

So the test enemy spawned with `ImbueOnHit = None`, which made the on-hit rider
skip AND made `PlanImbue` bail to `PlanRanger` (its no-element fallback). Fix:
added `unit.ImbueOnHit = MapRecipe.ParseElement(...)` to both (now all three
paths set it). **Lesson: the roster has ≥3 enemy-construction sites; any new
def→unit field must be wired in all of them.**

## Bug B — rider only fired on a landed hit (Magos's design call)
The rider was gated on `LastStrikeVictim != null`, so a spell that hit empty
ground (target dodged) left nothing. Per Magos — *"the imbuement should hit
regardless of if the attack damages an entity; that's the fantasy of casting a
fire spell that ignites its surroundings"* — the guard was removed. It now
imbues `LastStrikeVictim?.CurrentTile ?? grid.GetTile(tile)`: the struck victim's
tile if there was one, else the aimed tile (the empty ground the shot hit). Fires
for any `ImbueOnHit` attacker on every resolved strike, hit or miss.

## Consequence to tune in the maps-and-packs pass
With B, a fire caster ignites ground on **every** attack. The two demo casters
also still carry the telegraphed imbue-intent beat (now working via A), so they
lay fire from TWO sources — rider + intent. That is likely too much fire from one
body. Options for the pack pass: drop the `imbue` cycle beat from enemies that
already ignite via attacks (let the rider be their whole fire-laying identity),
and reserve the telegraphed imbue intent for dedicated non-attacking imbuer
enemies. The `imbue` footprint (aim tile + radius-1) and `HazardStepCost` remain
the other knobs.

## Still uncompiled after these edits
Same caveat: the on-disk C# was not recompiled here. Braces/parens balance on
both touched files; `MapRecipe.ParseElement` and `grid.GetTile` resolve in scope.
Rebuild in Godot before trusting.
