# Session log 2026-10-03: intent state on the nameplate, and Hasten reworded

## Intent state tags (Magos: "the only visual way to tell is the combat log")
**Why it was invisible:**
- Nameplates v2 adopt each enemy's intent `Label3D` and hide it (`Layers = 0`).
- The plate draws its own intent pill from structured data, and treats everything after the first line of the label as marker tokens for the tooltip.
- So slice 6's "DEFERRED" / "SPENT" lines, and slice 5's "FORMS STEAM" line, only ever surfaced as raw tokens in the tooltip.

**Fix** (applied on top of the uncommitted slice 6 and debug-deck work; **not compiled**):
- `EnemyIntent.PredictedReaction`, kept current by `UpdateIntentDisplay`. The words were removed from the label body, which is back to glyph, value and markers.
- `NameplateData.IntentTiming` and `IntentReaction`, filled by `HealthBarRoot` and included in `Signature()`, so state changes repaint.
- **Pill drawing** (`UnitNameplate.Intent.cs`):
  - **Deferred:** a 2 px border in the temporal colour (`ElementColors.Get("temporal")`), plus a clock icon and a "DEFERRED" tag.
  - **Spent:** the pill fades, the value is struck through, and a "SPENT" tag is added.
  - **Predicted reaction:** a tag with the reaction name in its reaction colour (for example "STEAM").
  - All three have tooltip sentences.
- Fixed in passing: the postponed hourglass now advances the draw cursor, so tags after it don't overlap it.
- Applier: `apply_intentstate.py`, already run.

## Hasten: text now matches the effect (RULED 2026-10-03, Magos: "the reword is probably good enough")
**Finding:** the printed text ("A spell you cast this turn resolves immediately, skipping the stack") never matched the effect.
- `fast_forward` fires the caster's soonest **scheduled (Almanac)** entry now and spends 1 Foresight.
- The player's own casts never open a priority window, so responding to your own spell isn't possible either. Enemies don't respond to player spells, so a literal stack-skip has no payoff.

**`FastForwardEffect`:**
- Now takes `count` (soonest first; 99 means all) and `foresight_cost` (default 1, spent only when something fired). The JSON keys have the same names.
- Entries are removed before they resolve, so a re-scheduling entry can't loop.

**Hasten & Hinder, top:**

| Tier | Name | Text |
|---|---|---|
| Base | | "Your soonest scheduled spell resolves now. Spend 1 Foresight." |
| T1 | Hasten+ | free |
| T2 | Snap Cast | free, and your next spell costs 1 less |
| T3 | Time Compression | two soonest, +1 Foresight |
| T4 | Outside Time | every scheduled spell, +1 Foresight |

The old T3 and T4 rungs changed only text, so they claimed effects they didn't have. T4's "cast anything at Reflex speed" had no implementation.

**Sands of Time, top rungs that use `fast_forward`:**

| Tier | Name | Text |
|---|---|---|
| T2 | Quicksilver | soonest, free, +1 Foresight. Previously "+1" while also spending 1, which netted zero. |
| T3 | Time Skip | two soonest, +1. Previously a text-only rung. |
| T4 | Seize the Moment | every scheduled spell, +2. The Echo was removed: copying a spell now isn't a Chronomancer verb (`class_identity_chronomancer_v1` §1). |

**Patch,** cumulative since `9d6d1ef` (slice 6, debug deck library, intent state, Hasten): `Claude outputs/slice6_plus_intentstate_2026-10-03.patch`. Applier: `apply_hasten.py`, already run. The cloud mirror and device were checked identical by md5.
