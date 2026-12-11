# Session Log — 2026-07-29 · Post-Cast Design Space, Implemented

*Implements `claude/post_cast_design_space_v1.md` §2–§6 in full (all six phases).
41 files written to the working tree, **uncommitted** — review with `git diff`.
Not compiled here (no NuGet access in the sandbox); build in Godot before anything else.*

---

## 1. Prerequisite tech

**Per-card cost modifier** — `GameState.CardCostDeltas` (keyed by `Card.InstanceId`,
because halves are shared across instances — CardDatabase's clone is shallow).
Lives in `ManaCost.EffectiveAmount` behind a new `GameState.CostContextCard` pin,
the same one-formula discipline as the tithe, so affordability, payment, and the
hand's mana pips cannot disagree. Unlike the global discounts' pay-then-refund
shape, a per-card discount **can** make an unaffordable card castable — that is
its entire text. Consumed on cast; Perfected cards exempt. Discounted pips render
in `UITheme.Success`; per-card provider wired through `DeckUiManager.SetPerCardCostProvider`
→ `CardUi.EffCost(half)`.

**Two bugs found and fixed in the cast path** (`Rules.TryCastWithTargets`):
- `NextSpellCostReduction` was consumed AFTER the refund block ran → Accelerando's
  discount was eaten and never paid back.
- The refund credited only the legacy `s.Mana` dict, never the unit's authoritative
  pool → equipment first-card discounts never actually returned mana.

**Choice-seam extensions** (`CardChoiceRequest`): `OrderMatters` (sequencing all N
is not degenerate), `AllowFewer` (up-to-N), `AllowCancel`/`OnCancelled` (cast-time
questions only), `SyntheticOptions` (choose-one stubs render as text, never as live
CardUi), `DefaultToNone` (headless sculpt keeps its hand). Shared publish-or-queue
moved to `GameState.RequestCardChoice`, with a `ResolutionDepth` counter so a choice
requested **outside** a resolver pass (a continuation, an Almanac tick) dispatches
directly instead of stranding in `PendingChoice` — that hole predated this session
(a scheduled scry would have wedged its cards).

## 2. Un-stubbed cards (text finally matches behavior)

| card | was | now |
|---|---|---|
| Cascade Bolt / Arcane Recall | returned top of discard | player picks from discard (+ preview-mutation guard that was missing) |
| Magnum Opus | +3 caster-wide damage forever, no choice | pick card(s): cost 0 for the fight, +bonus pinned for its own resolution (Resolver), returns to hand instead of discarding |
| Tome Bind | bound `hand[0]` | player picks |
| Living Spell | flat 8HP/5DMG, no exile; card's own `hp_per_mana` JSON never read | pick a card to exile; stats scale with its mana |
| Spell Storm | cast ONE card in deck order; `count:3` never read | reveals N, player clicks resolution order (`OrderMatters`) |
| Precognition / Prophecy discounts | logged "not implemented" | real per-card discounts |
| Riptide (Undertow, wip) | `{"type":"advance"}` — half the printed card missing | real choose-one |

## 3. New mechanics

- **`choose_one`** — cast-time modal (input layer, per the bucket test — NOT a
  continuation). Drop pauses → mode picker (synthetic text stubs, cancel free) →
  drop **replayed** with the index, same discipline as two-step targeting. Index
  rides `EffectSnapshot.ChosenOption` so stack interleaving can't clobber it;
  AI/headless resolve option 0.
- **`seek`** — filtered tutor (`look`/`keep`/`filter_tag`/`charge_per_bottomed`).
  Whiffs log what was seen and bottom everything.
- **`foretell`** — delayed hand: `GameState.Foretold` ticks in StartPlayerTurn
  (the Almanac's sibling: Almanac schedules effects, Foretell schedules cards).
  Arrivals ignore MaxHandSize; a dead owner's card lands in their discard.
- **Aimed pushes** — Force Push, Gust, Gore, Thrash, Shove converted to
  `unit_then_direction` (incl. upgrade-tier effect values and one field-path
  rename in Prophecy T2). `push_damage` gained `aimed`; `push_aimed` gained
  `damage`. New leaf rule: `IsAimShape` — a `[victim, aim-tile]` TargetSet's tile
  is direction metadata, and damage/status leaves now skip it (previously a
  bystander on the aim tile would have been hit).
- **Opening-hand sculpt** — once per combat, turn one, selected unit only: bottom
  up to 2, redraw. Cancel = keep; headless default = keep.

## 4. New cards (all `wip`, DevMode-only)

Appraise (Adept, the teaching scry) · Blueprint Requisition (Tinker construct
tutor — deploy cards now carry the `construct` tag) · Pivotal Moment (Chronomancer
reorder + Foretell on-ramp) · Grimoire Dive (Arcanist seek→charge) · The Wood
Provides (Druid harvest→selection) · Remembrance (Necromancer discard→memorial,
new `exile_discard_for_memorial`) · Contingency Glyph (Enchanter build-vs-detonate
modal) · Elemental Convergence (Elementalist chosen-element modal).

## 5. Schema

New types/params documented in `card.schema.json` same commit (choose_one + options,
seek, foretell, set_aside, aimed, discount, strength, keep, status_duration,
bonus_per_other, ends_turn; targeting dest_range/friendlies_only/constructs_only;
draw_per min 0). All 172 cards validated: **my touched files are clean**, but
**~66 pre-existing schema violations remain across the shipped pool** (druid
`stage`, enchanter `reusable`/aura params, status enums missing `temporal_drag`/
`hasted`/`named`/`delayed`, `requires` missing growth vocab). Same failure class
as the three-vocabulary scry bug — worth its own sweep.

## 6. Known limits / follow-ups

- **NOT COMPILED.** Verified by parser-level checks and API cross-reference only.
  Build in Godot; expect at worst small type-level fixups.
- choose_one + two-step targeting on the same half would show the mode picker
  twice (no card does this today).
- choose_one options share the half's single targeting; Riptide's postpone mode
  therefore got a nearest-enemy fallback in `PostponeEffect` (self-targeted casts
  previously no-opped silently).
- Spell Storm's free casts inherit the storm's TargetSet — per-cast retargeting is
  still future work.
- T4 Gust's "imbue landing tile" may also imbue the aim tile (cosmetic).
- `DefaultPick` is still first-N; grow it before enemy casters get Seek/exile cards.
