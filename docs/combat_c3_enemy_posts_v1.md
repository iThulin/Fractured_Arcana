# Combat C3: enemies that hold a post (spec v1, 2026-11-24)

Status: BUILT, not compiled, not played. Uncommitted on `main` in the Mac working copy (`~/Development/Fractured_Arcana`), on top of `bccce5e`. Third stage of `docs/combat_overhaul_v1.md`.

Since the last doc: the guard approaches (`docs/combat_c2b_guard_approaches_v1.md`) were committed as `bccce5e`. Every branch was merged into `main` and deleted on 2026-11-24, so `main` is the only branch. Magos on slipping past a guard: "feels ok, I'm not really sure what it accomplishes" (see section 6).

## 0. Why this stage came before slots

The overhaul doc put named map slots next. This was moved ahead because both new missions were one-sided: in a slay fight the leader walked at the party like any other enemy, and in a reach fight nothing defended the marked ground. It is also the closest answer left to "the enemy does not respond to me".

## 1. The case against, first

On 2026-07-27 the `hold_until_near` routine was changed from holding to advancing, because a unit that held its ground could be ignored for free and farmed armour while it waited. Putting holding back risks the same thing. Two differences make it worth trying: the post is now somewhere the objective forces the party to go, and a post-holder gains no armour. Confidence that it plays better than a charging leader: moderate.

The first cut is two behaviours built on one routine. A third (a runner that calls reinforcements) was proposed and left out: it needs an object to run to.

## 2. The rule

A post-holder is a melee enemy with a post tile. Each time it plans:

1. **Hurt** (below full health): it leaves the post for good and fights as an ordinary soldier.
2. **Someone within 3 tiles of the post:** it advances on the nearest of them and strikes.
3. **Otherwise:** it stands. If it was drawn or pushed off the post, it walks back. It gains no armour.

The rule is stateless on purpose: intents are planned more than once a round, so "was I hit since last time" would be lost on the second pass. "Below full health" reads the same every time. Armour and shield soak hits without provoking it.

Intents are still locked a round ahead. A leader hit on your turn stands through the next enemy phase, as its marker promised, and comes for you the round after.

## 3. Who gets a post

| Fight | Who | Where |
|---|---|---|
| slay | the leader | the tile it spawned on |
| reach | the toughest eligible enemy, when three or more took the field | the free tile of the marked ground nearest its centre; it is moved there at spawn |

Eligible: plain melee units (`melee_advance`, `melee_target_highest_hp`, `hold_until_near`, `melee_hunt_wounded`) with no scripted cycle and no `immobile` or `bulwark` tag. A ranged leader keeps its own routine, which already keeps its distance.

## 4. What the player sees

- Log at the start: "[name] holds its ground. It strikes anything within 3 tiles, and comes for you once it is hurt." or "[name] guards the marked ground. ... and leaves its post once it is hurt."
- The enemy roster's behaviour line: "Holds its post and strikes anything within 3 tiles of it. Once hurt, it leaves the post and comes for you."
- Its intent marker shows a guard beat of 0 while it stands.

## 5. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Posts.cs` | new partial |
| `CombatManager.EnemyIntents.cs` | one planner entry (`hold_post`); one hook at the head of `ExecuteGuardIntent` |
| `CombatManager.cs` | one call after `BindSlayTarget` |
| `UI/UIContent.cs` | the behaviour line |

`hold_post` is a runtime-only key. It is never authored in unit data, so the unit registry's validator does not need to know it. No save-graph change.

## 6. Open from play: what does slipping past accomplish?

Magos could not say what slipping past a guard gets him. The honest answer is "you got past without losing 8 standing with an archmage", and neither half of that is visible: nothing on screen says what the guard was keeping you from, and standing has no effect you feel in the moment.

Ruled for now: leave it as built, spend nothing more on it, and revisit when courts read fight results (overhaul stage C6). If it still means nothing then, cut it and keep `reach` as a mission the situation dictates.

## 7. Acceptance (by play)

1. Debug launcher, slay, three melee enemies: the leader stays on its tile while the other two advance.
2. Walk a unit within 3 tiles of it: it plans an attack on that unit.
3. Hit it from farther away: it stands through the next enemy phase, then comes for you and does not go back.
4. Shove it off its tile without hurting it: it walks back.
5. It gains no armour while it stands.
6. A ranged leader behaves as before.
7. Debug launcher, reach, three or more enemies with a melee unit among them: one enemy starts on the gold ground and stays there.
8. Reach with two enemies: nobody is posted.
9. A normal fight (no slay, no reach): nothing changes.

## 8. Starting values

Leash 3 tiles. One warden. Three enemies before a warden is posted.
