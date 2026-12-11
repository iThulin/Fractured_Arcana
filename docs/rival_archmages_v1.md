# Rival archmages v1: each archmage as a player (proposed 2026-11-10)

Status: proposal. No code is changed by it. Rulings needed are in section 6.

**Asked (Magos, 12:17):** patrols need to be increased. Each province should simulate behaviour
as part of its ruler's effort to alter the world around it. Each archmage should act as an
independent player who is trying to do all of the things the player is working towards.

## 0. The case against, first

1. **A true second player is a second game.** An archmage that builds a deck, fights card
   battles and manages a castle needs AI for every system the player touches. None of that is
   seen unless it surfaces on a map.
2. **Simulation the player cannot read is noise.** The moon tick already moves stability,
   border pressure, fronts, annexation, supply caches and corruption. Little of it reads as
   someone's decision.
3. **The gap is agency and visibility, not more simulation.** A rival feels like a player when
   it has a stated aim, visible agents acting on it, and progress the player can race or block.

Confidence that a plan layer over the existing tick gives the "other players" feel without a
second game: moderate. It rests on the plans being shown and being interruptible.

## 1. Thesis

Each archmage holds one **plan** per moon, chosen from the same verbs the player has. The plan
is shown on the strategic map. In the field, that archmage's patrols carry the plan out, with
the intent display built in P5. A plan has a progress bar. The player can race it, block it or
ignore it.

## 2. Plans (the player's verbs, mirrored)

| Plan | Player's version | What the archmage does | How the player interferes |
|---|---|---|---|
| Expand | Hold provinces | Pushes a front or an annexation bid (exists) | Defend, or win influence there |
| Fortify | Guards and anchors | Posts guards in a province it rules | Beat the guards |
| Gather | Stashes, shrines, caches | Patrols raid small sites; its supply stock rises | Take the sites first, beat the patrol |
| Seek | Shards | Sends a party to a shard zone; arriving first, it holds the shard | Get there first, or take it back |
| Court | Influence | Raises its standing with a neighbour court | Outbid it |
| Hunt | (aimed at the player) | Hunters enter the province the player is in | Dodge, outlast, fight |

## 3. What exists and is reused

- `KingdomTickSimulation` (stability, pressure, fronts, annexation), `SupplyCacheSystem`,
  `CouncilTick`, `CorruptionSpread`: these become the effects of Expand, Gather and Court.
- `ProvinceField` (guards, site fill) and P5 patrol intents and raids: the field's side.
- `ArchmageDefinition` (one per archmage): gains plan weights, so each has a temperament.

## 4. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| R1 | Plan data on each kingdom, a chooser at the moon tick, the plan shown on the province card and map. No new effects: it names what the tick already does. | You can say what each neighbour is trying to do this moon |
| R2 | Field patrols are spawned from the plans of the province's ruler and neighbours, and their intents come from the plan | A patrol's behaviour in the field matches its ruler's plan on the map |
| R3 | The new verbs: Fortify, Gather with a real yield, Seek (the shard race) | You lose a race for something once, and win one once |
| R4 | Temperament: plan weights per archmage, and reactions to what the player did last moon | Two archmages feel different |

## 5. Risks

- **Seek can take a shard the player needs.** It must be recoverable, or the timeline can be
  lost off screen.
- **Eight rivals acting every moon is a lot of news.** The desk needs one line per rival, not
  a report each.
- **The field stages P6 and P7 are not done.** R2 touches the same patrol code.

## 6. Rulings needed

| # | Question | Default |
|---|---|---|
| RA1 | Can a rival take a shard? | Yes, and it can always be taken back by a fight at its seat |
| RA2 | Can a rival be knocked out for the timeline? | Only by the existing fall of its capital |
| RA3 | Do rivals act against provinces the guild holds? | Yes, through fronts as now. Hunt only when the court is Hostile |
| RA4 | Order of work | R1 and R2 now, then P6 and P7, then R3 and R4 |
