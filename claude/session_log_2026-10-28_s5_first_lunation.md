# Session log, 2026-10-28: the debug unlock, and S5, the first lunation

**Asked:** "Everythi9ng seems to work and the hall reloads teh fight state upon reentering the hall. Can we add a dubugger option to unlock all of the classes so i can test them in the prologue sections? We are free to move onto S5 once these changes are in."

**Read as:** two pieces. Every choice was delegated, and the design doc records them with their reasons: section 17 (D111 to D114) and section 18 (D115 to D127).
1. **The debug unlock:** a new guild sits its stated intention's practical in the prologue, and so carries that school's folio into the Sundering.
2. **S5, the first lunation** (section 7, ruled at its defaults as Z11).

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), over your commit `d600370` and the uncommitted S4.
- Every file matched its expected starting version before each write, and every write over an existing file had a modification-time guard.
- All files match by hash afterwards (the tables below).
- Both em dash greps are empty.

**Status:** written, to be played.

## What was built

- **The debug unlock** (section 17):
  - Debug Mode's new **PROLOGUE** section has **Unlock All Classes**, for the next guild you found.
  - The founding screen then shows every school without its lock, and the school you state as your intention is the practical you sit in the prologue. The Sundering deals that practical's folio.
  - The guild still founds as an Adept, and the trial is still the Adept duel (D111).
- **S5, the first lunation** (section 18):
  - **A guided quest of ten steps:** the ledger, the forces, the Armory, the cards, the world, a sortie, a won fight, the way home, the new moon and the quest log. It is walked by any guild founded in the story, your current one included.
  - **The top bar's Next line** names the first step not yet done, and clicking it goes there.
  - **Sixteen new explanations:** seven for the steps, nine for verbs met for the first time.
  - **The help card and the hint line** are rewritten to the hub as it is now.
  - **A skip at the founding** for a guild founded after the first lunation was finished on this computer.
  - **A debug button,** Walk First Lunation Again, for this guild.
- **Found while building:** section 7's first step, "Take a charter", cannot be done in a first lunation. A charter needs a building at its third tier, and a new guild has none. Step 1 is the Grand Hall's ledger instead, and the charter is explained when a building first reaches its doctrine tier (D115).

## Written to Windows

**The debug unlock:**

| File | Before | After |
|---|---|---|
| `Scripts/Data/SaveState/PlayerSession.cs` | `a6e0f74` | `7f31d87` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `902fa94` | `fc02986` |
| `Scripts/UI/NewGameScreen.cs` | `689872d` | `1548dd3` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `7473ccb` | `fb5f03b` |

**S5** (over the debug unlock):

| File | Before | After |
|---|---|---|
| `Data/Quests/first_lunation.json` | new | `f05cae4` |
| `Data/Register/barks.json` | `e2fb9da` | `d13b511` |
| `Scripts/Data/FeatureBuilders/QuestLogView.cs` | `1d85baa` | `b2efdf8` |
| `Scripts/Data/FeatureBuilders/QuestTracker.cs` | `151eb8c` | `6b33400` |
| `Scripts/Systems/Campus/CampusArmoryPanel.cs` | `9abeb5f` | `0fdb77d` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `fc02986` | `f05797a` |
| `Scripts/Systems/Campus/CampusScreen.cs` | `2916654` | `2b43113` |
| `Scripts/Systems/Campus/CharterSection.cs` | `f7ca49c` | `4d01f90` |
| `Scripts/Systems/HudManager.cs` | `7b3db93` | `b9400f2` |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `1b67a72` | `183d795` |
| `Scripts/Systems/Prologue/FoundingStage.cs` | `ceaf03a` | `44a16a9` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `fb5f03b` | `1d0e0d5` |
| `Scripts/Systems/QuestLogScreen.cs` | `8e735ab` | `3d6844b` |
| `Scripts/Systems/Strategic/HomeBuildingPanelHost.cs` | `98ecc44` | `f929d3c` |
| `Scripts/Systems/Strategic/StrategicView.Tutorial.cs` | new | `8f19e91` |
| `Scripts/Systems/Strategic/StrategicView.cs` | `ec34e41` | `9811194` |
| `Scripts/Systems/Tutorial/FirstLunation.cs` | new | `92d85f5` |
| `Scripts/UI/DeckEditorUi.cs` | `ad9186c` | `03daaac` |
| `Scripts/UI/ForcesScreen.cs` | `6b92504` | `42f9110` |

## Checks run here

- **A C# lexer and structure check** on every touched C# file: no lexical errors, nothing lost.
- **Every `.Member` the new code uses** traced to a declaration. The ones placed by hand are Godot and .NET members, plus the project's own fields and methods, each found by name.
- **Every call with no receiver** resolves (a local function the tool cannot see, `Probe`, was read by hand).
- **The calls into the rest of the game** read against their declarations, for every step's tick and every place the Next line goes.
- **JSON:** `first_lunation.json` and `barks.json` are canonical and ASCII. The new text passes the house words, and both em dash greps are empty.
- **New checks in the game:** `[First Lunation Assert]` runs once on the way into the hub, and the prologue's assert runs the same checks plus the debug unlock's. Both test the rules on throwaway saves that are never written.

## Your steps

1. **`dotnet build`.**
2. **Start the game** and look for `[First Lunation Assert] PASS` when the hub loads.
3. **Load your current guild.** The Next line should appear in the top bar. Walk the steps by clicking it (section 18.6), and watch for each explanation once and the `[FirstLunation] Step N of 10 done` lines.
4. **For the classes:** in the Guild panel turn on Debug Mode, then PROLOGUE, Unlock All Classes, and found a new guild with another school as your intention.
5. **Send** the Godot output.
6. **Commit** S4 (fourteen files and the two `.uid` files), the debug unlock (four files) and S5 (nineteen files), and Godot's `.uid` files for `FirstLunation.cs` and `StrategicView.Tutorial.cs`. All of it is uncommitted now.

## Open

- **Your build and one play,** then tuning: the Next line's place and look, and the steps' order.
- **Rulings you may want to make** (section 18.8): Y1, a way to set the Next line aside part way; Y2, step 2's words once A1 lands; Y3, the charter as a step again later.
- **The copy pass** now also has the debug unlock's line, and S5's quest, sixteen explanations, the help card, the hint line, the skip and the notices.
- **Queued:** S6 (inside C6); W5 and W6; Z14's dead-end pass.
- **Carried over:** T3, T4, H1; C6, the Remembrancer's Hall anchoring, A1, RevealPois; the `TerrainNoiseAmplitude` cleanup; the empty `.claude_tmp` folder on the Mac.
