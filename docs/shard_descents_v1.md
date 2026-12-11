# Shard descents v1: authored fights for each shard (outline, 2026-11-11)

Status: outline accepted by Magos on 2026-11-11. **Not built, and not to be built yet.**
Magos has planned combat features that are not in the combat system yet, and the full
mechanics wait for them. This doc exists so the idea is not lost.

Read with `docs/shardfall_v1.md` (rules S1 to S7) and `docs/shardfall_v1_addendum.md` (H3,
the frame these fights plug into).

## Why

Magos: the shard expeditions are unique enough to deserve their own mechanics and scripted
fights. Unique fights leading up to the shard matter for the feel and theme of the game.
The H3 frame as first built fills its stages with two random regional fights and a boss
made of three stock archetypes named "The Warden".

## The case against, kept in view

Six shards with three fights each is eighteen bespoke encounters. That is the largest
content commitment in the game, on a feature a player sees one sixth of per timeline.
The answer is to author rules, not eighteen separate fights.

## The pattern: one signature rule per shard, escalated three times

Each shard has one mechanic that exists nowhere else in the game, taken from its school.

| Fight | Job | What is authored |
|---|---|---|
| Outer wards | Teach the rule against weak enemies | The rule, a map, a small roster |
| Inner guard | Twist the rule, with an objective that is not "kill everything" | One variation, an objective |
| Guardian | A named boss who uses the rule against the party | The boss and its phases |

Six rules, six bosses, twelve lighter fights that reuse their shard's rule.

## Rulings (Magos, 2026-11-11)

| # | Ruling |
|---|---|
| D1 | Build one shard end to end first to find the pattern, then the rest. |
| D2 | The first is **Deathless** (Necromancer). |
| D3 | The boss and the rule are fixed, the same every timeline. The outer wards and inner guard vary (authored rule over rosters that change). |
| D4 | Finish the Shardfall plumbing first (H4 to H6). The fights slot into the H3 frame. |
| D5 | Wait for the planned combat features before building the full mechanics. |

## The six signature rules (first sketches, liked by Magos)

| Shard | School | Vault | Signature rule |
|---|---|---|---|
| axiom | Arcanist | The Infinite Athenaeum | The vault copies every spell the party casts and casts it back next round |
| binding | Enchanter | The Bound Vault | Enemies are tethered in pairs. Damage to one is shared, and a broken tether enrages the other |
| deathless | Necromancer | The Deathless Reliquary | Nothing stays dead. The fallen rise unless their grave tile is held or sealed |
| moment | Chronomancer | The Stilled Hour | The round rewinds at intervals. Positions reset, spent cards do not |
| schema | Tinker | The Pattern Sanctum | The room is a machine. It rebuilds itself each round, and the layout is the enemy |
| primal | Elementalist | The Primal Heart | The battlefield's terrain cycles through elements, and each favours one side |

Magos: the Tinker rule is a bit vague, though the idea is understood. It needs a concrete
form before it is designed. Each rule should also read as a preview of the pinnacle its
shard unlocks (see the pinnacle table in `docs/shardfall_v1.md`).

## Deathless, the first: starting notes

Nothing here is ruled beyond the signature rule.

- **Rule:** an enemy that falls leaves a grave on its tile. At the start of a later round
  it rises there, unless a unit of the party stands on the grave or the grave is sealed.
- **Outer wards (teach):** few, weak dead. The lesson is that killing is not finishing.
- **Inner guard (twist):** an objective such as sealing a number of graves, or reaching and
  breaking the thing that raises them, while the dead keep rising.
- **Guardian (turned on the party):** a named boss whose phases use the rule against the
  party, for example by raising the party's own fallen, or by moving graves.
- **Open:** how a grave is sealed (a card, an action, a turn spent standing on it), how
  many rounds before a rise, what the Necromancer class itself can do with graves.

## What exists that this can use

- `EncounterDefinition` has `MapRecipe` (forces a battlefield), `Objective`
  (`CombatObjectiveDef`) and `Waves` (`ReinforcementWave`).
- The school exams (`Data/Encounters/declaration_exams.json` and their fights) are a
  precedent for a scripted, school-flavoured fight.
- `BuildGuardianEncounter` in `ExpeditionManager.cs` is the stock boss to be replaced.
- The H3 frame: `ContinueDescent`, `DescentZoneAt`, `OfferDescent`,
  `ShardZone.DescentStage`.

## Order when the time comes

1. Magos's planned combat features land.
2. Deathless is designed in full on paper and ruled.
3. Deathless is built end to end and played.
4. The pattern is corrected from that play, then the other five follow.
