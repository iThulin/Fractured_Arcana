# Session log, 2026-10-28: S1, the Sundering rebuilt

**Asked:** "ok i rebuilt and tested the prologue, everything came back clean without any errors. We are good to move onto building". That means S1 from `docs/sundering_long_second_founding_v1.md` (section 2), with every ruling at its default (Z1 to Z16).

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), at HEAD `0d90f42` plus the two error fixes you have not committed yet.
- Every file I changed matched its expected starting version byte for byte before the write.
- Every write had a modification-time guard.
- All sixteen files match by hash afterwards.
- Both em dash greps are empty.

**Status:** built, not compiled, not played. This workspace has no .NET, and the package registries were unreachable today, so there was no stand-in parser either. Your `dotnet build` is the gate.

## What was built

The design doc now has the as-built record (section 12). It covers how a fight runs, the fifteen delegated decisions (D37 to D51) with their reasons, what changed from the design text, the new placeholder copy and what to verify in play. In short:
- **The timer:** five clauses on the objective line, one a round. The fight ends on the last one, never on an empty board.
- **The opening:** dust at the doors and a strike of 6 into your back from the doors. Then the Keepers' phase, with the camera left on the dais. No round passes and no wave comes.
- **The hold:** `Unit.HeldBySentence` keeps the candidate at 1 health, including through a non-damage death (overdraft). The "Being Written" chip shows on the nameplate. The flare and the log line come once a round at most.
- **The volley phase,** after the constructs: the four loyal archmagi, the Examiner and the class, each with its own targeting rule. Each volley is one beat at 2x.
- **Each boundary:** the clause, a counter-volley from the doors that spends one figure (the class, then Bram, Joren, Ondria, Cael, Aurel, skipping the traitor), a break in the hall, then the wave.
- **The floor minimum:** at each turn start, Read-Ahead Keepers come through the doors until three stand.
- **The traitor's line:** a straight white ribbon from the hand at the sphere to the Provost at the lectern. Its words are in the objective line's hover text.
- **The figures:** the shared rig's stand-in, tinted by school. The archmagi stand at their chairs, the traitor at the sphere, the Provost at the lectern, the Examiner at the dais's foot, and the 26 of the class along both walks.
- **The climax:** the candidate is drawn onto the mark, and the spell leaves the hand down its line and stops an arm's length away. The fight is won, and the cast panel follows.

**One change from the ruled text, for you to confirm:** Z15 put the side view "over the south tiers looking north" with the dais at the left. Those two cannot both hold. Looking north puts the dais at the right of the screen. I kept "dais left, doors right" and turned the camera to look south from over the north tiers. That moved two breaks to the south side, where the camera can see them, and canon change 9 is amended to match. The other direction is one vector in two methods if you would rather have it.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Data/Encounters/prologue_fights.json` | `64d81cb` | `66e42cd` |
| `Data/Encounters/sundering_volleys.json` | new | `43896b2` |
| `Scripts/Systems/Combat/Core/CombatManager.AimLines.cs` | `afb54ff` | `02f5c98` |
| `Scripts/Systems/Combat/Core/CombatManager.Objectives.cs` | `5d87ddd` | `40cb13a` |
| `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` | new | `41ab39b` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | `99c94de` | `cd8000e` |
| `Scripts/Systems/Combat/Core/Unit.cs` | `b7dc755` | `c630ef9` |
| `Scripts/Systems/Combat/Presentation/CombatPresenter.cs` | `afcef3d` | `fe5f0ae` |
| `Scripts/Systems/Combat/Presentation/VisualEvent.cs` | `f56f494` | `3a46d5c` |
| `Scripts/Systems/Combat/Terrain/HallSet.Sundering.cs` | new | `5dd7f1b` |
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | `199b425` | `6872bfb` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `a97216c` | `358eb87` |
| `Scripts/Systems/Prologue/SunderingScript.cs` | new | `270c848` |
| `Scripts/UI/CameraController.cs` | `0e07b1d` | `9fdb992` |
| `Scripts/UI/CombatUI.cs` | `ebbd5c1` | `09021c7` |
| `Scripts/UI/StatusCatalog.cs` | `6e73ecd` | `ede9595` |

## Checks run here

- **A C# lexer and structure check** on all fourteen touched C# files: no lexical errors, and no declaration was lost from any existing file.
- **Every `.Member` the new and changed code uses**, traced to a declaration. Of 277 names, 69 could not be placed automatically. Each was checked by hand: Godot and .NET members, single-line enum members (`CombatPhase.Victory`, `Paint.Wood`), and generic fields the checker cannot parse (`OnDied`, `Clauses`, `ThreatTiles`).
- **Every call with no receiver** in the new partial resolves to a CombatManager method or a Godot member it inherits.
- **Both JSON files** parse and re-dump byte for byte, and both are ASCII. Every new string literal is ASCII.
- **The house words:** none of the banned words appears in the new copy. "Discipline" appears only in the canonical clauses. The traitor gets no pronoun.

## Your steps

1. **`dotnet build`.**
2. **Play to the Sundering:** a new save, decline the full skip, skip the duel, then the practical (yielding from the pause menu is quickest), then "Put yourself between them and the Provost."
3. **Watch for these:**
   - the opening out of frame, and the strike in your back
   - the swing to the side view on your first turn
   - each volley as a beat
   - a counter-volley and a break at each boundary
   - the hold at 1 health
   - the climax on the mark, then the cast panel
4. **Tell me how long a round takes to watch.** Pace is the design's first risk, and every number is a starting value (`sundering_volleys.json`, and the fight's script in `prologue_fights.json`).
5. **Commit** these files and the two error fixes.

## Open

- **Your build and one play of the Sundering,** then tuning. Then S2 (the freeze and the walk-out).
- **Confirm or flip** the side view's direction (above, and section 12 of the design doc).
- **Queued:** W5 and W6; Z14's dead-end pass.
- **The copy pass:** Hess's chair line, and the new S1 placeholders ("The Opening", `Round N - The Faculty`, "The Provost reads on", "The Last Clause").
- **Carried over:**
  - T3, T4, H1
  - C6, the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
  - the empty `.claude_tmp` folder on the Mac
