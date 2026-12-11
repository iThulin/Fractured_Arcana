# Session log 2026-11-09: Arcanist slice 14c, the Reviser (metamagic)

Magos confirmed slice 14b (Strike the Clause, Red Ink, Purloin) works. Applied directly on the Windows checkout `D:\Development\Fractured Arcana` (scripts in `Claude outputs/slice14c/`: apply_wiring.py, make_cards.py, apply_schema.py; new file ArcanistMetamagicEffects.cs). Combined md5 over files.txt (10 files): d94e3795678f290b45cdb0e4d9b65067. Not compiled here.

## Engine (class_identity_arcanist_v1 §3B)
- **MetamagicModifier** (PersistentEffect, TurnsRemaining 1 so it lapses at the owner's next turn start). OnSpellCast arms it for the matching caster (own, or with AllyOnly an ally within AllyRadius), applies bonus damage (flat plus BonusPerBuff per ChronoStatuses buff on the single target) via BonusSpellDamage, and mutates the cast's TargetSet (same object as the StackItem's): Widen adds every enemy adjacent to the single target; Twin adds the nearest other enemy within 3 and multiplies the top stack item's Snapshot.DamageMultiplier by 0.6. Widen/Twin wait for a single-enemy cast. OnSpellResolved unwinds the bonus and expires it (armed guard, as QueuedSpellModifier).
- **AllyCastPayoff**: this round, each ally spell resolved within 3 pays Charge and draws, up to Cap.
- **Extend**: Unit.NextSpellRangeBonus / NextSpellIgnoresLos; CombatManager.ExtendRange / ExtendIgnoresLos are added to the unit, tile, empty-tile and two-step first-pick range checks, and skip the unit LOS and full-cover checks. Reset at the top of the cast success block (before resolution, so an Extend cast arms the spell after it). The drag highlight still shows the printed range.
- New effects: metamagic (widen, twin, bonus_damage, bonus_per_buff, ally, radius, label), ally_cast_payoff (charge, draw, cap), extend (range).

## Cards (full T1 to T4 ladders)
Widen / Margin Shot (C); Extend / Distant Ward (C); Twin Cast / Second Copy (U); Peer Review / Seminar (U). Eldritch Catalyst top rewritten per doc §4 (+2 damage per buff on its target; ladder 3, 3+1, 4+1, 4+2 and 1 Charge); it no longer uses queue_next_spell_modifier's extra targets.

## Deviations
- Twin Cast picks the second target automatically (nearest other enemy within 3 of the first), not by a second click.
- Peer Review's ally spell is Widened only if single-target (same rule as Widen).
- 60% uses the existing DamageMultiplier rounding (nearest, not up).

## Next (Arcanist)
Structures (Focus Stone, Mirror Plane, Grand Apparatus; Spell Fracture bottom becomes Focus Stone), Rapid Notation, Run-On Sentence, The Humane Clause, The Revised Edition, and the rewordings of Omniscience, Repulsor Ring, Spell Prism.
