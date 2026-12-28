# Session log 2026-12-28: card texts that fit, and the last four cards

Branch `claude/project-thread-f8l006`, for `combat/c3-posts`. Two commits, one for
each part, so the second can be reverted alone.
Compiled with `tools/build-check.sh`: exit code 0. Run headless. Nobody has played
it with a mouse yet.

## Part 1: card texts

- Before: 177 of 3,020 card halves (every card at every tier) ran past the bottom of
  their box. Now none do.
- 257 texts in 62 files are shorter. No rule was meant to change.
- A text too long for the normal size steps down to size 12 or 11. 96 halves use it.
- `godot --headless -- --verify-card-fit` lays out every half on the real card scene
  and fails when any is cut off. The writing limits are in
  `docs/card_text_style_guide_v1.md`, section "Length".

## Part 2: Repulsor Ring, Undertow, Backdraft and Cinder Cone

This replaces the 2026-12-27 ruling that they stay unfinished. No card is marked
`wip` any more. A half that repeated another card has something of its own:

| Half | Repeated | Now |
| --- | --- | --- |
| Repulsor Ring, bottom | Counterweave, Extend | Gain 3 shield. Gain 1 Charge for each enemy exactly 2 tiles from you (max 3). |
| Undertow, top | Sands of Time | Defer target enemy's attack. Your scheduled spells mature by 1 turn (+2 damage). |
| Undertow, bottom | Sands of Time or Hasten | Your soonest scheduled spell resolves 1 turn sooner. If you have one, Defer target enemy's attack. |
| Backdraft, bottom | Flashover | Deal 2 damage to target enemy. Pull it 2 tiles toward the nearest empty Fire tile. |
| Cinder Cone, bottom | Nothing, but it was a Reflex move | +2 move range this turn. Gain 2 armor. Tiles you leave become Fire. Studied. |

Fixed on the way: "resolves 1 turn sooner" could shorten the timer of an echo instead
of a spell, because both sit in the same list. It now takes only spells. Sands of
Time uses the same rule.

New test cases: Backdraft and Cinder Cone in the `elementalist` suite, Repulsor Ring
and Undertow in the new `arcane_time` suite.

## Not done

- No balance pass. Every number in part 2 is a starting value.

## To verify in the game

- The smaller text size is readable at your screen size.
- Indraft beside your own companions: the drag can bring an enemy toward them.

## Rulings needed

- Are the four new halves in the table right for their classes?
- Repeating strikes (Time Walk) do not mature, so Undertow's top does not add to them.
  Should it?
