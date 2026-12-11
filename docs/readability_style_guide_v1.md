# Readability style guide v1 (draft, 2026-11-24)

Status: DRAFT for ruling. It governs every mark, effect and line of rules text added to combat from here on, placeholder or final. It extends `docs/field_visual_vocabulary.md` (one channel per kind of thing, accepted 2026-11-11) from the field into the fight.

**Why now (Magos, 2026-11-24):** "In general readability is something that I need to start developing if I am going to be putting more systems in place." In one day the fights gained a leader, posts, marked ground, vents, whiteouts and two new objects, and nearly all of it was explained only in the log. On the frozen basin there was no way to tell ice that slides from ground that is only pale blue.

**Source.** Magos brought the League of Legends VFX discipline's public style guide as a model. This guide borrows its structure and several of its principles, restated for a turn-based hex game. Where a rule comes from it, the rule says so.

---

## 0. The case against, first

1. **That guide solves a different problem.** It is written for effects that last a second or two in a real-time team fight. Its hardest problems (how long an effect lingers, motion blur, ten effects overlapping at once) barely exist here. This game's problem is persistent state: what a tile, a unit or an object will do when the player acts on it, on a board that sits still while they think.
2. **A guide is cheap to write and expensive to follow.** The placeholder art breaks most of it today. A guide that is not enforced on the next three features is decoration.
3. **Half of readability here is text, which a VFX guide does not cover.** Section 6 is new.

So: take the principles that transfer, add the ones a turn-based game needs, and enforce it with the checklist in section 8. Confidence that the principles in sections 1 to 5 are right for this game: moderate-high. Confidence in the specific values and colours: low until the art pass, and they are marked as starting values.

## 1. The test

**Before the player commits to an action, can they tell what will happen?**

Everything else serves that. If a rule can hurt the player and they could only have learned it by being hurt, the rule is not finished.

## 2. One channel per kind of thing

The field rule, extended to combat. A new mark picks its channel from this table and does not borrow another.

| What it is | Channel | In combat today |
|---|---|---|
| Ground with a rule | A drawn pattern on the ground, never a tint alone | Element tiles: built with this guide (section 9). Before it, a tint only. |
| A boundary or a zone | A line or a low wall at the edge | Movement (blue lip), enemy threat (red wall), objective and marked ground (gold wall) |
| Something about to change | Motion, or a mark that is plainly temporary | Telegraphed map events (amber) |
| A thing you can act on | A silhouette that is not a unit's | Field objects. Today they are capsules, the same shape as units. Debt. |
| Whose it is | Colour, and only this | Player, enemy, neutral |
| How much, and the exact rule | Text | Tooltips, the move preview, the banner |

Reserved colours, which no new mark may reuse for another meaning: blue is your movement, red is enemy threat, amber is "this will change next round", gold is the objective. School and element colours belong to spells and cards.

Ground marks use no colour at all: one dark ink over a pale halo, so the mark reads on snow and on ash alike and cannot be mistaken for threat or ownership.

## 3. Primary and secondary (from the Riot guide)

Every mark and every effect has one **primary** part, which states the gameplay fact, and may have **secondary** parts, which carry theme.

- The primary part is the thing the player must read to act: the edge of an area, the tile a strike will land on, the unit that is the objective.
- Primary gets the contrast: a hard edge, high opacity, a clear shape.
- Secondary is soft, low in opacity, small, and never competes.

Applied here: a vent's primary is the exact set of tiles that will burn. Smoke, glow and embers are secondary and may not cover or blur that edge.

## 4. Accuracy (from the Riot guide)

- A mark covers exactly the tiles the rule covers. Not one more because it looks better, not one fewer.
- Areas are drawn at ground level, on the tiles, so the camera angle cannot shift them.
- A preview and its result must agree. If the move preview says a unit stops on a tile, it stops there. Where the engine cannot promise that yet (a slide, a push into something), the preview says so in words.

## 5. Loudness matches importance (from the Riot guide)

How loud a mark is (size, contrast, opacity, motion) follows how much it matters to the decision in front of the player. The ladder for this game, quietest first:

1. Ambient scenery.
2. Ground with a rule.
3. Your own movement range.
4. Enemy threat.
5. A telegraphed map event.
6. The objective.
7. An action that will down one of your units, or lose the fight.

A new mark is placed on this ladder before it is drawn, and may not be louder than the rung above it. At most two things on screen sit at rung 5 or higher at once. If a fight would show three, that is a design problem (too many clocks), not an art problem.

Two supporting rules from the same source:

- **Each layer keeps to its own range of brightness and saturation.** The painterly ground stays in the middle. Units sit above it. Marks and magic may go brighter and more saturated than either. The black and gold interface owns the extremes. A mark that matches the ground's range disappears into it, which is exactly what the frost tint did on the frozen basin.
- **An effect has three beats: a warning, the event, and a short fade.** Here the warning is the telegraph a round ahead (already law for anything lethal). The fade is brief. What remains afterward is state, and state is shown by a ground mark or an object, not by a lingering effect.

## 6. Rules text (not in the Riot guide)

A rule that matters is findable in at least two of these three places, and anything that can down a unit is in all three:

| Place | When the player reads it | Example |
|---|---|---|
| On the board | at a glance | the ground mark, the wall, the object |
| On hover | while deciding | the tile tooltip, the move preview line, the object's card |
| Before the fight | while planning | the deployment screen: the biome, the objective, the clocks |

The log is a record of what happened. It is never the only place a rule is stated.

Wording follows `docs/voice_and_terms_v1.md`: plain, with numbers, addressed to "you".

## 7. What does not transfer from the Riot guide

- Motion blur and frame-rate concerns.
- Rules about effects overlapping in a team fight. The equivalent here is the two-loud-things limit in section 5.
- Per-theme colour palettes. School and element colours already exist (`SchoolColors.cs`, `ElementColors.cs`).
- Hand-painted texture rules. Those belong to `painterly_style_guide.md`.

## 8. The checklist

A mechanic is not done until each line is answered. This is the enforcement.

1. What is the one fact the player must read, and which channel from section 2 shows it?
2. Does the mark cover exactly the affected tiles, at ground level?
3. Where is it on the ladder in section 5, and is anything on screen now too loud?
4. Is the rule on the board, on hover, and before the fight? Which two at least?
5. Does the preview agree with the result? If it cannot, does it say so?
6. Is it telegraphed a round ahead if it can down a unit?
7. Does it reuse a reserved colour for a new meaning? If yes, change it.

## 9. Where the game stands against this guide

Built with this guide (uncommitted, not compiled, not played):

- **Ground marks.** Element tiles carry a drawn pattern: frost three streaks, fire three teeth, lightning a bolt, earth a square. Dark ink over a pale halo. (`MovementZoneRenderer.GroundMarks.cs`)
- **The tile tooltip states the rule.** "Ice. A unit that enters keeps sliding the same way."
- **The move preview warns.** "ice: you slide on", "fire: you are burned", for the tile the unit ends on.
- **Field objects can be targeted** by an aimed spell. They could not be before.

Debts, in the order they should be paid:

| # | Debt | Rule broken |
|---|---|---|
| R2 | Field objects are capsules, like units, and say nothing on hover | 2, 6 |
| R3 | The biome's rules, the objective and the clocks are not on the deployment screen | 6 |
| R4 | The move preview does not show where a slide ends, or ice crossed on the way | 4 |
| R5 | The slay leader is marked only by "(leader)" in its name | 2, 5 |
| R6 | A post-holder's post and reach are not drawn | 2 |
| R7 | A whiteout has no mark on the board while it lasts | 6 |
| R8 | Weather on the field map still uses colour for harmful or not (from the field vocabulary's own debts) | 2 |

## 10. Rulings needed

| # | Question | Default |
|---|---|---|
| RG1 | Adopt this guide, and the checklist as the definition of done | Yes |
| RG2 | Ground marks in neutral ink, no element colour | Yes. Colour stays free for ownership and threat. |
| RG3 | At most two loud things on screen | Yes, as a design limit on clocks per fight |
| RG4 | Pay the debts in the order tabled | Yes: objects, then the deployment screen |
