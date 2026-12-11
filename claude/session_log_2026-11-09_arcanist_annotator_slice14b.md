# Session log 2026-11-09: Arcanist slice 14b, the Annotator

Magos confirmed slice 14a (the leaf) works. Work now happens on the Windows checkout `D:\Development\Fractured Arcana` (HEAD b996469, with the user's own uncommitted changes present). Applied directly on device (scripts in `Claude outputs/slice14b/`: apply_wiring.py, make_cards.py, apply_schema.py; new files ArcanistAnnotatorEffects.cs, CombatManager.Annotator.cs). Combined md5 over files.txt (14 files): 44d4a7e7768cb145edfbb62f940399d5. Not compiled here (no dotnet on the device VM).

## Engine (class_identity_arcanist_v1 §3C, §5)
- **Strike the Clause**: status `clause_struck` (chip "Clause Struck") on the enemy, not a field on the intent, so a struck channeler keeps it from its Channel turn to its Release. While it holds: Release skips ApplyCasterRider; Imbue writes nothing; Shove moves nobody; ResolveStrike skips onAttack ability triggers and ImbueOnHit. SpendClause after ExecuteIntent removes it for Attack, RangedAttack, Release, Imbue and Shove (not for a Channel start).
- **Red Ink / Blot**: AnnotateEnemySpell(enemy, tile, value) before the release StrikeTile. First the caster's Unit.NextSpellPenalty (status `ink_blot`), then the first player unit with `red_ink` within 3 of the landing tile cuts by Unit.RedInkAmount and gains that much Charge. Both are one-shot. Only the generic channel release has damage, so only it is cut.
- **Purloin**: IntentTime.PurloinHook -> CombatManager.StealSpell. Valid: a Channel, Release or Imbue intent, not a ritualist or warp channeler, not the acting enemy. Takes Value (0 for an imbue), ThreatTiles as offsets from ChannelTile/TargetTile, the release rider mapped by StolenRider (same table as ApplyCasterRider), an imbue's element. The enemy's channel is broken off and its intent becomes Unknown (does nothing). PurloinEffect lands it at once on the chosen tile: damage plus bonus and the rider on enemies in the footprint; an imbue writes its element.
- **Targeting**: unit_then_tile `from_caster` (legal tiles measured from the caster). Requirement `enemy_casting`.
- **Predicate** target_has_buff (ChronoStatuses.Buffs).
- New effects: strike_clause, red_ink, blot_next_spell, purloin.

## Cards (full T1 to T4 ladders)
Strike the Clause / Correction (C); Red Ink / Crossed Out (U); Purloin / Ink Blot (U).

## Deviations from doc §3C
- Purloin is cast immediately on resolution, not "this turn".
- Purloin's bottom: enemies pay no mana, so "its next spell costs 2 more" became "its next spell deals 3 less damage" (Ink Blot).
- Red Ink is one-shot until your next turn.
- Strike the Clause also covers on-hit abilities and imbue-on-hit for melee and ranged attacks.

## Next (Arcanist)
The Humane Clause; metamagic (Widen, Extend, Twin Cast, Peer Review); structures (Focus Stone, Mirror Plane, Grand Apparatus); Cascade cards (Rapid Notation, Run-On Sentence); The Revised Edition; remaining §4 rewordings (Eldritch Catalyst, Omniscience, Repulsor Ring, Spell Fracture, Spell Prism).
