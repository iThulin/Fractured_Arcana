# Negotiation v3.2 addendum — Sweeps: cards act on a category, never a slip

**Date:** 2026-09-19. **Status:** RULED and BUILT on the working tree (uncommitted, unbuilt — Godot is the gate). Amends `docs/negotiation_parley_deck_spec_v1.md` (v3.1); everything not named here is unchanged.

## The ruling
Magos, after the v3.1 build: "I like the cards but … one of the reasons the multiple targets didn't work is the player could only ever interact on one card at a time. What if the cards we play affect an archetype of reward the enemy holds — bribe affects all (or a random portion of) the economic rewards." Rulings taken: **keep** the drawn hand, their face-down cards, tells-not-numbers, and tone; **sweeps** — school cards touch *all* of a category, universal cards a random *some*; **four categories**: Coin / Access / Standing / Lore.

## Why this is better than v3.1's slip targets (and what it costs)
A one-slip card on an eight-slip table is a small lever with a click tax. A category sweep scales with the table, needs no targeting mode at all (the player never clicks a slip to aim a card), and finally makes a card *visibly change the board* — three coin slips shiver and re-seal at once. Cost: it is coarser. The v3 puzzle "find the one slip cheap to them and dear to you" gets shorter when a Read turns over a whole category. The decision moves to *which category to push this turn, with this hand*. Universal cards reaching only *some* of a category keeps a little uncertainty on the common plays.

## Categories
| Category | ClauseKinds | What it is about |
|---|---|---|
| **Coin** | gold, goods | money and stores |
| **Access** | service, passage | roads, escorts, anchors, patrols |
| **Standing** | honor, favor, obligation | reputation, debts, promises |
| **Lore** | lore, spell | charts, sites, tuition |

Every slip is in exactly one. The slip's kind line now shows the category word ("coin · +45 gold") so the table reads in the cards' vocabulary.

## Card fields (replacing `target`)
- `category`: `coin` / `access` / `standing` / `lore` / **`auto`** (the category with the most slips the card could touch right now — ties by table order) / `none` (table-wide effects: Warm, Force, Purse, Display, Hold, Flip, Bundle, Bluff, Draw, Recall, ReadTop).
- `reach`: `all` or `some` (a random `SweepSomeCount = 2`). Universal sweeps are `some`; school sweeps are `all`.

## Effects that sweep
- **Read** — every touched slip's valuation becomes a band, on both sides; a touched slip's open condition comes along.
- **Argue** — every touched slip of *theirs* drops by max(card amount, archetype strength) and is marked argued; **any condition on a touched slip comes off** (the v3.1 "strike a rider" branch is folded in).
- **Sweeten** — every touched slip of *yours* is worth +amount more to them (cap 5).

## Bundle, re-cut
`Bundle` no longer names two slips. It arms the next Ask to take **everything they hold in that slip's category** (up to `BundleMaxSlips = 3`), judged as one ask on the summed valuation with one reaction and at most one counter. The button reads "Ask for all coin"; the companions light up when the slip is selected. The counter modal lists the extras.

## What left
The targeting mode, "pick a slip" on card faces, the two-click Bundle, `ParleyTarget`, `CounterProposal.Second/Rider2` (now `Extras/ExtraRiders`).

## Files
`ParleyDeck.cs` (`ClauseCategory`, `ParleyCategory`, `ParleyReach`, `ClauseCategories`, `ParleyCard.Category/Reach/Sweeps/SweepWord`), `NegotiationState.cs` (`ResolveCategory`, `SweepCandidates`, `PickSweep`, `BundleCompanions`, `PlayCard(card)`, `Ask(c, extras)`, sweep effect bodies, `PredictAsk` bundle-aware), `NegotiationManager.cs` (no targeting; category tag on slips; bundle button/companions; sweep FX wash), `NegotiationTuning.cs` (`SweepSomeCount`, `BundleMaxSlips`), `Data/Negotiations/parley_cards.json` v2 (category/reach on all 39; "Two for One" → "All of a Kind"), `tools/verify_negotiations.py`.

## Acceptance (extends v3.1 §9)
26. A sweep never touches a slip outside its resolved category; `some` touches exactly min(2, candidates); `all` touches every candidate.
27. `auto` picks the category with the most eligible slips for that effect at that moment (Read: unrevealed open; Argue: theirs open un-argued; Sweeten: yours open below 5).
28. Bundle-ask: agree/refuse applies to every slip in the group; a counter lists the group and agreeing takes all of it plus the demand.
29. No card play ever requires a slip click (UI walk: `OnCardClicked` → `PlayCard` with no second interaction).
