# Session log 2026-10-02: slice 4, the Register bark system

**Gates:** the reaction visuals fix was confirmed in game (Magos, 2026-10-02). Slice 4 is applied on the Mac checkout (base `e2e45ae`) and is **not compiled yet**.
- Tracked diff: `Claude outputs/register_slice4_2026-10-02.patch`. It also carries the reaction visuals diff (`HexTile.cs`, `ImbuementOverlay.cs`), which is still uncommitted.
- New, untracked files (not in the diff): `Scripts/Systems/Register/RegisterBarks.cs`, `RegisterBookGlyph.cs`, `RegisterManager.cs`, and `Data/Register/barks.json`.
- Applier: `Claude outputs/apply_register_slice4.py` (exact-match edits). It has already been run; don't run it again.

## What it is (`docs/the_register_v1.md` §4, build phase 1)

**`RegisterManager`** is a new autoload, registered in `project.godot` after SettingsManager. It owns a CanvasLayer at 130, which sits above the HUD (90), pause (100) and the council (128). The layer is hidden on title and new-game screens and while the tree is paused.
- **API:** `RegisterManager.Fire(key, args)` and `RegisterManager.NoteCombatTurn(round)`. Both are static and do nothing when no instance exists (headless asserts).
- **Rules:**
  - Priority runs explain > comment > flavor among barks fired in the same frame.
  - At most one comment or flavor line per combat round. Outside combat, at most one per screen visit, detected by a change of current scene.
  - Explanations queue by priority and show one at a time; each waits for **Noted**.
  - A remark that arrives while a slip is up is dropped. An explanation replaces a remark that is on screen.
  - Remarks fade after 7 s, or on click.
- **Once flags:** `EternalLedger.RegisterSeen`, a new list. It is eternal, so a note never repeats across cycles. Notes are flagged when shown. With no save loaded, a session set stands in.
- **Cooldowns:** per session, in seconds.
- **Line choice:** lines rotate per bark, so the choice is deterministic.

**`RegisterBarks`** loads `Data/Register/barks.json`. Each entry has: key, category (explain / comment / flavor), once, cooldown, priority (defaults 100 / 50 / 10), title, lines, note, and when (argument matches). A key fired with no matching bark is warned once.

**UI:**
- `RegisterBookGlyph` is an open book drawn in code (no art), docked on the left edge at 36% of the screen height. It glows gold while a note is waiting. Clicking it opens **Margin notes**: every explanation already shown, rereadable, plus a line saying which toggles are muted.
- Slips are parchment (`CipherInkLight`) with ink text: the title, the in-voice line, then the plain rule note in plum for explanations.

**Toggles:**
- `SettingsManager.RegisterCommentary` and `RegisterExplanations` are persisted under `[register]` in `settings.cfg`.
- `SettingsMenu` builds a "Register" section (Commentary, Explanations) by duplicating the scene's Audio header and VSync row, so no `.tscn` edit was needed.

## Triggers wired (§5 first pass)

| Key | Category | Hook |
|---|---|---|
| `combat.basics.hand`, `.halves`, `.move` | explain | `CombatManager.StartPlayerTurn`, which also opens the round budget |
| `combat.reflex_window` | explain | priority window opens (`CombatManager.Triggers`) |
| `combat.tile_intent` | explain | `PlanAllEnemyIntents`, when any intent locks a tile |
| `reaction.steam` … `reaction.glacier` (6) | explain | `ElementReactions.Trigger` (never runs in sim) |
| `elementalist.burst` | explain | both burst sites in `ElementalAttunement` (guarded with `!CombatSim.Active`) |
| `strategic.first_council` | explain | `CouncilScreen.Toggle` on open |
| `strategic.first_negotiation` | explain | `NegotiationManager._Ready` |
| `strategic.first_posting` | explain | StrategicView, after a successful `FieldPostings.Begin` |
| `strategic.first_waystone` | explain | `StepThrough` success |
| `strategic.first_lunation` | explain | `RunLunationTick` |
| `cycle.first_unmaking` | explain | `SaveManager.BeginNewCycle`; shows on the campus that follows |
| `combat.victory` | comment, 15 min cooldown | `DeclareVictory` |
| `combat.ally_down` | comment, 5 min cooldown | `HandleUnitDeath`, for player units with a `CompanionId` (named people, not constructs) |
| `campus.visit` | flavor, 30 min cooldown | `CampusScreen._Ready` |

**Deliberately not wired:**
- Chronomancer and Arcanist triggers wait until those engines exist; no data was added for them (no stubs).
- R2 new readings and R3 declarations and stated intention are build phase 3.

## Voice
Per §3. The doc's sample lines trailed off with long dashes, which CLAUDE.md forbids, so the shipped lines trail off with "..." instead. Every line is a placeholder pending a writing pass.

## Static checks
- A C#-aware brace and paren balance check (it handles interpolated strings) passes on all 17 touched files.
- `barks.json` parses.
- The em-dash greps are clean.
- The cloud mirror and device files match (combined md5).

## Build gate
Run `tools/build-check.sh`, then check in engine:
1. Start any fight: three basics notes queue, one at a time, each waiting for **Noted**. The book glows while more are waiting.
2. Settings now has a Register section; unticking Explanations stops new notes.
3. Trigger a reaction: its note appears once and never again (check after a restart).
4. Open the book: the notes already seen are listed.
5. Open the council: its note shows above the council overlay.
6. Win a fight: a remark appears and fades.

Godot will generate `.uid` files for the three new scripts on first open.
