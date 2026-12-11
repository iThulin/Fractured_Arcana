# Session log — 2026-09-19 (later) — v3.2 sweeps; Shuffle delegate fix

Same tree, same gate. Two things this session.

## 1. Build error CS1593 (Func<int> takes no argument)
`ParleyDeckBuilder.Shuffle` declared `Func<int> rollBelow` and called it with a bound. Fixed to `Func<int, int>`. **The first fix did not reach the disk** — `device_commit_files` wrote a stale copy (same size/mtime as before, old signature). Patched in place with `sed` on the live file and verified by md5 on every commit since. Ways-of-working note: **after a commit, checksum the live file**; the bridge can write an older staged copy without reporting it.

## 2. v3.2 — cards act on a category, not a slip
Ruled from Magos's note that single-slip targeting was the weak part of v3.1. Kept: hand, their cards, tells, tone. Changed: Read / Argue / Sweeten sweep a **category** (Coin / Access / Standing / Lore) — school cards all of it, universal cards a random 2; `auto` picks the busiest category; Bundle becomes "ask for all {category}" (≤ 3 slips, one reaction); Argue strikes conditions on what it touches; no targeting mode exists anywhere. Spec: `docs/negotiation_parley_deck_addendum_v3_2_sweeps.md`. Validator 0/0 (2 warnings unchanged). Card file at v2 with `category` + `reach` on all 39 cards.

## Risks
Same list as the v3.1 log plus: `_state.ResolveCategory(card) is ClauseCategory rc` (pattern on a nullable enum — fine in C# 8+); `Emit(kind, band, string[])` passing an array to the params overload (fine).

## Next
Build → six-archetype pass. Watch two things: whether `some` on universal cards reads as luck or as noise, and whether Auto categories ever surprise the player (the card face shows the resolved category before you click, so it shouldn't).
