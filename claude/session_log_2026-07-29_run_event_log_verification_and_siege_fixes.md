# Session log — 2026-07-29 — Warfront playtest: fixes verified + innate stances, siege spawn sizing, self-strike guard

Same session as the other 2026-07-29 logs. Two files written **uncommitted — user to compile, verify, commit**: `CombatManager.cs`, `CombatManager.EnemyIntents.cs`. Source: warfront run console log (dustreach Siege ×2, Ruslan Vane's first fielding — and death).

## Verified live in this log
`[companion starter deck]` (Seraphine, both fights) · wizard HP carry (`Salordell leaves at 14/20` → `fields at 14/20`) · ward-bound defenders (`[Bulwark] Proctor_1/2 takes Invigilator as its ward` — both picked the non-bulwark elite, planted beside it) · overlays walls-only (no fill regressions reported). Playtest also demonstrated the injury/permadeath economy end-to-end: corruption tier-3 wipe → Ruslan Vane DIES (24 < 30%), Seraphine 1 lunation, 90g forfeited.

## Fix 1 — stances: root cause + INNATE ruling
`Stances:0` on Ruslan despite `berserk,reckless` in his JSON. Data path subtlety: **`CompanionDefinition.TrainedStanceIds` carries the `[JsonPropertyName("availableStanceIds")]` alias** — the JSON's authored list deserializes INTO TrainedStanceIds (the field comment claims otherwise; there is NO `AvailableStanceIds` C# field). The actual gate was spawn's `Math.Min(stanceSlots, …)` where `stanceSlots = MartialStanceSlots => TrainingGroundsTier` = 0 with no building → empty list → switcher (correctly) hidden.
**User ruling: innate stances.** Spawn now fields every stance on the companion's list, uncapped. Training Grounds keeps stat bonuses; the campus Training tab's LEARN cap still reads MartialStanceSlots (with the authored pair pre-filling the list, learning a 3rd needs tier ≥3 — flagged as a follow-up balance knob).

## Fix 2 — Siege dropped its 4th enemy
`ERROR: Not enough enemy zone tiles (wanted 4, have 3)` both fights: `HexGridManager.EnemySpawnCount/PlayerSpawnCount` are fixed exports (3/3) and the spawn zone BFS stops at that count. Two-layer fix in CombatManager: (a) `ConfigureAndGenerateMap` sizes both counts from real headcounts before map gen — enemies from `EncounterContextCarrier.Current.Enemies.Count`, players from `1 + GetActiveParty().Count`; (b) reactive-spawn shortfall now WIDENS the zone ring-by-ring over walkable tiles instead of silently dropping spawns (`[Spawn] Enemy zone widened…`), erroring only if the map physically runs out of ground.

## Fix 3 — unit strikes itself
`Brute_1 strikes its own ally Brute_1 for 13!` then died. `ResolveStrike` re-reads the locked tile's occupant; Compel had pulled Brute_1 onto its own aimed tile → the friendly-fire branch hit attacker==victim. New guard branch: `victim == attacker` → whiff ("strikes at the ground beneath it!"). Push-into-harm friendly fire against OTHER allies intentionally preserved.

## Retest recipe
Field Ruslan (or any martial): `Stances:2` in the spawn line, two stance buttons, switch costs 1 AP once per turn. Siege fight: 4 enemies actually spawn, no zone error (or a `widened` info line). Compel/push an enemy onto its own intent tile: whiff line, no self-damage.
