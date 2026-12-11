# Voice and terms v1 (proposed, 2026-11-10)

Status: proposal. Nothing is rewritten under it yet except the end-of-timeline screen (TE1), which is its first example. Rulings needed are in section 7.

**Asked (Magos, 01:15 and 01:19):** the wording in the game is hard to read, not physically: it tries to be poetic without explaining anything. This has bothered him for a while. He wants a foundational overhaul of the tone of the narration and the game elements so that everything is consistent and easier to understand, while keeping the theme elements built so far.

---

## 0. The case against, first

**The voice is the game's identity.** The Register, the moons, the readings and the unmaking are what make this not read like every other tactics game. A plain-language pass done carelessly produces a generic one. And the text is large: about 185,000 words in about 12,700 player-facing strings, of which 109,000 are story (encounters, chronicle, lore). Rewriting all of it is months of work and would destroy the part that is working.

The answer is that the problem is not the poetry. It is that **poetry is being used to give instructions.** "The castle withdraws" is a fine line of story and a bad way to say you lost a fight. So the overhaul does not flatten the voice. It separates three kinds of text and gives each its own rules, and it fixes the names, because half the difficulty is that one thing has three names. Confidence: high on the diagnosis, moderate on the size of the work until stage 2 is done.

---

## 1. Three registers

| Register | Where | Job | Voice |
|---|---|---|---|
| **Instruction** | Buttons, labels, tooltips, dialogs, toasts, results of a fight or an action, errors, tutorial steps, quest objectives | The player must act on it | Plain. Rules in section 2. |
| **Rules text** | Cards, items, buildings, doctrines, spells, maneuvers | The player must predict an outcome | Exact and terse. Already governed by docs/card_text_style_guide_v1.md; this doc only adds the glossary. |
| **Story** | The Register's remarks, encounters, the chronicle, lore, companion arcs | The player should feel something | The existing voice, kept. Rules in section 3. |

A string belongs to exactly one register. When a sentence is doing two jobs, it becomes two sentences.

## 2. Instruction rules

1. **Say what happened, then what it changes, then what to do.** "You lost an Anchor. 1 left. Lose it and this timeline ends."
2. **Address the player as "you".** Not "the wizard", "the guild" or "the candidate" when it means the player.
3. **Use numbers.** "Needs 300 gold", never "more than the purse holds".
4. **One idea per sentence. Common verbs:** lose, gain, spend, unlock, upgrade, start, end, move, fight.
5. **No metaphor and nothing acting that cannot act.** Not "the sky closes it", "the moon is held", "the door opens somewhere new".
6. **One name per thing,** from the glossary, capitalised when it is a game term.
7. **A reason is shown, not hidden in a tooltip,** when a button is disabled.
8. **The test:** could a new player act on this sentence without having read any other sentence?

## 3. Story rules

Story keeps its voice. Four limits:

1. **Story never carries the only copy of a rule.** If the player needs it to play, an instruction says it too.
2. **A choice says what it does.** The label may be in voice; its cost or effect follows in plain words: "Buy the farmer a drink. (5 gold, +1 Regard)".
3. **Story uses the glossary's nouns the same way.** It may also use the old words (reading, unmaking) as its own language, because the instruction layer has taught the plain one.
4. **The Register is a character, not a tooltip.** When it teaches (the tutorial remarks), its last sentence is a plain instruction. When it only remarks, it stays out of the way of anything the player must read.

## 4. Glossary (proposed)

One player-facing name per thing. "Story" means the old word survives only in story text.

| Thing | Use | Retire from instructions |
|---|---|---|
| One attempt at the world, from founding to reset | **Timeline** | reading (story), cycle (code only) |
| A timeline ending | **ends / is lost / is won** | unmade, unmaking (story) |
| Keeping the same timeline past the Conjunction | **Continue this timeline (Year N, harder)** | Perfect the Timeline |
| Making a school playable | **Unlock** a discipline | declare (story: the conferral) |
| The fight that unlocks it | **Exam** | practical |
| The month | **Moon** ("Moon 5 of 12"); **new moon** for its start | lunation |
| The year's end | **Grand Conjunction**, kept, always glossed once as "the end of the year" | |
| The tutorial stretch before the first new moon | "before the first new moon" | the interval |
| The talking book | **the Register**, kept | |
| Lives | **Anchors**, kept | |
| Permanent legendary cards | **Regalia**, kept | |
| The six seal pieces, and school pieces | **Shards**, **Facets**, kept | |
| Building upgrades that change play | **Doctrine**; a chosen one is "active" | charter, chartered |
| What you know about a place | **Rumored, Sighted, Known**, kept | charted |
| Leaving the castle to play a place | **Expedition** | sortie, dive, stride (also retiring in code, C3) |
| Companions left to work somewhere | **Assignment** | posting, detachment |
| Getting a specific card from the Library | **Research** a card | commission |
| Copying a card you know | **Copy** a card | mint |
| School progress | **Mastery**; the threshold is "enough mastery to unlock" | fluent, fluency |

Kept as they are, each with a one-line tooltip wherever it first appears: Gold, Materials, Supplies, Splinters, Essence, Hull, Fuel, Influence, Held, Seize, Province, the Convergence, the Anchorhold, Waystone, Marginalia.

## 5. Before and after

| Now | Proposed |
|---|---|
| "Defeat. The castle withdraws." | "Defeat. You lost the fight. Your party returns to the castle." |
| "Perfect the Timeline (Year 2)" / "Let It Unmake (Return to Campus)" | "Continue This Timeline (Year 2, enemies +10%)" / "End This Timeline" |
| "The moons align and the timeline strains toward its close." | "The year is over. Continue this timeline into a harder year, or end it and start a new one. You keep your campus, cards and mastery either way." |
| "Declared disciplines are permanent and playable at every new timeline. Declaring takes a teacher, that school's mastery and the Grand Hall. Then you sit its practical." | "Unlocked disciplines are permanent. To unlock one you need a teacher of that school, 8 mastery in it, and the Grand Hall. Then pass its exam." |
| "Teacher - · Mastery 0/8 · Grand Hall ✓ · Practical -" | "Needs: a teacher · 8 mastery (you have 0) · pass the exam" |

## 6. The work, in order

Sizes are words of player-facing text, counted from the checkout.

| Stage | What | Size | Kind of work |
|---|---|---|---|
| V0 | The rulings in section 7 | | |
| V1 | The loop: Conjunction and Convergence dialogs, fight results, Anchors. The end screen is done. | under 1,000 | Rewrite |
| V2 | The opening: prologue task lines, Standing Orders and First Lunation steps, the Register's tutorial remarks, quest objectives | about 8,000 | Rewrite. This is the segment already flagged as needing work. |
| V3 | Strategic map, campus panels, overworld, shared UI | about 20,000 | Rewrite |
| V4 | Combat and negotiation UI | about 10,000 | Rewrite |
| V5 | Buildings and doctrines, items, overworld spells | about 4,500 | Rules-text pass |
| V6 | Cards | 18,500 | Glossary check only; the style guide already holds |
| V7 | Story: encounters, chronicle, lore, arcs | about 109,000 | Not rewritten. Choice labels and results checked against section 3, found by a script, fixed by hand. |

Two things make it stick: a `tools/verify_copy.py` that fails on retired words in instruction strings, and a short rule in `CLAUDE.md`'s writing section pointing here.

V3 should follow the stride carve (C3), or text is rewritten for screens that are about to be deleted.

## 7. Rulings needed

| # | Question | Default |
|---|---|---|
| VT1 | The three registers and the instruction rules | As sections 1 to 3 |
| VT2 | "Timeline" everywhere in instructions; "reading" only in story | Yes |
| VT3 | "Unlock" and "exam" for declare and practical | Yes |
| VT4 | "Moon" for lunation | Yes |
| VT5 | "Doctrine" only; drop charter | Yes |
| VT6 | "Expedition" and "assignment" for sortie, dive, posting, detachment | Yes |
| VT7 | "Research" and "copy" for commission and mint | Yes |
| VT8 | Story text is not rewritten, only checked | Yes |
| VT9 | Which theme words are untouchable | The Register, Anchors, Regalia, Shards, the Convergence, the Grand Conjunction, moons |
