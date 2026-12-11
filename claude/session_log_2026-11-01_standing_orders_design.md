# Session log, 2026-11-01: Standing Orders, the first reading's arc (design)

**Asked:** a structured tutorial arc straight after the prologue, played only in the first cycle. It should carry the player from the assault through waking the walking castle, piloting it on limited resources, companions, martials and the overworld map, to a brief overland expedition that ends with taking over the guild at the campus. The takeover should be tied to the persistence mechanic and its explainer, so every later reading starts at the campus with the unlock system active, perhaps through missions that mirror a shard quest line and wake the campus facilities.

**Delivered:** `docs/standing_orders_first_reading_v1.md`. Design only; nothing built, nothing written to either machine.

## The shape, in brief

- **Where it sits:** the interval, the weeks between the Sundering and the first new moon. Each reading begins at that new moon (R6), so the interval is lived once, before every reading. The calendar is held at lunation 1, day 0: no order costs days, and the world takes no turn.
- **The geography:** a door hangs in a doorway the guild holds. Until it is set at the Academy's field house at {home}, the campus is shut, and "find the campus" means getting there.
- **Five chapters:**
  1. The Last Fire: a light from the Grand Hall's hearth lights the bastion; Brannoc waits on its step.
  2. The First Heading: a low furnace, the first march, the store, the first fight.
  3. A Quorum: the city, News of the Fall, the hiring hall, Wren Holloway.
  4. The Seat: the overland march, the road patrol, the Keeper picket, "Set the door."
  5. The Founding: S4's scene moved here, with members present, the standing orders, and the first new moon.
- **The explainer:** five standing orders, each earned by a chapter and each naming a real piece of the permanent layer:
  - the fire (the castle);
  - the roll (names);
  - the seat (the campus);
  - the conferral (declarations, mastery, the Regalia);
  - the minutes (lore, quests, fragments).

  Every new reading opens by reciting them.
- **The shard mirror:** chapter IV is a fragment arc in small (rumor, seek, trial, recover, placed). Relight the Refectory is folded in.
- **It replaces S5's First Lunation quest** and reuses its Next line, its counters and its explanations.

## How it was researched

- **Project docs** read here: the Sundering and founding design (S4, S5), the canon sheet, the prologue script, the main story outline, chronicle part one (I-10, I-11), the knowledge ladder spec and gap note, and the persistence model.
- **Two research agents** had no Projects tool. They worked from the repo clone's older docs and from code, and their reports were checked against code before use.
- **Code facts** were read from GitHub `main` at `fb7e96e`, your Windows HEAD as of SD3. The Windows machine was not connected.
- **Checked in code:**
  - the helmsman seeded every reading (`EnsureStartingDriver`), and Brannoc's and Wren's arc stages;
  - mastery: 4 per arc stage, declarable at 8;
  - the march: 1 fuel a tile, a 4-day camp, charting within 2;
  - the tank: 40, plus 5 for the Adept chassis;
  - `CastleModules` sits outside the timeline;
  - the five foundational buildings, the hiring hall's authored guarantee, and the school companions' unlock conditions.

## Found while reading (read, not run)

1. **Later readings start with no gold and no materials.** Nothing seeds them after the founding (U18).
2. **Z14** (the next reading's dead end) is still not in code (U19).
3. **`cycle.first_unmaking`'s note** says "fragments start fresh", which reads as if collected fragments were lost (U14).
4. **The school picker** says "Kassian weaves the world anew. Choose the school of this cycle.", which breaks canon twice (U14).
5. **Six of the eight school companions** start unavailable behind designed unlocks. That is why the quorum's caster is Wren, not your intention's companion: the latter would make the stated intention grant something, which R7b forbids (U8).
6. **An agent read a stale doc.** It said a march costs 2 fuel a tile; the code says 1. The design uses the code's figure.

## Rulings

U1 to U19 were all accepted at their defaults (your message of 2026-10-31, 20:56). The doc's status and section 12 say so.

## Written to Windows (2026-10-31, 23:30 your time)

Over your commit `766c548` ("Exploration beacons", which carries SD1 to SD3 and exploration slice 1), on a clean tree. One script checked every live file's blob and that the new files were absent, applied every edit in memory with each anchor exactly once, then wrote. A second run refuses. Both em dash greps are empty, and no git lock files were left.

| File | Before | After |
|---|---|---|
| `Scripts/Data/SaveState/SaveManager.cs` | `4b2e5e9` | `0b6204c` |
| `Scripts/Systems/Campus/CampusScreen.cs` | `2b43113` | `b7af2cd` |
| `Scripts/Systems/Campus/CampusExpeditionPanel.cs` | `6413d90` | `9cb860c` |
| `Scripts/Systems/Overworld/WorldGen/WorldData.cs` | `3657284` | `7537704` |
| `Scripts/Data/SaveState/CycleState.cs` | `69e3e64` | `6e3791c` |
| `Scripts/Systems/Campaign/CycleInitializer.cs` | `dd4ab9d` | `047d388` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `973d72d` | `c04f809` |
| `Scripts/Data/SaveState/Lead.cs` | new | `4882693` |
| `Scripts/Systems/Strategic/LeadService.cs` | new | `6ff497b` |
| `Scripts/Systems/Verification/LeadsSaveAssert.cs` | new | `e8ce74d` |

**Then the Mac too** (2026-11-02, 00:05 your time; `mac-lan`, `~/Development/Fractured_Arcana`, clean at `766c548`): the same script, the same ten results, by hash. Both em dash greps are empty and no git locks were left. The Windows copy is still uncommitted; `git stash -u` there sets it aside if you only want the Mac's.

**Your steps:**
1. `dotnet build`.
2. Guild panel, Debug Mode, VERIFICATION, **Assert Round-Trips**: the log should end the new block with "RESULT: ALL PASSED. Leads and Known round-trip clean."
3. End a reading (Let It Unmake, or the Conjunction). The campus that follows should show **Begin the Next Reading** in its title bar. Press it: the picker reads "A New Reading" and has **Not Yet**, which steps back to the Guild panel. Take up a discipline: the new reading's top bar should show 200 gold plus your scenario's adjustment, and 150 materials.
4. Commit the ten files, and the three `.uid` files Godot makes for the new scripts.

## As prepared (kept for the record)

**Pass 1: Z14 and the purse (U18).** Exact-once edits, lexed clean, both em dash greps empty:
- `SaveManager.cs` (base `4b2e5e9`, SD3's): `FoundingGold = 200` and `FoundingPurse(scenario)` beside `FoundingMaterials`; `NewGame` uses the constant; `BeginNewCycle`'s new cycle opens with `Gold = FoundingPurse(...)` and `BuildMaterials = FoundingMaterials`. Result `0b6204c`.
- `CampusScreen.cs` (base `2b43113`, BOM kept): an ended reading's standalone campus gets **Begin the Next Reading** in its title bar, which runs the Expedition panel's picker. Result `b7af2cd`.
- `CampusExpeditionPanel.cs` (base `6413d90`): a public `BeginNextReading()`; the picker gets **Not Yet**; its title reads "A New Reading" and its body "The sky re-reads the world. Take up one of your declared disciplines for this reading...". Result `9cb860c`.

**Pass 2: the knowledge ladder's L1** (spec section 3; needs none of the ladder's open rulings):
- New, Claude's: `Scripts/Data/SaveState/Lead.cs`, `Scripts/Systems/Strategic/LeadService.cs` (`Prune`, `Active`), `Scripts/Systems/Verification/LeadsSaveAssert.cs` (the spec's three cases plus legacy defaults).
- Edits: `WorldData.cs` (`WorldPoi.Known`, base `3657284`), `CycleState.cs` (`Leads`, base `69e3e64`), `CycleInitializer.cs` (prune on every open, base `dd4ab9d`), `CampusGuildPanel.cs` (the Assert Round-Trips button runs the new assert; its live version is unknown since slice 1, so it is staged and patched there).

**To write them:** link this chat to the Windows machine, check every base hash on the device, then write with modification-time guards, re-hash, and run both em dash greps.

## Delegated decisions

- **D128.** The picker's two canon breaks are fixed with Z14, because Z14 makes the picker the next reading's way in. The standing-orders wording follows in O6 (U14).
- **D129.** Z14 keeps the Guild panel in view and puts the way on in the title bar, rather than opening the Expedition panel. The picker's lock tooltip says to declare first, and the Disciplines section is on the Guild panel; the picker gets a Not Yet to step back to it.
- **D130.** L1 resolves a lead where leads are read and on every open (`LeadService.Prune`, called from `CycleInitializer.EnsureSaveSeeded`), never at the reveal sites, which keep working untouched (spec section 2).
- **D131.** The ladder's C1 (camp radius 8) and R1 (one city rumor a lunation) are taken at the spec's recommended values when L2 and L4 are built, unless overruled. W1, K1, S1 and F1 wait.

## Open

- **Your rulings** on U1 to U19.
- **Carried over:** play SD3 and commit SD1 to SD3; J4 and J6; SD4 and SD5; Y1 (Y2 and Y3 are answered by U15); S6, W5, W6, Z14; the copy pass; T3, T4, H1; C6, A1, RevealPois; the `TerrainNoiseAmplitude` cleanup; the empty `.claude_tmp` folder on the Mac.

## Build fix on the Mac (2026-11-02, 00:20 your time)

Your first `dotnet build` on the Mac failed with one error, in SD3's code, not this session's: CS1503 at `StageDirection.cs(500,28)`, "cannot convert from 'Godot.Node' to 'Godot.Node3D'". `Advice` took a `Node` root and passed it to `Placed`, which needs a `Node3D`. Both callers already pass a `Node3D`, so `Advice` now takes one: `StageDirection.cs` `db4b165` to `4fac4f4`, one line. My SD3 checks were a lexer and a name trace, which cannot see a type mismatch; the compiler is the check that catches it. The Windows checkout has the same line until you pull the fix there. The five warnings in the same build (CS0108 twice, CS0219 three times) predate this work.

## The five warnings, fixed on the Mac (2026-11-02, 00:25 your time)

After the build fix played clean, you asked for the five old warnings to go. Each file was checked against its blob first:
- **CS0219 x3**, `NegotiationManager.cs` (`d2c5a99` to `cc2e0fa`): `selected`, `targetable` and `bundleFirst` in `BuildSlip` were constants no line read, left from the v2 slip selection. Removed.
- **CS0108**, `GlyphCipherView.cs` (`fcadc1c` to `c495050`): its bool `LightMask` hid `CanvasItem.LightMask`, the int of 2D light layers. Renamed `CoverageMask` (its doc already calls it the coverage-mask mode), with its field; its one use in `GlyphCipherTexture.cs` (`b5ccc45` to `df00483`) follows.
- **CS0108**, `PainterlyGrassTuner.cs` (`f95d97e` to `a7f4636`): its exported `Material` is bound by that name in `Scenes/Dev/CharacterStaging.tscn`, so it keeps the name and is marked `new`, with a comment saying why. A rename would orphan the scene's binding.

Also seen: the Mac's Godot rewrote `FracturedArcana.csproj` from `Godot.NET.Sdk/4.6.2` to `4.6.1`. Not committed by me; committing it would pull the Windows machine's SDK back a version.
