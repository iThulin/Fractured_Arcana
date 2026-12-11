# Session Log — 2026-07-29 — Card Text Language Unification

**Request:** "Can you help me go through the cards and unify the language on all card faces?" — a full editorial pass over every `rules_text` in the card pool, run immediately after the audit implementation was committed, as the final polish before the first full-scale playtest.

## Style decisions (locked via user choice)

1. **Full sentences.** Every rules_text is one or more complete sentences ending in periods. Durations read "for N turns."
2. **Caps for keywords.** Statuses (Slowed, Rooted, Frozen, Stunned, Burned, Poisoned, Weakened, Blinded, Haunted, Hexed, Named, Delayed, Silenced) and school resources (Charge, Foresight, Wilding, Grief, Weave, Heat, Schematics) are capitalized. Generic nouns (mana, armor, damage, tile, card, turn) stay lowercase.
3. **Statlines:** label-first slash format — `(HP 24 / DMG 7 / SPD 1)`.
4. **No ALL-CAPS emphasis.** Counts render as digits ("Deal 3 damage", "Draw 2 cards").
5. **No semicolons.** Compound effects split into separate sentences; parenthetical asides use commas or parens.
6. **Keyword verbs** (Name, Seek, Foretell, Harvest, Imbue, Rewind, Fast-Forward) keep their capital when used as the mechanic's verb.

The full guide is `docs/card_text_style_guide_v1.md` (repo + project).

## Scope and method

- **177 card JSONs**, **1,509 face texts**: 354 base-half rules_text + 1,155 upgrade-tier rules_text patches.
- Regex normalization passes (durations, statlines, digit counts, keyword caps, semicolon splitting) plus an exact-override dictionary for texts needing hand-written phrasing.
- Automated style scan enforced the rules; iterated until clean.

## Verification

- **Final scan: 0 style violations** across all 1,509 texts (semicolons, missing periods, ALL-CAPS, "within N tiles" drift, "draw a card" vs digits, slash-turn shorthand, bare "deal", keyword misfires — all zero).
- Pool schema errors unchanged at **49** before/after this pass (all pre-existing drift from earlier sessions; down from 80 at the start of the 2026-07-29 sessions).
- **No C# changed in this pass** — zero new build risk. The standing caveat about building in Godot applies only to the earlier passes' C# (post-cast machinery, audit implementation), which still has never been compiled in the sandbox.

## Meaning-truth fixes (text now matches implementation)

- **Precognition:** "discard the rest" → "The rest go to the bottom." (ScryEffect bottoms unkept cards; it never discarded them.)
- **Druid Take Root:** fixed subject drift — "…are Rooted for 2 turns. You gain 6 armor." (previously read as if the enemy gained the armor).

## Regressions caught by self-scan and repaired before delivery

- A statline pass briefly rewrote lone `(range 3)` as `(RNG 3)` — reverted.
- "Charge" capitalization misfired twice: "Boars Charge" (verb, not the resource) and Grief-school texts saying "per Charge spent" — fixed to "Boars charge", "per Grief spent", "Grief Charge"→"Grief".
- The style guide's own selection template contained a banned semicolon — amended to "Keep 1. The rest go to the bottom."

## Delivery

All files committed directly to `/Users/ianthulin/Development/Fractured_Arcana/` via the device bridge in 4 batches, **zero rejections**:

1. `docs/card_text_style_guide_v1.md` + 45 Adept/Arcanist cards
2. 45 (Chronomancer, Druid)
3. 45 (Druid tail, Elementalist, Enchanter)
4. 42 (Necromancer, Tinker)

## Standing items

- Godot build verification of all C# from the earlier 2026-07-29 passes (post-cast choice machinery, audit implementation, Tinker T1–T4 trees) — never compiled in the sandbox.
- 49 pre-existing schema-drift errors in the pool (catalogued in the audit) remain untouched by this pass.
