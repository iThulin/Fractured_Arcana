# Session log, 2026-10-23: engine slice 2 (C4, the prologue director)

**Asked:**
- The standing request: "lets go ahead and build out the C1 to C6 implementations".
- After slice 1 built clean: "ok i ran the build. Your rulings are correct for what i would like to do". This settled slice 1's three rulings: campus Overthrow fights get on_combat_end, shard-zone entry counts for any expedition party, and the recap stays on old saves.
- After slice 2 built clean: the clean-duel default accepted, and "Do we need to build out anything else for the engine?" (answered below, under What engine work remains).

**Done:**
- Slice 2 is written to the PC's working tree (`D:\Development\Fractured Arcana`), on top of slice 1. Both are uncommitted, on `05114b0`.
- The build is pending.
- The as-built record, with every deviation and ruling, is `docs/story_wiring_addendum_slice2.md`.

## Written

- **4 new files:**
  - `Scripts/Systems/Prologue/PrologueDirector.cs`
  - `Scripts/Systems/Prologue/PrologueScreen.cs`
  - `Scripts/Systems/Combat/Core/CombatManager.Scripted.cs`
  - `Scenes/Prologue/PrologueScene.tscn`
- **29 changed files:**
  - 27 by a script of 59 exact-match edits, each required to match exactly once on the slice 1 tree;
  - `ChronicleScheduler.cs` edited directly. It is a slice 1 file, so it was already Claude-authored.
  - `CampusGuildPanel.cs`: one surgical edit for the Assert Prologue button. It went in with the asserts (C4 item 9), a second write of five files made before any build had started.
- **Save:** no new fields or structs. The director's place is kept in Eternal meta flags.

## Checks run

- **No compiler was reachable,** as in slice 1, so the checks were static.
- **Lexer and declarations:** a lexer pass over all 33 files, with declarations compared against slice 1. The one declaration lost is `MatchDebugAttunement`, which `MatchDeckAttunement` replaces; nothing still refers to it.
- **Members and usings:** every member the new code calls is declared in the repo, or is .NET or Godot API. Every file has the usings its types need.
- **Signatures:** checked by hand for the calls into existing code:
  - `SceneTransition.Go`, `EncounterContextCarrier`, `EnemySlot`, `ReinforcementWave`, `CombatObjectiveDef`;
  - `NarrativeEncounterPanel.ShowEncounter`, `EncounterChoice.Clone`, `UnitRegistry.TryResolveId`;
  - the router's fields;
  - the unit stat types.
- **The director, simulated:** a Python mirror of the steps, the returns and the world panels ran over the shipped prologue data. That is 56,376 playthroughs: 9 intentions, 3 profile states, 9 fight outcomes, 4 skip answers, 29 quit-and-resume points and 2 pick orders. Every one ends with:
  - the Register taken, `prologue_complete` set, and the practical's flag set;
  - Legible after the first sortie;
  - P5 shown, except after the recap;
  - every token in every panel resolved.
- **Data cross-check:** every card, unit and map recipe in `prologue_fights.json` resolves, and every folio is 10 cards with 5 innate. No choice sets a null flag. A Python mirror of the asserts' data checks also passes.
- **The PC:**
  - Before each write, every file to change matched what was last written, byte for byte.
  - Every write had a modification-time guard.
  - Afterwards, all 33 files matched by hash.
  - Both em dash greps are empty.

## Build

- **Clean:** 0 errors; the 5 warnings predate both slices. The built DLL carries the slice 2 code and the asserts, and `MatchDebugAttunement` is gone.
- **Ruled:** a clean duel is one won at full health, as built.

## Open

- **Play it before building on it.** Neither slice has run in the game yet. When a new game opens the hall, the log should carry `[Prologue Assert] PASS`.
- **Godot `.uid` files:** the editor writes them for the three new scripts on its next scan. Commit them with the slices.
- **Commit:** slices 1 and 2 together.

## What engine work remains

- **C6 is the last of C1 to C6, and the biggest.** It is the story's half of the Convergence director, so it cannot land alone. The director itself (`docs/convergence_finale_spec_v1.md`, I2 to I6) was never built. Today's finale is I1's placeholder: Open the Anchorhold, one Siege fight, then routing. None of the finale's 27 panels can show until the director raises `on_convergence`. The finale doc estimates six to ten sessions. Planned as five slices, each ending playable:
  - **3a, the director (I2 plus C6's core):**
    - the scene and the 20-step sequence, raising `on_convergence` with its arguments;
    - the fights' round trip and resume;
    - the Fracture as a protect fight with two waves (F-3, F-4);
    - the commitment, the aftermath, the conferral and the minutes, defeat, and the routing.
    - The three paths share stand-in encounters until 3c. The whole finale story plays end to end at the end of 3a.
  - **3b, the Gathering (I3):** the ledger, the council vote and dissent, morale, the three fronts and their news, and the mirror beat.
  - **3c, the bosses (I4):**
    - `astrologer_ascendant` with its three awakened forms, and `void_titan`;
    - each path's Threshold and Reckoning in `convergence.json`.
    - The unit numbers are still to be authored.
  - **3d, the invocations (I5):** the six Seal Invocations and the Warden's Watch, shard invocations, ally boons, and the Binding Thread's doubling.
  - **3e, the fates (I6):** fates, the seal anchor (F-13) and the honored dead, and the HUD audit.
- **Outside C1 to C6:**
  - **The Remembrancer's Hall anchoring** (C2's last item, still owed): a scene that asks one companion to stay, a field carried into the next reading, and each companion's `hallAnchorFlag` written. Until it lands, `on_companion_join`'s `anchored` is always false. About one session.
  - **A1, the wizard leads the field** (ruled 2026-10-12, unbuilt). The story treats the first field party as the wizard's until then. It is a gameplay rework with its own playtest gate, not wiring.
  - **Found item 5:** the campus and strategic appliers cannot reveal map points. It matters only if a campus beat should reveal the map.
- **Already on `main`:** C7 (the lore codex) and the export loader fix (found item 9).
