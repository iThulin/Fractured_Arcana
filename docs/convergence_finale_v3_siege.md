# Convergence finale v3: the siege

**Status:** ruled by Magos on 2026-12-27, all thirteen rulings (CF3-1 to CF3-13) as
recommended. All four stages are built (2026-12-27). None has been played by hand.

This spec replaces the v2 and v3 that older code comments cite. Neither was ever
written. It builds on `convergence_finale_spec_v1.md` (R-F1 to R-F6) and on
`chronicle_finale_v1.md` (F-1 to F-17), and wins where it differs from v1.

## 1. Rulings

| Ruling | Decision |
|---|---|
| CF3-1 | Restoration Threshold: survive 6 rounds. One shard goes home each round, and its opposing force arrives. |
| CF3-2 | Dominion Threshold: capture the breach within 8 rounds, holding it clear of enemies for 2 round ends in a row. |
| CF3-3 | Synthesis Threshold: hold the centre for 5 rounds, then answer the three questions. |
| CF3-4 | Kassian is a real boss who changes form at half health. On Synthesis that is two fights with a scene between them. |
| CF3-5 | Each Corrupted seat sends one elite to the Reckoning, at most 2, and only if that seat's column won its front. |
| CF3-6 | Allied and Coerced archmages are each posted to a front or the hall. Their power works there, every round if Allied and every second round if Coerced. |
| CF3-7 | One Invoke list in combat holds the shard powers and the Overthrown archmages' powers. |
| CF3-8 | Unspent shard powers at the Threshold. Restoration: they end, because the shards go into the glass. Dominion: uses there are free. Synthesis: they stay. |
| CF3-9 | A companion dissents if they lean another way and are below Trusted. They still fight, then leave the guild at the fates. |
| CF3-10 | Morale and the enemy discount per shard are dropped. |
| CF3-11 | The seventh light follows F-13. A companion who stays leaves this timeline. If it is the wizard, only End This Timeline is offered. |
| CF3-12 | Without Aurel's annotation the Anchor starts the Fracture at 20 of 30 health. |
| CF3-13 | Enemy multipliers stay at 1.6, 2.0, 2.2 and 2.4 until played. Kassian's own damage is set low. |

Two earlier rulings still hold. Restoration needs all six shards (CF2-1). A fight
that cannot be built is reported plainly and can be retried (CF2-6).

## 2. The finale in order

| Stage | Steps | Added by this spec |
|---|---|---|
| Gathering | Gathering, council, path choice, dissent, nod | Real votes and dissent |
| Walls | Scene, posting, three front fights | Archmages can be posted |
| Fracture | Muster, scene, mirror, fight | The Anchor may start wounded |
| Threshold | Scene, fight, questions on Synthesis | The fight |
| Reckoning | Scene, fight, then scene and second fight on Synthesis | The boss |
| Aftermath | Seventh light, fates, conferral, minutes | Real results |

A loss in the hall spends one Anchor and the same fight starts again. The last
Anchor ends the finale. On Synthesis, losing the second Reckoning fight repeats only
that fight. Each step is saved before it shows, so a reload resumes there.

## 3. Walls, posting and attrition (as built)

- **Fronts.** Each is a 6 round hold on a map compiled from the player's campus, at
  1.6. The front falls after 2 breaches. A breach counts only when the party is
  outnumbered in the zone.
- **Order.** The first front is fresh. The second starts with its barrier at half and
  one attacker inside. The third has no barrier, and companions start at 60% health.
- **Corrupted seats.** Each sends a column to one front, dealt from the siege's seed.
- **Lost fronts.** A front is fought once. Each one lost adds a group to the Fracture.
- **Posting.** Each companion goes to one front or the hall, up to the party size per
  place. Injured companions cannot be posted.
- **Attrition.** Health carries between fights. Downed companions are out. Survivors
  of a lost front fall back, and the muster picks the hall party. An Anchor spent
  restores the wizard to full health.
- **Fracture.** Protect the Anchor (30 health, 1 armor) at 2.0.

## 4. The Threshold (built, stage 3)

All three fights run at 2.2 in the Ceremony Hall.

**Restoration: survive 6 rounds.** One shard goes home each round, in the order the
player collected them, with its `activation` line. The first force is on the board at
the start with 2 Sealkeepers. The others arrive at rounds 2 to 6. v1's extra rounds
for missing shards can never happen, so the `absence` line is cut.

| Shard | Arrives with it |
|---|---|
| Primal | 1 Gale Caller |
| Axiom | 2 Veil Warpers |
| Moment | 2 Read-Ahead |
| Binding | 2 Carrion Hounds |
| Schema | 1 Clockwork Bulwark |
| Deathless | 1 Grave-Caller and 1 Carrion Hound |

**Dominion: take the breach.** A `capture` zone at the enemy end of the hall, with an 8
round deadline. Defenders: 1 Foregone, 2 Sealkeepers and 1 Grave-Caller, then 2
Read-Ahead at round 3. Shard powers used here are not used up, which replaces v1's
50% bonus.

**Synthesis: hold the place between.** A centre zone for 5 rounds, with the walls'
breach rule. Attackers: 2 Veil Warpers and 2 Mirage Hunters, then 2 Read-Ahead at round
3. The three questions follow. Each answer without `synthesis_kept_<n>` adds 0.1 to the
Reckoning, up to 2.7 (F-17). The first question's panel says so, and the panel before
Kassian gives the result in numbers.

## 5. The Reckoning (built, stage 2)

The objective is to kill Kassian. The others flee when he falls. He brings 2
Sealkeepers and 1 Read-Ahead.

| Form | Authored health | Health at 2.4 | Damage | Rule |
|---|---|---|---|---|
| First form, all paths | 70 | 108 | 5, range 5 | One card fewer in the hand limit while he is in this form |
| Restoration: wears the titan | 90 | 139 | 6, melee | Every hit on him deals 2 less damage |
| Dominion: the breach answers | 70 | 108 | 5, melee | Strikes back at adjacent attackers, and units near him have fewer action points |
| Synthesis: goes on unread | 60 | 93 | 5, range 5 | Changes what he does each turn, always shown first |

- **Scaling.** Health grows with the square root of the multiplier, damage with all of
  it. v1's extra doubling of his health is dropped.
- **Changing form.** On Restoration and Dominion he changes at half health and keeps
  the same share of it. `ApplyPendingProfile` resets maximum health to the unscaled
  number, so that is fixed first.
- **The titan's rule (accepted by Magos, 2026-12-27).** The draft gave it a burst on death. The fight ends when he falls,
  so that rule could never act. The shell replaces it.
- **Synthesis.** He falls, `reckoning_mid` plays, and a second fight starts against the
  last form with 1 Sealkeeper and 1 Read-Ahead. Party health carries over.
- **Corrupted seats.** The elite of a Corrupted seat joins the first fight if the front its
  column attacked was lost, at most 2 (CF3-5). The panel for the lost front says so. The `corrupted` ledger line is reworded to match CF3-5.

## 6. What earlier choices give you (built, stage 4)

A screen called What You Carry In lists each power before the walls, with its effect
and its source.

| Choice | What it gives |
|---|---|
| Allied an archmage | Their power every round, at the one place they are posted |
| Coerced an archmage | The same power every second round |
| Overthrew an archmage | Their one-use power, in the Invoke list |
| Collected a shard | Its one-use power, in the Invoke list |
| Earned the Warden's Watch | The strongest enemy that is not a boss cannot move for 2 rounds, in every finale fight |
| Learned Aurel's annotation | The Anchor starts the Fracture at full health |
| Learned the seventh layer | Turns back the group from the Long Stair at the Fracture (built) |

- At most 2 archmages per place. They are not on the board and take no party slot. The
  walls cannot begin until every archmage is posted.
- A coerced traitor's power stops at the mirror scene, and 2 of their units join the
  Fracture. The posting screen warns that their loyalty is not certain.
- A shard power works once in the whole finale, or twice with the Binding Thread.
- Powers that bind or disable last 1 round on Kassian and never skip his turn. He still
  changes form at half health when his abilities are off.
- Dominion's Threshold allows each shard once for free, a spent one included.
- A power costs no mana and no action, and is used on the player's turn from the Powers
  button. Uses are spent when the fight counts: every wall fight, and a hall fight that is
  won. A lost hall fight is refought with the powers it began with.
- A fight that is saved half way keeps the powers used in it (`scene_moment_v1.md`).

**Each power.** The numbers are first estimates for the balance pass. "Joins you" means a
unit that acts by itself after the player's turn.

| Archmage | Posted, at the start of your turn | Overthrown, once |
|---|---|---|
| Wenna | 1 random card of the wizard's school to the wizard's hand (any school for an Adept) | The wizard draws 5 cards |
| Aurel | The enemy with the most health has no abilities for 1 round | The next 3 spells cost no mana |
| Hess | Every plan is shown, and each of your units heals 2 | 3 dire wolves join you |
| Joren | Imbues the ground under and beside the enemy with the most health: fire, frost, lightning, earth, by round | Imbues every free tile, 10 damage to every enemy |
| Cael | The enemy with the highest damage deals half damage and cannot move for 1 round | No enemy moves or acts for 1 round. Kassian only deals half damage and cannot move |
| Ondria | Raises the last enemy that fell at half health, at most 2 standing | Every enemy takes the damage it has dealt in this fight |
| Bram | A turret beside the wizard when none stands: 22 health, 6 damage, range 4, and 3 more damage for each one after the first | A Grand Turret joins you at the centre |

| Shard | Its power |
|---|---|
| Primal Shard | As Joren's one-use power |
| Axiom Stone | No enemy has abilities for 1 round |
| Moment Eternal | The next time the wizard or a companion would fall in this fight, they stay up at half health |
| Binding Thread | None of its own. The others can be used twice |
| Schema Core | A Grand Turret joins you at the centre |
| Deathless Covenant | 2 honored dead join you, under the names of your own dead |

The code is `ConvergencePowers.cs` (who, when and how many) and
`CombatManager.ConvergencePowers.cs` (what each does).

## 7. Numbers

Every new number here is an estimate. None has been played. The wizard starts at 20
health before gear, and a Foregone hits for 19 at 2.4.

## 8. Council, dissent, seventh light and fates (built, stage 1)

- **Council.** Each companion votes by their own lean, or else by school and then by
  personality (F-6). Votes are advisory.
- **Dissent.** Decided when the answer is given and saved in
  `ConvergenceState.Dissenters`. Later loyalty changes do not alter it.
- **Seventh light, Restoration only.** A companion qualifies if they are present, not
  downed or injured, have finished their arc, are Trusted or above and do not dissent.
  The most loyal steps up, and ties go by roster order. Otherwise it is the wizard.
  Saved in `ConvergenceState.AnchorId`.
- **The cost is stated first.** The path choice lists, in plain words, who would leave
  after a victory on each path and who would stay in the Seal.
- **Leaving.** Dissenters and a companion in the Seal leave once the fates are read
  (`CompanionRoster.LeaveGuild`). They are alive, their equipment returns to the
  stores, and they cannot be recruited again in this timeline.

| Companion's state | Fate line |
|---|---|
| Dissented | leaves |
| Arc finished, Trusted or above | unique |
| Arc finished, below Trusted | distant |
| Arc unfinished, Trusted or above | unfinished |
| Anything else | plain |

## 9. Bugs this closes

| Bug | Closed by |
|---|---|
| STORY-17: council, dissent, fates and minutes always empty | Stage 1 |
| STORY-22: the seventh light is never chosen and has no effect | Stage 1 |
| SPEC-STORY-06: the middle scene of the Synthesis Reckoning never plays | Stage 2 |

## 10. Build order and checks

1. **Council to fates.** Section 8 and the wounded Anchor. Built.
2. **Kassian.** The boss, his forms, the form change fix and the second Synthesis fight. Built.
3. **Thresholds.** The three fights and the shard arrivals. Built. `capture` was tried in
   the Ceremony Hall and works there.
4. **Powers.** Archmage posting, the Invoke list, the Warden's Watch and What You Carry In. Built.

Every stage runs the build gate, `tools/verify_content.py`, `--verify-saves` with each
new saved field, and `tools/verify_finale.py`, which plays the finale from first panel to
ending on each path. That run decides the fights instead of fighting them, so difficulty
and length have to be judged by hand.

**Out of scope:** a titan model, new music, story after a victory, and any change to the
wall fights.
