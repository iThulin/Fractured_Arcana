# Session log 2026-11-03: Standing Orders O3c, out of order

**Asked:** after playing O3b, "the 'not yet...' tag works but it feels hollow as a boundary. I feel like we need to inject more of a narrative reason for not allowing the player to do these actions."

**Decided** under the standing delegation: D208 to D211. The fiction, every line, the payoff and the test are in `docs/standing_orders_o3c_out_of_order_v1.md`.

---

## What happened

- **Read for the reason** in the canon sheet (time as a text, the Long Second, the bastion's legibility, the Fast's reading ahead), the first-reading design (the interval, the statutes, the standing orders), the Register's established voice in `barks.json`, and the arc's panels in `prologue.json`.
- **Settled on the house's procedure, with persistence as the stake.** Until the guild first sits (the founding, at the first new moon), the only business in order is founding it, and the Register will not risk the founding. It is canon-native (the statutes, U13's standing orders and sessional business), it explains every O3b rail, and it pays off at the founding.
- **Rejected:** a world held still or empty (it contradicts the running world, and stillness belongs to the Long Second), danger (the party is legible outside the bastion anyway), and reading ahead alone (a theme, not a boundary; it stays as one line).
- **Written** in two passes: the lines and the hooks, then the story place's line moved to "The Register does not... read ahead."

---

## Written to the Mac over O3b (uncommitted)

| File | Before | After |
|---|---|---|
| `Scripts/Systems/Tutorial/Interval.cs` | b5352bd | 4b76f84 (1195423 between passes) |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | bc946f8 | 7654387 |
| `Data/Register/barks.json` | 13c401c | acc386f |
| `Data/Encounters/prologue.json` | 46b26b0 | 6d9bddc |

With O3b's four other files, eight files are modified over `00f7cbb`.

Checks:
- applied by a blob-checked script to the staged Mac copies, identical with the scratch results;
- every result hash-verified on the Mac; both em dash greps empty there; LF only; no git locks; both JSON files parse;
- the C# lexer passes on both C# results;
- added lines are ASCII, with no banned words ("jail", not "gaol").

**A delivery fault, caught by the check:** the second pass's file was first sent from an output path that had already carried the first pass's file, and the device received the earlier bytes. It was sent again from a new path, and verified. From now on, each write uses a fresh output path.

---

## Rulings

- D208. Why the world is held: until the guild first sits, the only business in order is founding it, and the Register will not risk the founding. The running world runs; the guild waits.
- D209. Where it is said: the statutes, the tooltip, the stride's halt, a line per kind of place on arrival, the renamed explanation (`interval.out_of_order`), and the rout's banner.
- D210. The payoff, for O6: the house sits, and its order of business is long. No new state.
- D211. Rejected: a still or empty world, danger, reading ahead alone, and the bare "Not yet".

Next free number: D212.

---

## Next

1. Build and play O3b with O3c on the Mac (the test is section 6 of the doc), then commit both, with `IntervalStore.cs.uid` when Godot makes it.
2. L4b, then O4.
