# Class capstones v1: the top of each school (sketches, 2026-11-22)

Status: **sketches, held back by ruling.** Shardfall reward G1 (`docs/shardfall_v1.md`
section 3). Nothing here is built, and nothing is to be built until later in the design.

## Rulings (Magos, 2026-11-22)

| # | Ruling |
|---|---|
| C1 | The top of a school's class features is a new capstone that only its shard opens. |
| C2 | **Held back until later in the design.** They wait with the shard descents (`docs/shard_descents_v1.md`) for the planned combat features. |
| C3 | **Passive is probably the right call.** Kept open: an activated capstone allows more interactive and more powerful decisions by the player, which may be an interesting mechanic. Decide per capstone when they are designed in full. |
| C4 | **The Druid's opens in part with each grove**, not only at three. |

Not ruled: whether capstones may carry things from one fight to the next (see the concerns).

## What a capstone is

- One permanent rule for a school, held from the moment its shard is picked up.
- It changes how the school plays in every later timeline. It is not a card: the school's
  Legendaries are its Regalia, and a shard already grants all of them (H6b).
- It should be the school's own signature turned in the player's favour: the same idea
  the shard's vault uses against the party.
- It works with what the school already does (school identities from
  `claude/card_audit_v1_2026-07-29.md`).

## The sketches

| School | Opened by | The school today | Capstone sketch |
|---|---|---|---|
| Arcanist | axiom | Charge and burst, spells matter, structures | **The Second Reading.** The first spell you cast each round is cast again, free, at the end of your turn. |
| Enchanter | binding | Glyphs, displacement, denying the enemy's economy | **The Standing Oath.** Your glyphs do not expire. A fight begins with one glyph of your choice already laid. |
| Necromancer | deathless | Memorials, spirits, drain | **The Long Memory.** Memorials and spirits left at the end of a fight are there at the start of the next fight of the same outing. |
| Chronomancer | moment | Postpone, echoes, card selection, second chances | **The Held Breath.** Once a fight, take your turn again from its start: the board returns, and the cards you played come back to your hand. |
| Tinker | schema | Construct swarms, set-up artillery | **The Standing Works.** Constructs that survive a fight march with the party to the next fight of the same outing. |
| Elementalist | primal | Imbued terrain, area damage, pushing | **The Living Ground.** Terrain you imbue spreads to one tile beside it at the start of each of your turns. |
| Druid | groves, in parts (C4) | Growth and living ground, beasts, harvest | **The Rooted Circle.** Every fight begins with living ground under each of your units. In parts: under the wizard at one grove, under two units at two, under all at three (Claude's split, not ruled). |
| Adept | every shard, in shares | The generalist: mana, reflexes, a little of everything | **The Sixfold.** Each shard held gives the Adept a lesser form of that shard's capstone. Whole at six. |

## The Adept's shares (sketch)

| Shard | The Adept's share |
|---|---|
| axiom | The first spell each fight is cast again |
| binding | One glyph of your choice laid at the start of a fight |
| deathless | The first ally to fall each outing rises at the start of the next fight |
| moment | Once an outing, take a turn again |
| schema | One construct that survives a fight marches on |
| primal | The first terrain you imbue each fight spreads once |

## Concerns to settle when these are designed in full

1. Three sketches (Necromancer, Tinker, most of the Adept's shares) carry something from
   one fight to the next. That rewards long outings. In play in November 2026 a party
   could barely cross a province. Either outings become survivable first, or these pay
   out inside one fight.
2. The Chronomancer's is the strongest by a wide margin. It may need a cost. It is also
   the natural candidate for an activated capstone (C3).
3. The Elementalist's spreads without limit in a long fight. It probably needs a cap.

## What already exists for these to hook into

- `Shardfall.DruidGrovesFlag` (`druid_groves_complete`) is written at three groves, and
  `Shardfall.GroveCount(save)` gives the number for the parts in C4.
- `Pinnacles.Has(save, key)` answers "does the guild hold this shard".
