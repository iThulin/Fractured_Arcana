# Session log 2026-11-09: Arcanist slice 14d, the Architect (structures)

Magos confirmed slice 14c (metamagic) passes. Applied on `D:\Development\Fractured Arcana` (scripts in `Claude outputs/slice14d/`: apply_wiring.py, make_cards.py, apply_schema.py; new file ArcanistStructures.cs). Combined md5 over files.txt (16 files): e74c35be6e78c48f764736f190182cb7. Not compiled here.

## Finding
Every existing Arcanist "structure" (Disintegrate's Nexus, Spell Prism's Prism and Charged Conduit, Magnum Opus's Singularity, Spell Fracture's Arcane Trap) went through `create_arcane_construct`, which ignored `kind` and every behaviour field and summoned the same attacking 12 HP ArcaneConstruct. The card text was false, and it broke the doc's structure rule (structures never attack).

## Engine (class_identity_arcanist_v1 §1, §3D)
- **ArcaneStructures** (static, reset per combat in InstallAnnotatorHooks): entries {Body, Owner, Kind, radius, charge, cost, split, bonus...}. Bodies come from the summon seam (new cases focus_stone, mirror_plane, grand_apparatus, nexus, prism, singularity: DummyUnitScene) and are then made stationary, attackless and IsStructure (no deck, no selection, not a survivor; enemies may break them).
- **StructureSpellHook** (PersistentEffect for the fight, installed on first raise): Focus Stone +damage when the caster is adjacent; Mirror Plane bounce (single-target spell aimed at your mirror goes to the nearest enemy within 3, +damage; SelectUnitTarget's enemies_only lets you aim at your own mirror); Prism split (a single-target spell at an enemy within split range also hits the nearest N / all others near it, full value); Singularity Charge per spell cast within its radius; casting circle damage per Charge, spent on resolve with consume/refund fractions.
- **Turn start** (after TickNames): Nexus Charge per turn and pulse damage; Apparatus Charge = min(3, structures) + its own per-turn bonus; Singularity pulse.
- **Range**: ExtendRange also adds FocusRange (adjacent Focus Stone). **Cost**: ManaCost.EffectiveAmount adds the Nexus discount for casters within its radius.
- **Casting circle**: a tile mark (HexTile.SetCastingCircle, a "◎" label), not a unit; GameState.OnCastingCircleChanged.
- New effects raise_structure, casting_circle, move_structures; predicate near_structure (or_target).

## Cards
- New, full ladders: Focus Stone / Attune (C), Mirror Plane / Glancing Ray (U), Grand Apparatus / Rearrange (R).
- Spell Fracture bottom becomes **Focus Shard** (doc §4's Focus Stone, renamed to avoid a name clash), full ladder.
- Spell Prism top: real Prism (split to 1/2/3/all); bottom: "Draw a casting circle" (doc §4), ladder rewritten for the circle.
- Disintegrate bottom (Nexus): effect type switched; text and tier fields already matched.
- Magnum Opus bottom (Singularity): reworded to what it does now (Charge per spell cast within its radius; T4 pulse). The old "all spells within 3 also resolve on its tile" was not kept: it would have hit your own crystal.
- Repulsor Ring (doc §4): top deals damage on the ring (no push), bottom is shield + Charge (no pull); it had no ladder, now has T1 to T4.

## Deviations
- Mirror Plane occupies 1 tile, not 2, and bounces any single-target spell aimed at it, not only bolts.
- Grand Apparatus's bottom moves your structures toward you (no per-structure choice).
- Glancing Ray: "+3 if you or the target is adjacent to one of your structures" (no bolt path test).

## Next (Arcanist)
Rapid Notation, Run-On Sentence, The Humane Clause, The Revised Edition; Omniscience rewording (exile the first 3 cards cast).
