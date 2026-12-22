# Enemy field actions

18 December 2026. Scope for the local integration of the enemy combat ZIP
and the 17 December Enemy Combat Playbook. Extend the current intent, movement,
trigger, terrain and preview code. All state belongs to this fight. Preserve
campaign selection, mission and finale rules, exams and save data.

## Commitment

* Scenario assignments, active channels and authored cycles take priority.
  A special replaces the ordinary action. Announce its name, effect and
  affected tiles through the existing Work intent. Stagger cancels it.
  Ordinary strikes and channel releases keep their existing timing.
* Lock the route or impact tile. Check the board again on resolution.
  A support action names an ally and cannot silently pick a replacement.
  A completed action advances recovery once, including on a miss. Planning,
  previewing, postponement and stun never advance recovery.
* Use the proposed damage numbers before mitigation. Preserve normal attack
  scaling. A special that strikes uses the existing response stack. A beam
  responds directly to a voluntary step, once per arming.

## Timing and difficulty rulings

* Apply Advance and Defer to every direct field attack with a locked
  impact tile, including both tiles of split fire. This follows section
  2a of `docs/class_identity_chronomancer_v1.md`. Resolve the blow on
  that ground now or in the deferred queue, even if the victim leaves.
  Losing the attacker loses a pending blow. A run and its trail still
  happen on the ordinary activation. Check push, pull and retreat against
  the actual hit and board. Recovery is spent once on the activation.
  Arming a beam, entering a live beam, guarding, moving and supporting
  have no locked strike to move. Keep them on their own timing.
* Use the spawn's damage multiplier once, rounded like the ordinary
  attack, for field hits and the beam. This preserves their relative
  strength on harder maps. Lock the displayed number at planning time.
  Use base values in the field guide. Armor, healing, stack bonuses,
  reaction damage, durations and displacement stay flat so the player's
  counters keep working at other difficulty levels.
* Use the same authored spell for the opening roster and reinforcements.
  A named field caster's attack damage already includes its charged hit.
  The Ember Adept hits for 2 at the center and 1 around it at base strength.
  Other wizards retain their usual channel bonus. Scripted hall and
  Convergence fights keep their existing profiles.

## Regional actions

* Dire Boar, Cinder Charger and Frost Tusk run 2 or 3 clear steps, then
  strike ahead for 5. A short stop cancels impact. The Boar pushes 1.
  Fire and ice cover at most the last 2 vacated tiles, even on a miss.
  Spend the following action on ordinary movement or melee.
* Archive Ward spends a turn changing direction. Bolt Sentry marks a line
  through the following player turn and deals 5 on the first walk across it.
  Basalt Spitter lobs for 4 at range 2 to 4 and adds 1 movement cost at
  impact. The Sentry and Spitter reload for 1 action.
* Dust Raider can step back after hitting an isolated target. Crag Ambusher
  can hit for 3 near hazards and pull 1 only after a successful retreat.
  Reserve landings while planning. Both recover for 1 action.
* Shieldsworn can exchange places with a threatened mobile ward instead of
  bracing. Recheck both tiles and units before moving either. Recover for
  2 actions. Tidewrack Raider can grant 2 armor to a wounded ally within 2
  on even actions. Forge Warden locks a recipient and caps its grant at 3.
* Basalt Sentinel answers a surviving adjacent wound for 2. Clockwork
  Bulwark reduces hits by 2 until a bash or every second unguarded action
  opens its plates for a turn. Carrion Hound gains up to 3 attack from
  allied deaths, excluding summons and structures. Mire Lurker heals up to
  3 from a reserve of 6 unless it lost at least 5 HP this round. Mirage
  Hunter blocks one distant hit, then stays open through the next player
  turn. Attempting a strike also opens it. Previews must agree across hits.
* Prefer wounded prey near ice, complementary firing angles, useful gust
  landings and targets without redundant control. A lone hero or recently
  stunned hero receives slow from Mind-Render. A Veil-Witch can maintain
  one bleed link. A later source's bleed survives removal of that link.
  Pyre Tender and Rimecaller mark up to 1 and 2 tiles respectively.
  Temporary ground lasts through the next player turn. Preserve subsequent
  spell writes and reactions.
* A direct specialist who cannot hit the marked tile uses a movement
  action to get into range or find a clear shot before charging. Hold
  position when starting a valid charge. The Hourglass Magus also takes
  a movement turn if every eligible target is already slowed. Artillery
  retains its own targeting and fallback shot.

## Story variants

Use unit IDs to limit changes to the intended actors. Preserve scripted
death spawns. Aurel repeats shots, sidesteps at the edge and adds temporary
rough ground. Wake-Keeper spends banked damage on a shot. Grand Turret
alternates a large shot and up to 2 smaller shots. The Half-Finished Thing
stalls on its first missed charge. Hess uses dormant packs and rough ground.
Joren's three Arguments resist one step while braced, ignite the launch
tile or orbit. The First Layer grants 2 shield once and the Seventh gains
at most 2 Requiem stacks. Invigilator hunts by HP fraction. Curriculum
pauses after its first successful shove.

The Foregone Conclusion shows up to 2 visible occupied tiles in range,
choosing the one nearest the objective for an 8 damage slowing bolt.
Use the nearest target when there is no objective. Discard the other
mark when channeling begins so the player can see the safe tile before
responding. Never track a moving victim. Keep the ordinary channel,
interruption and release checks.

## Approaches and reinforcements

* Follow existing scenario orders first. In ordinary fights, use the
  objective hexes or a living ward as the approach to defend. A Sealkeeper
  holds the approach and the Proctor covers the aisle to the objective.
  Use normal AI without a relevant objective. Never infer new story
  locations or edit a scripted hall or finale.
* Read-Ahead can intercept a route toward the objective. The Invigilator
  breaks equal health fractions by distance to it. Prefer adjacent Pack
  allies for the Honored Dead, servants and wolves. An unpaired servant
  can rally to the First Layer. Reserve a different visible target for
  another Bench Turret when possible. Frames prefer a turret. Orbit Earth
  or the objective with Storm, using a 4 damage shot when boxed in.
* Preview the same legal adjacent tiles that Deathburst will use if the
  actor dies now. Update for occupancy and movement, preserve authored
  counts and types, and allow a response turn before a new gun attacks.
* A Veil Warper commits to one legal destination, within the courtyard
  when a castle is present. Occupying that destination spends its release.
  The Fracture Keeper should only switch from the ward to a defender when
  all open routes are cut. Leave campaign outcomes untouched.
* Preserve player control of summoned wildlife. Use adjacent Pack for
  hostile wolves, a 4 shield brace for an idle bear, a 2 step run for
  a boar and scouting followed by retreat for hostile crows. Keep player
  summon rules as authored in the bestiary. Do not add a discard.

## Ground and formation details

* Keep a ground route to at least one reachable mission zone for each
  mobile party member who has one now. Consider previous marks when
  choosing Pyre and Rime patches. Ignore movable bodies in this terrain
  check. A blocked route stays a tactical problem for the player.
* Each Annotator marks its last impact. The first voluntary party step
  there costs 1 extra movement until the next enemy phase. Forced
  movement neither pays nor consumes the mark.
* For a hostile bear, brace for 4 shield through the response turn
  instead of moving when no target is adjacent. A hostile boar gains
  3 damage for covering at least 2 tiles. Crows approach a concealed
  opposing glyph and reveal it from an adjacent tile. They try to
  retire to cover on their following action. No new targeting rule
  applies to player summons or combat in the hall or finale.
* The Seventh Layer loses its brace and cannot renew it on its next
  action after each of its first two qualifying allied deaths. The Final
  Service favors a shove away from the Wake-Keeper. Lock the Keeper's
  bank when the shot is announced. Later gains belong to its next shot.
* A Shop Frame braces beside its turret without transferring damage.
  It can move into the vacated position once. A displaced or defeated
  Root Warden loses its rough patch. Fire seeks a different launch angle
  on its recovery turn. The First Layer steps in front of an exposed
  servant unless a shield transfer or an adjacent threat takes priority.

## Exam checks

Korro's Practice Dummy uses its existing radius aura on every hit. Check
adjacency when the dummy or rack enters play and immediately after either
moves. An adjacent replacement takes hits immediately. Separation must
let you hit the rack on the same turn in both the preview and the fight.
Keep the exam's fitting, ward conditions, Frost Plate reduction and
Proving Coil healing separate from regional defenses. At base strength
the plate reduces every hit by 3. The coil heals 19 HP but stays wounded
after losing 20 HP in one round.

## Readability and balance checks, 20 December 2026

* Keep revealed threats distinct on bright ground. Show a question mark
  over each candidate before the prediction commits. Show a single
  impact mark and its timing after commitment. Use a live warning on
  tiles where walking triggers the beam. Arming does not trigger it.
  Keep arrival and movement cost information when a tile has both a
  warning and a secondary mark. Give direct hits priority over route marks.
* Show the attack and damage on the plate. Keep death spawns separate
  from damage. Their tooltip identifies the arriving unit and count.
  Arrange nearby plates after the camera projects them and before hover
  testing. Avoid the party strip and the top bar.
* Multiply the launcher's difficulty by the active scenario multiplier
  for Debug field rosters. Use the same square root for HP and linear
  multiplier for damage as the ordinary opening roster. Keep armor
  fixed. Preserve campaign selection, difficulty settings, mission and
  finale rules.
* If a construct or troop ends the fight, keep that result. Do not
  restart the enemy turn or deliver a second outcome. This leaves each
  mission's existing victory and defeat conditions intact.

## Follow-up playtests, 20 December 2026

* Extend the isolated Battlefield Playtest driver. Keep every save, input
  and balance experiment in a disposable project copy. Play through the
  normal action handlers. Prefer a clear firing lane with room to retreat,
  avoid free strikes and announced damage, arm affordable reactions and
  use legal weapon maneuvers. Give each caster its own hand. Report
  inactive companions, incomplete fights and duplicate outcomes.
* Compare all companions on normal deployments with two wizard schools.
  Test changes to Miro separately on matched openings. Keep the existing
  kit if a benefit only appears on forced starts or prolongs cleanup.
  For Hess compare changes to the timing of incoming enemies independently
  from death spawns. Preserve the named enemy's identity and the capture
  deadline. No campaign roster or finale changes.
* On ordinary hold maps, warn before the enemy turn when a visible enemy
  can reach the zone. Distinguish possible entry from actual occupancy.
  Identify the last safe breach and incoming reinforcement location and
  timing. Use the existing banner and map overlays. Keep all objective
  evaluation and finale behavior intact.
* Check consecutive battles and the expedition return path with disposable
  parties. Track resources, wounds and the result of each fight. Verify
  card speed and element diagnostics against the runtime and retain
  rejection of unsupported values.

## Verification

Build with `bash tools/build-check.sh`. Run Godot Mono from the project
root with `--headless -- --verify-enemy-field` in Debug to check repeated
previews, live hits, interception, Chitin, Veil, Regrowth, Requiem and the exam defenses.
Use `--headless -- --verify-maps` for the map and objective checks.

In a debug launcher fight, set `FA_FIELD_TEST` to
`caravan`, `rescue`, `workshop`, `ford`, `crossings`, `stacks`,
`evacuation`, `quarry`, `veil`, `pack` or `duel` to substitute the
initial roster. For story variants use `engineer`, `conductor`, `namer`,
`astrologer`, `wenna`, `aurel`, `joren`, `hess` or `breach`. Unset the
variable to use the launcher's normal roster. These debug groups leave
the mission, map and reinforcements intact.
