# Session log, 2026-10-28: S3, the hall seen again

**Asked:** "Other than that we are good to go to S3", after S2b's list. S3 is section 5 of `docs/sundering_long_second_founding_v1.md`: "Any time you return to the hall the exact fight scene that was playing out at the moment of ending the fight should be visible until the final fight."

**Read as:** the stage from section 5, built after S2b and written to your checkout after it, so S2b can be played on its own first. Every choice was delegated; the design doc's section 15 records them (D80 to D94) with their reasons.

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), over your commit `6222799` (S2), with a clean working tree. S2b and S3 went in together, in one pass, once the link to your computer was back (the morning of 2026-10-28, your time).
- Every file matched its expected starting version before the write, and every write over an existing file had a modification-time guard.
- All sixteen files match by hash afterwards (the table below).
- Both em dash greps are empty.

**Status:** written, and played clean (your log, sent 2026-10-28, 11:05). See "Played" below.

## What was built

- **The way in:** while the Long Second holds, the Ceremony Hall's click, in the city or on the campus screen, goes into the hall behind the curtain ("The Ceremony Hall", "The Long Second holds.").
- **The hall as it stopped:** the fight's own hall, built by the fight's code, with every break and breach, the archmagi at their chairs (the spent ones on one knee), the traitor at the sphere, the Provost at the lectern, the Examiner, the class, the six shards (warm where you have brought a fragment home), the folio, the Register gone, and the spell stopped short of your empty mark.
- **The floor from your save:** every Keeper and summon on its tile, turned the way it was going, in the fight's colors, and the marked tiles.
- **Seven strays held in the air**, the same seven on every visit, and **the Provost's last clause** in her bubble, whole and still.
- **The camera** at the climax's framing, then free to turn and zoom.
- **Then everything stops,** and the hall's own panel shows over it, applied as the city's are. "Leave the hall" goes back to the city.
- **Shared with the fight and the city:** the cast's staging moved onto the hall (`HallSet.StageSundering`), and the city's narrative applier into `NarrativeOutcome`.

## Written to Windows

S2b's and S3's files, at their final versions (where both slices touched a file, S3's version includes S2b's changes).

| File | Before | After |
|---|---|---|
| `Data/Encounters/prologue_fights.json` | `66e42cd` | `2bc0924` |
| `Data/Encounters/sundering_volleys.json` | `691e822` | `96fed4f` |
| `Scenes/Prologue/HallStage.tscn` | new | `b93fc10` |
| `Scripts/Systems/Campus/CampusScreen.cs` | `286929e` | `2ffa81f` |
| `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` | `e6d8790` | `01bcd72` |
| `Scripts/Systems/Combat/Presentation/CombatPresenter.cs` | `fe5f0ae` | `da71941` |
| `Scripts/Systems/Combat/Presentation/VisualEvent.cs` | `3a46d5c` | `98ab1b7` |
| `Scripts/Systems/Combat/Terrain/HallSet.Sundering.cs` | `86fe8f3` | `f96d79f` |
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | `de54f68` | `117a89d` |
| `Scripts/Systems/Prologue/HallStage.cs` | new | `6bc59bf` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `c83b7ae` | `262d794` |
| `Scripts/Systems/Prologue/SunderingScript.cs` | `1d64b51` | `d52e1c3` |
| `Scripts/Systems/Strategic/NarrativeOutcome.cs` | new | `d83300a` |
| `Scripts/Systems/Strategic/StrategicView.cs` | `ab142e7` | `e6594a5` |
| `Scripts/UI/CameraController.cs` | `9fdb992` | `e0e3be2` |
| `Scripts/UI/SpeechBubble.cs` | new | `5f2ef2d` |

## Checks run here

- **A C# lexer and structure check** on every touched C# file: no lexical errors. The declarations it reports gone from `CombatManager.Sundering.cs` moved to `HallSet.Sundering.cs` on purpose.
- **Every `.Member` the new code uses** traced to a declaration: 271 names, 84 placed by hand (Godot and .NET members, single-line enum members).
- **Every call the stage makes outside its own file** read against its declaration for its parameters and types, since nothing here compiles C#.
- **Every call with no receiver** in the new files resolves (the one left is `new Random`, which is `System.Random`).
- **A runtime review of the stage**, which changed six things before it was done:
  - The figures now stand before the floor is laid. Placing a unit runs its tile's entry reactions, so fire would have seared a Keeper and a glyph under one would have fired.
  - The last fight's conduit links are cleared first. Their units are gone but the links stay listed, so one would have zapped a figure set down on its old line.
  - The ground's element field is cleared before the floor, so only the tableau's marks show (see "Found on the way").
  - A frozen unit's health bar is stopped, not freed (the unit keeps its reference).
  - Figures take the fight's colors, scenes and names: a registry unit in its definition's color, wildlife from the player's unit scene, a pillar or a boulder in stone, a spirit in the fight's cool ghost look, a summon named "Boar", not "boar".
  - The panel's delay waits out a pause, and a companion arc's step toasts as in the city.
- **JSON:** `sundering_volleys.json` round-trips byte for byte and is ASCII. All new text is ASCII and passes the house words, and both em dash greps are empty.

## Found on the way

- **Element marks on the ground carry from one scene into the next.** `ImbuementField.Clear()` says to call it when leaving combat, but nothing calls it. So a fight's scorch, snow, wet or wither stamps stay in the ground's texture at their world positions, and show on the ground of the next fight wherever its tiles sit over them. The stage clears it for itself. For every fight, the fix is one line in `CombatManager` (clear it as a fight starts, beside `ConduitLinkSystem.Clear()`). That line is not made: it is outside S3, and it is yours to rule on.

## Your steps

1. **`dotnet build`.**
2. **Start the game** and look for `[Prologue Assert] PASS` when the hall screen loads.
3. **Play the Sundering** (S2b; the design doc's section 14, "Verify in play"), walk out to the city, and click the Ceremony Hall (S3; section 15, "Verify in play").
4. **Send** the `[Sundering] Timing:` line and the two `[HallStage]` lines from the Godot output.
5. **Commit** S2b and S3: the sixteen files above, and Godot's `.uid` files for `SpeechBubble.cs`, `HallStage.cs` and `NarrativeOutcome.cs`.

## Open

- **S4** (the founding) is next.
- **Your ruling:** the ground's element marks that carry between scenes ("Found on the way"), a one-line fix in `CombatManager`.
- **The copy pass** now also has S3's placeholders: the way in, the line at the top, and the way out.
- **Queued:** S5 and S6; W5 and W6; Z14's dead-end pass.
- **Carried over:** T3, T4, H1; C6, the Remembrancer's Hall anchoring, A1, RevealPois; the `TerrainNoiseAmplitude` cleanup; the empty `.claude_tmp` folder on the Mac.

## Played (your log, sent 2026-10-28, 11:05)

- **Clean:** no errors and no warnings.
- **The way in:** from the city, behind the curtain ("The Ceremony Hall").
- **The hall as it stopped:**
  - all ten pieces lay broken: the doors, the bench block, both south windows, the lamp-stand, the west window and the four breaches;
  - the sphere was set down in its six shards;
  - `[HallStage] The hall, as it stopped: 10 figure(s) on the floor, 14 marked tile(s), spent [class, engineer, joren, conductor].` These are the ten Keepers and fourteen tiles the fight saved.
- **The panel:** `chronicle_ceremony_hall` over the hall, answered and saved. Then Leave, back to the city behind your guild's name.
- **Not yet in a log:**
  - the campus screen's way in, and a second visit (the same hall and the same strays), both of which run the same code as the first;
  - a warm shard, since no fragment is placed yet in this save.
