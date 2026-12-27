# Headless combat player v1.1 addendum: damage ledger and region pools

25 December 2026. Extends `docs/headless_combat_v1.md` and the runner in
`tools/combat_playtest/`. Ports the per-card, per-enemy and region-pool
reports from the retired fight simulator (PR 2, session log
`claude/session_log_2026-12-18_fight_simulator.md`) into this player.
No new combat resolver, policy change, save field or balance change.

## Damage ledger

* One debug-only listener on `Unit.DamageResolved`, the single hook added
  after mitigation in `Unit.ApplyDamage`. Nothing in the rules listens to it.
  The listener is attached when the headless fight starts and removed when
  its report is written.
* Count every resolved hit that removes health, shield or armour. Health
  lost is `damage`. Shield plus armour spent is `mitigated`.
* Attribute a hit by its source unit.
  * A party hero whose current play is open: the play's key. A play opens
    when the policy casts a card half (`card|<blueprint>|top|<half name>`
    or `bottom`), strikes (`strike`) or uses a technique
    (`technique|<id>`). It closes at the hero's next play, at end of turn
    and at the start of each round. Damage that resolves later in the same
    turn through the trigger stack still belongs to that play.
  * A party hero with no open play: `other|<hero id>` (reactions, free
    strikes, auras, damage on the enemy turn).
  * Any other player side unit (a summon, a wall, a ward): `ally|<type>`.
  * An enemy: `foe|<type>`, where type is the unit's `DefinitionId`.
  * No source unit (hazards, burns, falls): `none|<victim side>`.
* A kill is credited once per unit, to the hit that takes it to 0 health.
* Plays are counted when the policy's existing success checks pass. A cast
  counts once per resolved half. A strike or technique counts once.

## Enemy ledger

One row per enemy unit (not structures) seen in a round snapshot or in a
damage event: `type`, `name`, `firstRound`, `dealt` (health the party lost
to it), `taken` (health it lost from any source), `killed`.

## Report fields

`report.json` gains two arrays, kept in every battle record including
attrition stages and campaign battles:

* `sources`: `key`, `side` (party, ally, foe, none), `actor`, `plays`,
  `hits`, `damage`, `mitigated`, `kills`.
* `enemies`: the enemy ledger above.

## Region pool cases

* A block may hold `pool` with `region`, `tier`, `entry` and `terrain`.
  Each may be one value or a list. `region`, `tier` and `entry` accept
  `"*"`, and that is their default. `terrain` is an overworld terrain name
  and defaults to `Grassland` (the base palette of every region today).
* Expansion reads `Data/Regions/<region>.json` `encounterPools`. Each
  concrete case names one region, tier and composition index, with
  `map` set to `pool`. The shuffle and the map `seed` vary as for any block.
* The encounter is built by `EncounterPoolLoader.BuildDefinition`, the same
  builder the strategic map uses. Enemy strength is the region's
  `enemyDifficultyMult`, as on the map. The case's `difficulty` is still the
  scenario multiplier stored in the test guild (default 1). The pool's own
  map recipe, objective and waves apply. No template is forced.
* The fight launches through the debug launcher like every fixed case, and
  the deployment check still requires the requested school, companion and
  map seed. It also requires the pool encounter id and no active template.
* Pool cases exclude `follow`, `expedition`, close starts and field test
  rosters.

## Aggregates

`run.py export` adds, when any record carries a ledger:

* `cards.csv`: party plays by `key` and `actor`, with plays, hits, damage,
  mitigated, kills, the number of battles used in, damage per play, and
  the win rate of battles where it was used.
* `enemies.csv`: by enemy type, with appearances, battles, kill rate,
  dealt and taken per appearance, the party's loss rate in battles with it,
  and a z score of dealt per appearance among types with at least 10
  appearances.
* `damage.md`: enemy types with an absolute z of 2 or more, the damage split
  between cards, strikes, other party damage and allies, and cards seen in
  a hand snapshot that were never played.
* `summary.csv` gains `region` and `tier` groups for pool cases.

## Not in scope

The dashboard (`balance.py`, `balance.js`) does not read the ledger yet.
That needs its own ruling on how ledgers pair across compared batches.
