# Shardfall v1: a shard as a place and a timeline's goal (2026-11-10)

Status: ruled by Magos on 2026-11-10 except where section 7 says open. No code yet.
Replaces the shard half of ruling RA1 in `docs/rival_archmages_v1.md`.

**The vision (Magos):** the shards of the Fractured Arcana make mini dungeons or raids
wherever they land. Their magic seeps into the surroundings and makes dangerous, lucrative
ground that a team must be sent to excavate or explore. Taking one is a meta achievement boss
fight: a serious, dedicated effort for an artifact that alters future playthroughs. A shard
that is claimed and seated in the campus restores part of the seal that once held magic true.
Claiming one is momentous and rewards the player heavily. The shards also work as an
ascension system for the loop's difficulty.

## 0. The case against, kept in view

1. Six raids are a large share of the game. Each is assembled from systems that exist, with
   only the guardian authored per shard.
2. One a timeline means six timelines at the least. A timeline without a shard must still
   carry something forward (S6).
3. A reward that also raises the difficulty can cancel itself. Ascension changes what the
   world does, not only its numbers, and is chosen (G4).

## 1. What exists

A seven-tile zone near an archmage's seat, a gate tile with one guardian fight (x1.6), a
sanctum tile where the shard is picked up. Commune and Sanctioned open the gate with no
fight. A field party can survey a zone. Fragment to school: axiom Arcanist, binding
Enchanter, deathless Necromancer, moment Chronomancer, schema Tinker, primal Elementalist.
Druid and Adept have none. A collected shard feeds `ProgressionSweep`, Regalia, quests,
facets, the hall (`fragment_<key>_placed`), and the third Anchor (three shards). A realm's
Seek garrisons the vault in its land (R3, built).

## 2. Rules

| # | Rule | Ruled |
|---|---|---|
| S1 | **One shard a timeline, at most.** When the guild takes a shard, the other five vaults seal until the next timeline. | Yes |
| S2 | **The seep.** The province holding a vault is seeped. Every site in it is stronger and pays more, with rewards of the shard's school. Its creatures hunt the party whatever the local court thinks. | Claude's reading of "dangerous and lucrative" |
| S3 | **The excavation.** A vault has a track, 0 to 100, and its gate is shut below 100. It fills over several outings and moons: by clearing sites in the seep, by a party posted there, and faster with the castle in reach. | Yes (SH1) |
| S4 | **The descent.** With the track full, the vault is fought in one outing on carried health: the outer wards, the inner guard, the guardian. | Yes (SH1) |
| S5 | **The race.** A realm's garrison on a vault is the first fight of the guild's descent. A garrison left standing about three moons claims the shard for the timeline: the vault seals, and the shard is there again next timeline. | Yes (SH4) |
| S6 | **What carries.** A timeline that ends without a shard keeps half its excavation, on one vault. A starting value. | Yes (SH5) |
| S7 | **Commune and Sanctioned** fill the excavation at once. They never skip the descent or the guardian. | Yes (SH3) |

## 3. What a seated shard gives

| # | Reward | Scope |
|---|---|---|
| G1 | The top of its school's class features | That school |
| G2 | Its full Regalia | That school |
| G3 | A pinnacle campus building with a permanent unlock | Every class |
| G4 | The ascension ceiling rises by one. The player chooses the level at the start of a timeline. A floor rises more slowly (SH8). Each level turns on a rule, not only a number. | Every later timeline |

All six seated: the final mission, in which the guild restores the system that once held
magic true.

### The pinnacles (accepted by Magos, 19:37)

| Shard | School | Pinnacle | Permanent boon to every class | Axis |
|---|---|---|---|---|
| axiom | Arcanist | The Athenaeum Restored | Every card reward offers one more card to choose from | Choice |
| binding | Enchanter | The Oathhall | Every court begins each timeline one band warmer | Diplomacy |
| deathless | Necromancer | The Ossuary of Names | One more Anchor in every timeline | Lives |
| moment | Chronomancer | The Stilled Hour | One more moon in every timeline before the Conjunction | Time |
| schema | Tinker | The Pattern Foundry | Campus buildings begin each timeline one tier higher | Economy |
| primal | Elementalist | The Hearth of Storms | Every party carries a quarter more health, and terrain and weather do it no harm | Survival |

The Ossuary replaces "three shards give an Anchor" in `TimelineAnchors`.

### The two schools with no shard

- **Adept:** in shares. Each seated shard opens one part of the Adept's top end and Regalia.
  Complete at six.
- **Druid:** groves (accepted). The Druid does not try to control the magic, it lives with
  it. In a seep, a party can be posted to raise a grove. A grove is permanent across
  timelines and calms its seep: the creatures there no longer hunt the party. Three groves
  in three different seeps open the top of the Druid's class and its Regalia. The Druid's
  pinnacle stands outside the walls.

## 4. Reused, not built

Site fill and strength (P3, P4), patrol posture and hunting (P5, R2), the survey posting,
rival plans and the garrison (R1 to R3), the guardian fight, Scry Province, the hall's
seating flag.

## 5. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| H1 | S1 and S2: one a timeline, the others seal. The seep's strength, pay and hunters. | A seeped province is plainly more dangerous and richer than its neighbours |
| H2 | S3 and S7: the track, its three sources, the shut gate | Opening a vault takes more than one outing |
| H3 | S4: three fights and the guardian in one outing | The descent is the hardest sitting in a timeline |
| H4 | S5 and S6: the garrison's clock and claim, and what carries | A shard is lost to a rival once, and a head start is felt once |
| H5 | Groves | A grove is raised, and its seep is calm the next timeline |
| H6 | The rewards: an audit of what shards gate now, then G1 to G4, the pinnacles, the seal's state, the ending's gate | Seating a shard is the best moment of a timeline |

## 6. Numbers to tune

Seep strength and pay. Track gain per site, per posted moon, and with the castle. The
garrison's clock (three moons). The carried half. The three descent fights' strength.

## 7. Open

| # | Question | State |
|---|---|---|
| SH12 | A grove and an excavation on the same seep. Magos likes the tension of a grove protecting the shard, and fears it would push players away from the Druid, standing alone against the other shard mechanics. | Proposed: a grove wards the shard from rivals, never from the guild. Digging under a grove puts it to sleep for that timeline (the seep hunts again), and it wakes the next. |
| SH10 | The rule each ascension level turns on | Claude to draft |
| SH7 | Must the guild name its shard at the start of a timeline? | Default: no. Taking one seals the rest |
