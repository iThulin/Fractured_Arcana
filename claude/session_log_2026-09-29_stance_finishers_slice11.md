# Session log 2026-09-29: stance finishers (building slice 11)

Magos confirmed slice 10 works. Ruling in force: one finisher per signature stance.

## Built (patch `stance_finishers_slice11_2026-09-29.patch`, applied on device, md5 match)

- `ManeuverDefinition.Stance`; effect Param now documented for `status`.
- `ManeuverRegistry`: `_byStance` / `ForStance`; stance finishers skip the weapon-class index; validator (signature stance, drainAll + isFinisher, no weaponClass; status, self_shield, ally_shield, all_adjacent rules).
- `CombatManager.Maneuvers`: `StanceFinishersFor` (Proving Grounds + active signature stance), tray lists them (header for an unclassed martial), block reason refuses out-of-stance, `all_adjacent` targets, `status`, `self_shield`, `ally_shield` resolution.
- `CombatManager.TrySwitchStance`: disarms an armed finisher.
- 10 JSONs in Data/Maneuvers (see design §18c).
- training_grounds.json and TrainingGrounds header text.

## Review (subagent)

No compile issues found; all 10 JSONs pass the validator by walk-through. Fixed: disarm on stance switch; reject a stance maneuver that also names a weaponClass; Long Patience's Vulnerable (inert for it) replaced by a heavier hit and Root 2.

Design doc §18 written. Next: slice 12, the Administrator (wizard absent from dives by default), summon, Sally Port, remote casting, The Hand.
