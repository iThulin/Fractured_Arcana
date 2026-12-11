# Start Scenarios — Curation Guide v1

Companion to `docs/world_locales_and_founding_spec_v1.md` and the candidate
`Data/World/start_scenarios.json`. This is the sheet you curate against.

**What I authored with confidence:** the difficulty *profiles* — every knob and
the bias. These are deterministic, seed-independent, and monotonic across the
band. Tune the numbers freely; the shape is the argument.

**What is a candidate, not a claim:** each `Seed` and `StartHint`. The seed → the
actual continent, and the StartHint → the actual spawn tile and neighbor region,
are only knowable by running `WorldGenerator` (Godot PCG RNG — I can't reproduce
it here). Validate in-engine once (spec §6 headless dump), keep the seeds that
land the intended geometry, reroll the rest.

## The five candidates

| Id | Tag | Rank | Style | Bias | Enemy | Corrupt | Outposts | POIs | Gold | Infl |
|---|---|---|---|---|---|---|---|---|---|---|
| verdant_frontier | Gentle | 0 | Pangaea | 1.25 | 0.85 | 0.70 | 3 | 5 | +200 | 40 |
| ashfeld_reach | Standard | 1 | (roll) | 1.00 | 1.00 | 1.00 | 2 | 3 | 0 | 25 |
| ashen_marches | Harsh | 2 | Continents | 0.82 | 1.20 | 1.30 | 1 | 2 | −100 | 15 |
| deathless_mire | Brutal | 3 | Continents | 0.66 | 1.40 | 1.65 | 1 | 1 | −200 | 10 |
| shattered_isles | Harsh* | 2 | Archipelago | 0.90 | 1.15 | 1.10 | 2 | 3 | 0 | 20 |

\* Isles is a *topology* wildcard rated Harsh — its difficulty is land scarcity,
not stacked knobs.

## How each knob reads in play

- **ConvergenceDistanceBias** — the strongest lever. `1.0` = today. `<1` puts
  Kassian's seat nearer and steepens the tier ramp (corruption reaches you
  sooner, less tier-1 runway). `>1` stretches the ramp (Gentle's `1.25`). Riskiest
  to balance; validate the resulting hex distances in the dump.
- **EnemyDifficultyMult** — flat encounter scaling; predictable, safe to push.
- **CorruptionSpreadMult** — the doomsday clock's speed. Compounds with a low
  bias (near Convergence + fast spread is where Brutal earns its name). Don't
  raise both to the ceiling unless you mean it.
- **StartingOutposts / PreDiscoveredPois** — early tempo. Fewer = more fog, more
  scouting cost, slower first cycle. These bite hardest on the Isles.
- **StartingGold / StartInfluence** — founding cushion. Cosmetic-feeling but they
  set how many mistakes cycle 1 forgives.

## Curation checklist (per scenario, after the dump)

1. Land: does the start sit on comfortable land (not a 3-tile islet, unless
   that's the intent)? Isles especially.
2. Convergence distance: Gentle should read *far*, Brutal *near*. If Brutal's
   dump shows the Convergence across the map, lower its bias or reroll the seed.
3. Neighbor region: does the matched start/adjacent region roughly fit the
   blurb's flavor (swamp for Mire, highland/volcanic for Marches)? It's a
   tendency — if it's wildly off (Mire spawns in tundra), reroll the seed or nudge
   StartHint; do not fight the global-greedy matcher.
4. Staging: at least the home camp + intended outposts actually place.
5. Names/blurbs: mine are placeholders in the established voice — rewrite freely.

## Things you may want to change (my recommendations, low confidence on values)

- **Five feels right**; a sixth "flavor-Standard" (different seed, same knobs as
  Ashfeld) would add replay without balance cost if you want it.
- **Gold as a lever is weak** — consider swapping ±gold for a starting-companion
  or starting-card delta later; more felt, more work. Out of scope for v1.
- **Isles may be too punishing OR too gimmicky** depending on how the expedition
  layer handles water crossings today — flag it as the one to playtest first.
