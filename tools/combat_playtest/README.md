# Headless combat and expedition playtests

Run a scripted party through the Battlefield or send it on
[expeditions](#play-a-campaign). Use a short suite to catch regressions,
then run the same inputs before and after a balance edit.
The player lives in [Scripts/Dev/Headless](../../Scripts/Dev/Headless).
[The design record](../../docs/headless_combat_v1.md) explains the scope.

## First run

Use the Godot 4.8 .NET editor to import the project once. Install .NET 10 and
Python 3.9 or later. The runner uses the Python standard library. From the
project root on macOS, run

```sh
bash tools/build-check.sh
python3 tools/combat_playtest/run.py smoke
```

On Windows use `tools\build-check.cmd` and `py -3` in place of `python3`.
Use `--godot "/path/to/Godot"` or set `GODOT` to the .NET executable if
automatic discovery picks the wrong version. On macOS this executable is
inside the application at `Contents/MacOS/Godot`. Rebuild after changing C#.

A single fight or a whole campaign runs in a headless process with an empty
temporary profile. The game checks the actual Godot save directory before
creating the test guild. It refuses to proceed if that directory falls
outside the temporary profile. The player is available in Debug builds only.

## Check that a fight is saved where it stops

`--moments record` saves the fight after every action. `--moments reload` also
leaves it and opens it again each time, and fails if the reopened fight differs
in anything from its record. The `moments` suite covers eleven maps and every
school. Run it both ways: each case must end the same.

```sh
python3 tools/combat_playtest/run.py moments --moments record --jobs 3 --output /tmp/recorded
python3 tools/combat_playtest/run.py moments --moments reload --jobs 3 --timeout 500 --output /tmp/reopened
```

See [scene_moment_v1.md](../../docs/scene_moment_v1.md).

## Balance dashboard

From the project root, unpack the [saved reference](baseline-v1.json.gz)
into a new folder. Only Python is needed for this step.

```sh
python3 tools/combat_playtest/balance.py reference playtest-results/reference-view
```

Open `playtest-results/reference-view/dashboard.html` directly in your
browser. The page works offline. The archive holds the expanded inputs,
outcomes, compact battle and trip records and build identities from
22 December 2026, before the later item changes. It omits full action
logs and player saves. Each suite gets a manifest for individual replays.

| Suite | Cases | Scope in the saved reference |
| --- | ---: | --- |
| pairs | 336 | Eight schools, 21 starting companions, two rosters on one map and shuffle at 1.2× |
| regional | 44 | Eleven rosters at two strengths with two shuffles |
| circuit | 24 | Twelve map objectives with two shuffles |
| attrition | 12 | Consecutive fights with losses carried forward |
| guild | 24 | Three trips, six world seeds, two schools, two shuffles |
| equipment | 24 | Two trips across eight worlds, with equipment off, fill or best |
| strategy | 28 | Two trips across four worlds, with six changes tested one at a time |
| growth | 4 | Seven trips across four worlds to check building tiers and resources |

### Check a balance change

Rebuild after C# edits. Replay the affected suite first. Repeat `--suite`
to combine suites. Omit it to run all 496 inputs. Choose a fresh output
folder each time. Both commands create `dashboard.html` and `snapshot.json`
in the output folder. Open the dashboard to see **Compare**.

```sh
python3 tools/combat_playtest/balance.py run playtest-results/gear-next --replay tools/combat_playtest/baseline-v1.json.gz --suite equipment --jobs 3
python3 tools/combat_playtest/balance.py run playtest-results/after --replay tools/combat_playtest/baseline-v1.json.gz --jobs 3
```

* **Compare** pairs identical inputs in the same suite. Duplicate inputs
  pair in order. Changes are new values minus old values. A percentage
  point change (pp) compares rates. Read the underlying counts because
  changing decisions can change route length and battle count.
* **Decisions** holds all other inputs fixed while comparing one policy in
  the same build. Check the matched sample before drawing conclusions.
* **Overview** shows excluded cases. Inspect them in **Case log** for replay
  commands. **Combat** has a school and companion matrix. Select a cell to
  see the fights. **Expeditions** splits ordinary, emergency and failed
  extractions. **Progression** separates new construction from upgrades.
* **Export CSV** saves the filtered cases. **Export changes** saves matched
  differences. Use **Load snapshot** on Compare to select a previous
  `snapshot.json` without sending it anywhere.

A recorded stop counts even if the guild did not finish its plan. A limit,
timeout, error or missing report excludes that entire case from rates and
paired changes. A run with incomplete cases returns exit code 1 after
writing its reports. Inspect exclusions before interpreting a win rate.
An emergency return counts as an extraction. Rates describe this player
and its starting loadouts. Several shuffles on one seed still share a world.

[Working targets](targets.json) are editable hypotheses for campaigns.
The initial bands are 75% to 90% extracted, up to 20% emergency returns,
10% to 25% injuries and up to 5% deaths per returned trip. Aim to observe
the first upgrade on trips 3 to 5. The median uses only guilds that upgraded.
Check how many did so and how many reached each trip. Fewer than 20
observations are flagged as sparse. These bands have no effect on gameplay.

### Run a plan or rebuild a report

```sh
python3 tools/combat_playtest/run.py --plan tools/combat_playtest/baseline.json --list
python3 tools/combat_playtest/balance.py run playtest-results/new-plan --jobs 3
python3 tools/combat_playtest/balance.py run playtest-results/new-plan --resume --jobs 3
python3 tools/combat_playtest/balance.py report playtest-results/new-plan --before tools/combat_playtest/baseline-v1.json.gz
```

A fresh run expands [baseline.json](baseline.json) against current game data.
Use `--plan PATH` for a custom plan. Replay uses saved inputs even when
the plan or roster grows. Use `--resume` on an interrupted collection
with the same build, engine and data. It retries incomplete cases and
skips recorded ones. The original comparison is retained in `before.json`.

Use `report` on a collection or single suite to rebuild without launching
Godot. Supply `--targets PATH` to try different bands. Use `--before` with
an earlier run folder, snapshot or archive. To save a new reference, add
`--freeze playtest-results/my-reference.json.gz` after all cases have
reports. Existing archives are protected from overwrite. Keep the local
run folder for links to full reports. See the
[dashboard spec](../../docs/balance_dashboard_v1.md) for scoring rules.

## Choose a suite

```sh
python3 tools/combat_playtest/run.py --list
python3 tools/combat_playtest/run.py circuit --dry-run
python3 tools/combat_playtest/run.py attrition --jobs 4
python3 tools/combat_playtest/run.py companions --repeat 12 --jobs 4
```

The last command schedules 1,008 fights with the current 21 companions.
A full game starts for each, so allow time for a long run. Start with two
workers (the default) or four on this Mac. More workers also use more memory.
The default timeout is 120 seconds per fight. Use `--timeout 240` for slow
machines. Keep the project and Debug build unchanged during a batch.

| Suite | Cases | What it measures |
| --- | ---: | --- |
| smoke | 3 | A caster pair, village defense and forest capture |
| circuit | 12 | The launcher's Battlefield Playtest circuit |
| companions | 84 | Every companion with two wizard schools against two enemy groups at 1.2× |
| regional | 22 | Eleven regional rosters at 0.85× and 1.4× |
| miro | 32 | Miro at normal and deliberately close starts with two schools and eight rosters |
| village | 12 | Standard village and Wenna, two approaches and three shuffles |
| hess | 24 | Standard forest and Hess, two schools, two approaches and three shuffles |
| attrition | 12 | Up to 36 fights across quarry, village and forest, carrying both heroes' HP |
| elementalist | 7 | Every half of the Oaths, Call the Front, Raise the Glacier, Backdraft and Cinder Cone on a staged board, then six ordinary fights |
| arcane_time | 2 | Every half of Repulsor Ring (Arcanist) and Undertow (Chronomancer) at every tier on a staged board |
| druid | 7 | Every half of every Druid card at every tier on a staged board, then six ordinary fights |
| seats | 6 | One staged board per school that sets off every school seat effect, then an ordinary fight each |
| tinker | 9 | Three staged boards that check every new and reworded Tinker half and cast every Tinker card at every tier, then six ordinary fights |
| expedition | 3 | Three worlds, seeking a fight before a useful site |
| forage | 2 | Two worlds, seeking two loot sites with no planned fight |
| recovery | 4 | Two trips, crossing rest policy with waiting for injuries, skipping drafts |
| campaign | 4 | Brannoc or Miro in two worlds for up to three trips, slotting drafts |
| guild | 4 | Three trips in each of four worlds with all guild decisions enabled |
| purse | 12 | Four long trips in each of six worlds, buying nothing, to measure what a guild earns |
| equipment | 3 | Compare original gear, filling empty slots and upgrading over two trips |
| recruitment | 8 | Two worlds, two hiring preferences and two replacement policies with no recovery wait |
| relief | 2 | Fixed party versus an injury replacement at 3× difficulty without resting or waiting for recovery |
| campus | 4 | Compare two investment priorities with reserves of 25 and 180 gold |
| quests | 4 | Compare progress and immediate rewards in two worlds |
| pools | 768 | Every composition in every region's encounter pools, three map seeds |
| pools-battle | 800 | Every battle composition with each of the eight schools |

For attrition, a victory with both heroes alive starts the next fight with
their remaining HP. The player checks the expedition HP stored on victory
and the actual deployment in the next fight. A victory with a fallen hero
before the final stage stops the sequence. This is a test convention. Each
fight gets a fresh guild. Travel, gear progression, healing, recruitment,
campaign rewards and finale scenarios are outside this test.

## Region pools and the damage ledger

A block with `pool` plays the compositions from `Data/Regions/*.json`
`encounterPools` instead of a template. `region`, `tier` and `entry` take
one value, a list or `"*"` (the default). `terrain` defaults to
`Grassland`. Enemies use the region's own `enemyDifficultyMult`, the pool's
recipe, objective and waves, the same as on the strategic map. The case's
`difficulty` is still the extra scenario multiplier. For example,
`{"pool": {"region": "obsidian_waste", "tier": ["battle", "siege"]}, "seed": [1, 2]}`.

Every battle report also carries a damage ledger: `sources` (damage, kills
and play counts by card half, strike, technique, hero, summon and enemy) and
`enemies` (one line per enemy unit). After a batch, the output folder holds

* `cards.csv`: damage, kills and plays for each card half and attack, with
  the win rate of the battles that used it
* `enemies.csv`: damage dealt and taken per appearance for each enemy type,
  its kill rate, the party's loss rate when it appears, and a z score
* `damage.md`: the party's damage split, enemy outliers, and cards that
  were held but never played

The dashboard does not read the ledger yet. See
`docs/headless_combat_addendum_v1_1_damage_and_pools.md`.

## Play a campaign

Each case starts after founding with a fresh test guild. The worker recruits
the requested companion if needed and deploys that companion with the wizard.
It keeps the world, calendar, party, inventory and active deck across trips.
The test uses the game's full prologue skip. This logs a missing prologue
data warning even when the panels loaded. Separate cases never share a guild.

To schedule 100 guilds and up to 300 expeditions, run

```sh
python3 tools/combat_playtest/run.py campaign --repeat 25 --jobs 3
```

That varies the shuffle in each of two worlds. Add more world seeds to
test geography. For a custom plan, save the example below as
`field-plan.json`. Run `python3 tools/combat_playtest/run.py routes --plan field-plan.json`.
The lists give eight cases, with two worlds, two draft choices and two
recovery choices.

```json
{
  "routes": [
    {
      "seed": [9, 11],
      "companion": "brannoc_helm",
      "expedition": {
        "trips": 3,
        "maxSteps": 20,
        "fights": 1,
        "sites": 1,
        "travel": "loot",
        "returnPolicy": "safe",
        "draft": ["slot", "skip"],
        "recovery": ["wounded", "never"],
        "waitForRecovery": true,
        "waitDays": 7
      }
    }
  ]
}
```

Each option in `expedition` accepts one value or a list. An empty object
uses the defaults below. Omit `map`, `roster` and `follow`. Field encounters
come from the world. Keep field cases in a separate suite and use ordinary
deployment. School, companion, approach, shuffle, difficulty and round
limit work as for individual battles. The worker timeout defaults to 120
seconds times the longest planned trip count. An explicit `--timeout`
covers one entire guild.

| Option | Default | Effect |
| --- | --- | --- |
| trips | 1 | Plan 1 to 24 deployments of the same party. |
| maxSteps | 20 | Allow 1 to 100 field moves per trip. Terrain and weather can consume multiple rations per move. |
| fights | 1 | Seek 0 to 10 battles per trip. Patrols can force additional fights. |
| sites | 1 | Seek 0 to 30 stashes, shrines, rest sites or outposts. At least one of fights and sites must be positive. |
| travel | nearest | Prefer the cheapest reachable target, or prioritize `loot` or `battle`. |
| returnPolicy | safe | If hunted, walk toward staging until free to leave, within budget. Use `immediate` to accept emergency extraction. A fallen hero ends travel. |
| draft | first | Take the first offer for the collection. Use `slot` to also add new cards to available active deck slots on return, or `skip` to decline. |
| recovery | wounded | Prioritize rest when hurt, even after meeting targets. Use `always` to seek rest sites for the site target even at full HP, or `never` to ignore them. |
| waitForRecovery | true | Advance to recovery if needed. With `false`, an injury that prevents departure ends the plan unless a replacement is available and allowed. |
| waitDays | 0 | Allow 0 to 84 days of downtime after each return, including the last. The party always waits for travel commitments. Emergency recall also costs time. |

The player uses visible routes and the game's scout, combat, draft,
extraction, world day and moon handlers. It keeps the opening hand and
prefers a safe legal tile if a prop blocks the spawn. It stops at the
calendar or campaign boundary. Diplomacy and the finale are outside
the test. The temporary guild is discarded after the case. Resume
retries incomplete itineraries from the start.

### Automate guild decisions

Run `python3 tools/combat_playtest/run.py guild --jobs 3` for four guilds.
Add `--repeat 25` for 100 guilds across the same four worlds. Repeats
vary the shuffle. Use more seeds for broader geographic coverage.
The existing expedition suites keep all four systems off. Add these
keys inside `expedition` in a custom plan to vary the policies.

| Option | Default | Behavior |
| --- | --- | --- |
| equipment | off | `fill` uses empty slots. `best` also replaces worn gear when a better item is available. Both fill belts. |
| recruitment | off | `cheapest` prefers the lowest price. `diverse` prioritizes an unrepresented class, then price. Both seek eligible rescues. |
| maxRecruits | 2 | Allow 1 to 24 new recruits per campaign including rescues. The starting companion is excluded. |
| partyPolicy | fixed | Keep the original companion. With recruitment enabled, `relief` substitutes after death or unresolved injury. `newest` also tries the newest available hire who has yet to deploy. |
| campus | off | `training` prioritizes the training grounds and enchanter's workshop. `research` starts with the arcane library and scriptorum. |
| reserveGold | 0 | Keep 0 to 1,000,000 treasury gold out of optional purchases and campus choice costs. This does not affect carried field gold or automatic world costs. |
| quests | off | `progress` favors new flags and lore. `reward` favors immediate gains such as gold, healing, items or cards. |

Before each departure the player checks offers and visits one discovered
city if services are available. It selects the field companion starting on
trip two, takes up to one eligible companion mission or campus landmark,
buys up to one legal building tier, then equips the companion followed by
the wizard. The equipment score favors attack damage and range for fighters
and rangers, spell damage and mana for casters, plus health, armor, speed
and passives. It uses class-compatible items from the unequipped pool
and skips blighted gear. A substitute keeps their own gear.

Quest decisions use enabled choices. The player can pursue visible road
events, rescue opportunities and city services alongside field targets.
This can change routes, battles and how often targets are met. The player
accepts one contract per board visit, preferring scout work it can finish.
At the atlas it reveals fresh districts until the scouting work is done
or the city has no more to reveal. It collects completed contracts at the
board. Aid and purge jobs can remain open because the player does not
run district events or enclave fights. It skips guardian launches and
archmage resolutions. A run may have no eligible city, recruits or
affordable construction. Check the decision log before comparing totals.

### Read field results

Start with `summary.csv`. Check `incomplete` first. `completed` includes
both finished plans and legitimate stops. `Completed` means the requested
number of outings returned, even if an outing was lost or missed its
targets. `Stopped` can mean an injury, death, timeline loss or calendar
boundary. See the reason in `results.csv`. Compare `targetsMet` and
`extractions` separately. Emergency recalls count as extractions.

* `battleWinRate` divides victories by all recorded battles in completed
  cases, including stopped plans. A blank means no battles. A terminal
  defeat can end a timeline before a return. That fight still counts.
* `trips.csv` contains one row per return. Compare carried gold to banked
  gold, injuries to recoveries, and cards gained to deck growth. For a
  resource rate, divide total banked resources by total elapsed days.
  Field earnings and net guild balances can differ after a moon tick.
* `decisions.csv` lists choices, skipped opportunities and quest changes.
  Join on `number` and `trip`. Gold and material changes are signed.
  Treasury and stock are balances after the decision. Compare `hireGold`,
  `campusGold` and `contractGold` separately from field earnings. Items
  gained include recruits' gear and quest rewards. Use `item_drop` events
  to count field drops. Quest progress is tracked when quests are enabled.
* `battles.csv` records the encounter, map recipe, seeds, objective, outcome
  and surviving HP. A procedural fight can have no named template.
  `fieldCompanion` identifies the deployed hero. The companion in the
  batch summary is the original companion.
* `events.csv` follows field movement, rewards, patrols, rest, drafts and
  calendar events. The key across files is case `number` and `trip`.
  Gold, splinters and rations are changes. Field HP is a shared pool.
  A hero HP value of -1 means no carried HP is set.
* Each numbered JSON includes the guild at the start and end, snapshots
  at departure, on return and after downtime, and the turn and action logs
  for each battle. Inspect `loadouts`, `roster` and `buildings` to verify
  the effects of a decision. A `Limit`, `Timeout` or `Error` excludes the entire case from
  balance totals. Inspect its log before resuming.

## Read a combat batch

By default each run gets its own `playtest-results/<timestamp>-<suite>/`.
Use `--output` to choose a new directory. The runner prints its absolute
path. Git ignores the default results folder. Copy any batches worth keeping
with a release to a durable location.

* **summary.csv** groups completed cases by input. Check the incomplete
  count first. Win rate is wins divided by completed cases, including
  withdrawals and stopped routes. A blank rate means no completed cases.
  Median rounds and hero knockouts also use completed cases only.
* **results.csv** has one row per case. Check the outcome, reason, rounds,
  HP, kills, remaining enemies, objective progress, and action counts.
  A win can still cost a hero. Free strikes include both sides.
* **stages.csv** appears for sequences. Check the entry and exit HP for
  each fight and the map where the route ended. In results.csv the setup
  identifies the first fight, `lastMap` identifies the last, rounds and
  action counts are totals, and HP and objective progress are final values.
* **000001.json** and subsequent files hold the opening hands, positions,
  per-round board snapshots, objective text and action history. They are
  written atomically as cases finish. A route keeps its fights in `stages`.
  Failed and limited fights keep their logs. `--logs` keeps all logs.
* **manifest.json** holds the expanded plan, revision, engine version and a
  fingerprint of the runner, Debug assembly, project settings, scenes and
  JSON data. Uncommitted changes can make two builds at the same revision
  different. Use the fingerprint to distinguish them.

`Victory`, `Defeat` and `Withdrawn` are game results. `Stopped` records a
route ending early after a casualty. `Limit` means the round cap was
reached, `Timeout` means a process exceeded the time limit, and `Error`
indicates an invalid setup, engine failure or inconsistent result. All
three are incomplete. Exit code 0 means every case finished, 1 means
incomplete cases, and 2 means a command or setup error.

## Resume, replay and compare

The example below assumes the default results folder already exists.
Use a new name for each new batch.

```sh
python3 tools/combat_playtest/run.py companions --output playtest-results/before --jobs 4
python3 tools/combat_playtest/run.py --resume playtest-results/before --jobs 4
python3 tools/combat_playtest/run.py --replay playtest-results/before --case 20 --logs
```

After a balance change, rebuild and replay the full manifest.

```sh
bash tools/build-check.sh
python3 tools/combat_playtest/run.py --replay playtest-results/before --output playtest-results/after --jobs 4
python3 tools/combat_playtest/compare.py playtest-results/before playtest-results/after --csv playtest-results/changes.csv
```

Resume skips completed cases and retries failed or missing ones. It checks
the build, data and engine. Replay uses the saved inputs on the current
build. Case numbers start at 1. A replay of one case becomes case 1 in
its own folder. The comparator pairs matching inputs even when ordered
differently, lists unmatched and incomplete counts and reports wins gained
and lost on completed pairs. For field batches it reports changes in
banking, days, recoveries, expeditions, combat and guild decisions across
matched guilds. Older manifests replay and compare with the new policies
off. CSV changes are after minus before. Check whether the changed
fights came from one map, school or opening.

## Define another sequence

Add a named list to [suites.json](suites.json), or put a plan like this in
`my-plan.json` and run `python3 tools/combat_playtest/run.py trial --plan my-plan.json --dry-run`.
Remove `--dry-run` to play it.

```json
{
  "trial": [
    {
      "map": "quarry_clear",
      "seed": 1,
      "school": ["Chronomancer", "Elementalist"],
      "companion": ["brannoc_helm", "miro_fletch"],
      "roster": "regular",
      "difficulty": 1,
      "shuffle": 11,
      "approach": "mission",
      "roundLimit": 40,
      "follow": [
        {"map": "village_square", "seed": 9, "approach": "screen"}
      ]
    }
  ]
}
```

Each block expands every combination of values. Blocks run independently
in declared case order, with parallel workers finishing in any order. The
example gives four two-fight routes. Omit `follow` for individual fights.
The default school is Elementalist. Other fields default to their first
value above. Use `"*"` for all maps,
schools, companions or approaches. Close starts require quarry seed 1.
Use the fixture names in [CombatManager.Field.cs](../../Scripts/Systems/Combat/Core/CombatManager.Field.cs)
or `regular` for the standard launcher roster. A fixture replaces the enemies.
It can produce combinations that do not occur in campaign play.

* `seed` selects a nonzero map seed. `shuffle` sets the deck and shared RNG
  seed. Repeats advance the shuffle past the block's original shuffle range.
  A follow-up increments the previous shuffle by one, keeps the party,
  difficulty and round limit, and takes a single map plus optional seed,
  roster and approach. Omitted stage fields use their defaults.
* `mission` pursues the objective and screens on defense. `hold` prioritizes
  the zone, `screen` intercepts attackers on defense, and `press` contests
  capture with the martial companion. `clear` prioritizes enemies. `close`
  moves the deployed units onto legal nearby tiles and replans enemy intent.
* Difficulty accepts 0.5 through 3. The round limit accepts 1 through 200.
  Keep stress starts and ordinary deployments separate in balance reviews.

The player scores supported spells, reactions, techniques, firing lanes and
objective actions. It can pass on complex choices or miss a useful card.
It skips manual deployment. It cannot establish human win rates or verify
rendering. Replay fixes inputs, while frame timing and other randomness can
still change individual decisions. Compare several shuffles and inspect the
action history before changing stats.

Run the runner tests with `python3 -m unittest discover -s tools/combat_playtest`.
