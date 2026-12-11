# Session log 2026-11-03: Standing Orders O3b, the held world

**Asked:** after O3 played clean, "I think we need to put some rails on the dives a player can do. If they just have infinite time or resources a smart player will abuse the mechanic and clear as much as possible before they progress the story" (the O3 report's open decision, finding 1 of `docs/standing_orders_o3_chapter_two_v1.md`).

**Decided** under the standing delegation: D198 to D207. The design, the routes read and the test are in `docs/standing_orders_o3b_held_world_v1.md`.

---

## What happened

- **Design (D198 to D203).** Every route a dive pays through was listed from a read of the expedition code, and the held world was preferred to a dive budget, because a budget can strand the player at the store and a held world cannot.
- **The device changed.** This session is now linked to the Mac. Its checkout carries your commit `00f7cbb` ("Added overworld tutorial chapter 2"), which holds O1b, O2, L3, L4a and O3 blob for blob as written, plus two changes of yours: the csproj's Sdk moved to 4.6.2 (the Windows editor's version; the Mac runs 4.6.1), and `StandingOrders.cs.uid`. `IntervalStore.cs.uid` is not in the commit; Godot makes one on its next scan, so commit it with O3b. The container's mirror now sits on `00f7cbb` too.
- **First pass written** (D198 to D203): five files.
- **The build's read found three more routes** the design read had missed, before anything was played:
  - seeing a settlement on foot makes it a staging point, with 20 reach in its kingdom and a count toward Extend the Guild's Reach;
  - a warding cast near a settlement queues a good deed for its court, and Speak with the Fallen can teach a working for good;
  - a fight lost in the interval costs nothing (D147, D195), but its casts counted toward mastery, so the store was a practice dummy with no end.
- **Second pass written** (D204 to D206) over the first. D207 records why sighting stays free.

---

## Written to the Mac over `00f7cbb` (uncommitted)

| File | Before | After | Pass |
|---|---|---|---|
| `Scripts/Systems/Tutorial/Interval.cs` | 7f2eb81 | b5352bd | 1 |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | 264849e | bc946f8 | 1 (c9c6844), 2 |
| `Scripts/Systems/Overworld/Expedition/FogOfWarManager.cs` | dce4daa | 6f9b146 | 1 |
| `Scripts/Systems/Tutorial/IntervalStore.cs` | d45983b | f69aefd | 1 |
| `Data/Register/barks.json` | 8512e13 | 13c401c | 1 (dde2bd7), 2 |
| `Scripts/Systems/Overworld/Spells/OverworldSpellManager.cs` | 2323bf4 | 7a69d92 | 2 |
| `Scripts/Systems/Combat/Core/CastMasteryTracker.cs` | 63d6da4 | d664ec1 | 2 |

Checks:
- both passes were applied by blob-checked scripts to the staged Mac copies, and the results compared identical with the scratch results;
- every result was hash-verified on the Mac; both em dash greps are empty there (with a positive control), the files are LF, and git left no locks;
- the C# lexer passes on all five C# results, and `barks.json` parses;
- added lines are ASCII, with no banned words.

Not checked: a compile (there is no .NET SDK here). The calls the new code makes were read in the tree first: `Interval.Walking` and `ErrandAt`, `Facets.BlightSiteAt`, `WorldData.ShardZoneAt`, `RegisterManager.Fire`, `LogRun`, `ShowInfo`, `FogOfWarManager.FogAt`, `OverworldHex.FogState` and `POIType`, `PlayerSession.IsOnExpedition`, and the faction manager's methods, which all tolerate a manager that was never initialized.

---

## Rulings

- D198. The held world: only the errand's places can be worked while the interval walks.
- D199. Nothing roams: no patrols and no caravan.
- D200. A dive pays nothing on its own: no run-start gold, Finder's Fee or homecoming loyalty.
- D201. Only the errand lures: its beacon only; no secondary lures or Scrying Chambers' sites.
- D202. The rule is explained once: `interval.held`.
- D203. Rejected: a budget or larder, rewards-off alone, and letting days pass.
- D204. No staging in the interval.
- D205. A cast pays nothing either: no witnessed deed, no teaching from the dead.
- D206. Only a won fight teaches: casts held back, recorded on a win, dropped on a loss.
- D207. Sighting stays free; if it is abused, the answer is a leash, not a budget.

Next free number: D208.

---

## Next

1. Build and play O3b on the Mac (the test is section 4 of the doc), then commit it with `IntervalStore.cs.uid`.
2. L4b: the city and companion lead sources, F1's false rumors, the in-window ring.
3. O4.
