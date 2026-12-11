# Session log 2026-10-03: Almanac view, and reveal cards that revealed nothing

**State:** uncommitted on the Mac and **not compiled**, on top of slice 6, the debug deck library, intent state tags and the Hasten rewording. Cumulative patch since `9d6d1ef`: `Claude outputs/slice6_plus_intentstate_2026-10-03.patch`. Applier: `apply_almanac_glimpse.py`, already run. Cloud mirror and device were checked identical by md5 across all 23 touched files.

## 1. Almanac view (Magos: "no way to tell what spells you have suspended")
- **Labels:**
  - `GameState.ResolvingAbilityName` is pinned by `Resolver.ResolveTop` around the effect loop (and restored).
  - `ScheduleLeafEffect` labels its `AlmanacEntry` with the card's name instead of the effect class name. Previously the label was "DealDamageEffect".
  - `DelayedDamageEffect` (Foregone Conclusion's recurring tile strike, which lives in `ActiveEffects` rather than the Almanac) gained a `Label` and is included in the view.
- **`AlmanacEntry.Hidden`:** the decoy-expiry timer is marked hidden, so it isn't listed as a spell.
- **`CombatManager.AlmanacView.cs`:**
  - Each frame it builds a content signature, and only when that changes does it repaint two surfaces:
    - an **ALMANAC** section in the unit panel (`CombatUI.SetAlmanac`, built once and retexted), one line per entry: "Name: next turn / in N turns at (q, r)" or "on <enemy>"; and for foreseen strikes "Name: D damage N more times at (q, r)";
    - a **tile marker** (`HexTile.SetScheduleMark`, a lazily created Label3D that is only ever retexted or hidden) naming the spell(s) landing there and when.
  - Follows the persistent-node lifetime rule.
- Maturity (§2c) isn't built yet, so it isn't shown.

## 2. Reveal cards (Magos: "the Glimpse spell doesn't work")
- **Root cause:** `peek_intent` (`PeekIntentEffect`) only ever **logged** enemy HP and statuses. It never revealed anything on screen.
- **Affected:** Chronomancer Glimpse, and Adept Survey, Flare and Arcane Sight (T2), all of which say "reveal".
- **Fix:**
  - `PeekIntentEffect` now reveals each enemy's current intent through a new `IntentTime.RevealHook`, which calls `CombatManager.RevealIntent`. The reveal lasts until the enemy plans again.
  - New `range` parameter (0 means every enemy). The intel log stays.
  - Glimpse's base half now uses `range: 6`, as printed.
- **Still owed:**
  - Glimpse's doc rewording to "next two intents" needs intent lookahead (§2d).
  - Glimpse T4's printed "redirect one revealed action" has no implementation, and redirects are retired for the Chronomancer. Fix it with the Chronomancer rewording pass.
