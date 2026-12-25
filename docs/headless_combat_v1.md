# Headless combat player v1

20 December 2026. Extend the debug launcher and its Battlefield Playtest
circuit. Use the installed Godot .NET engine, the real combat scene and
the same movement, hand, technique, priority and end turn handlers as the
interactive game. Keep the driver out of exported builds. No new combat
resolver, save fields, campaign balance changes or finale behavior.

## Execution

* A Python standard library runner expands named JSON sequences into
  concrete fights. Allow combinations of map, seed, wizard, companion,
  roster, multiplier, shuffle and approach. Vary the shuffle across repeats.
  Provide a dry run, bounded concurrency, per fight limits and resume.
* Each case boots a fresh headless process in an empty temporary user data
  directory. Require an explicit command line flag and verify the Godot
  save location before creating a test guild. Never load a player's slot.
  A worker crash must leave other cases runnable.
* Keep normal deployments by default. The optional close start only runs
  on the tested quarry layout and must replan after placing every unit on
  legal ground. Each school uses its own deck. Seed both decks and Godot's
  shared RNG. Record the actual opening and the sequence of moves. Replay
  means identical inputs. Other random sources and frame scheduling can
  still change outcomes.
* Use the regular objective, enemy planner, trigger stack and combat result.
  Spend Edge on legal weapon actions and respond with supported Reflex
  cards. Avoid leaving hostile reach, seek usable firing lanes and react to
  declared threats. Unsupported actions may be passed. This is one policy
  for regression and balance comparisons, not a model of human skill.

## Attrition sequences

A case may specify ordered follow-up fights. Each stage gets a new worker
with the same party and the next shuffle. Use the expedition HP fields in
the scratch guild. Verify HP at deployment and on victory. Stop after any
non-victory or if a hero falls before the next stage. Preserve the actual
fight outcome even if the route stops. This tests uninterrupted combat
attrition. Travel, rewards, recovery, replacements, the campaign router
and finale are outside this experiment.

## Expedition and campaign cases

An optional `expedition` block selects one real generated world per worker.
Seed the chosen school and one recruited field companion at home, after
the prologue. Use the test seed as the world seed. Retain the same isolated
guild, party and world for the full case. Exclude fixed combat fixtures,
forced maps, close starts and HP-only follow-ups from this mode.

* Use the strategic deploy action, field pathfinder, tile order handler,
  scout and patrol encounters, actual combat router and card reward screen.
  Set a movement budget and a target number of fights per expedition.
  Prefer battles, supplies or the nearest useful site. Allow a separate
  policy for seeking rest sites and outposts when wounded, always or never.
  Take the first offered card, take it and slot new cards after returning,
  or skip. The gameplay rules still determine whether a draft is offered,
  which items drop and which spoils come home. Keep the opening hand.
  When a prop occupies a spawn, prefer a safe legal tile, then distance.
  Count deployment before opening damage so a fallen hero stays in the
  battle report and the surviving hero can continue.
  Seed the campaign pin, patrols, otherwise random boards, reward rolls
  and drafts in the worker. Save the actual encounter and map recipe.
* A guard approach across held ground can require a march order. When
  the normal low health halt blocks a march, skip only destinations that
  require one. Continue to consider legal single steps and a normal return.
  Keep an unexpected rejected order visible as an error.
* When hunted, try to reach safety within the movement budget or choose
  immediate recall. Use emergency extraction if there is no safe route.
  End through ordinary extraction, emergency extraction or defeat. Advance
  calendar days through party availability and optional downtime. Run the
  normal world day and moon ticks including injury recovery. Let the user
  choose whether to wait for an injured companion. Keep the original party
  unless the plan opts into using recruits. Never play past a lost timeline,
  the final moon or a finale transition.
* A completed itinerary is distinct from a combat win. Preserve each field
  event, fight, draft and return. Report the actual resources banked, time,
  injuries, cards and items alongside combat statistics. Expose unmet
  targets and early exits. Keep limits and engine errors out of win rates.
  Resume retries a whole incomplete case to avoid mixing guild histories.

## Guild decisions (21 December 2026)

These options extend the existing expedition block and default to off.
Keep the single field companion so comparisons still use two combatants.
All resources, equipment, offers and story consequences must come from
the test guild through the same services as the game.

* Before each departure, resolve eligible offers, select the field member,
  choose a campus quest, invest once and equip the two heroes. A gold
  reserve protects the treasury from optional purchases. Skip unaffordable
  or unavailable options. Keep field gold separate from the treasury.
* Equipment can fill empty slots or prefer upgrades. Use class restrictions,
  unique owned instances, the belt limit and stable ties. Prefer useful
  stats and passives for each role and avoid blighted gear.
* Recruitment targets actual offers, discovered cities and rescues, with a
  cap on new members. A city needs a tile the atlas allows opening. Visit
  one before each departure, favoring boards with a pending payout.
  Prefer the cheapest or a different role. Only new
  available recruits can take over on a later departure. Keep a fixed
  party by default, allow relief after a casualty, or try new hires.
  Preserve the original case identity and report the deployed companion.
* Campus spending prioritizes training or research. Check prerequisites,
  affordability and legal footprints before paying. Use the campus grid
  for placement, refresh effects and record tier, site and actual costs.
* Quest policies favor progress or immediate rewards. Choose only enabled
  answers through the live encounter panel, respecting flags and costs.
  Consider companion missions and campus landmarks, approach road events,
  accept a city contract and turn in completed work on visits. Prefer
  scout jobs that the city can cover. Reveal only unscouted districts
  at the atlas, stopping when the accepted scouting work is done.
  Other contract kinds remain open until their actual deeds occur.
  Skip repeated campus encounters and leave guardian launches,
  archmage resolutions and the finale alone.
* Use the existing case reports for starting and ending holdings, actual
  decisions, costs, roster and quest changes. Aggregate by policy and
  include matched changes in comparisons. Support older saved plans
  using the defaults, without merging results across builds.

## Measurements

Collect one durable record per case, including input identity and revision,
map and party, outcomes, hero HP, actions, objective progress, elapsed time
and any failure. Preserve losses and withdrawals as normal outcomes. Report
a limit, timeout, duplicate result, exception or launch failure separately.
Never count an incomplete fight as a defeat. Keep machine readable detail
and a compact CSV plus aggregate comparisons. Preserve failed logs. Allow
replay of a single case without running the rest.
