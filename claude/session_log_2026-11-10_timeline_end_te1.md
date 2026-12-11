# Session log, 2026-11-10: TE1, the end-of-timeline screen

Continues claude/session_log_2026-11-10_anchors_ta1.md.

**Gate TA1 passed** (Magos, 01:01, with a screenshot of the unmaking). Two things asked:

1. Three falls felt like too many: lose the timeline when the last Anchor breaks, or start with fewer. **Ruled by the first:** the count is the falls a timeline has in it, so 2 Anchors means the second lost fight ends it. `TimelineAnchors.SpendOnDefeat` changed; the lines read "An Anchor breaks. One still holds..." and "The last Anchor breaks...". This amends rules 2 and 4 of docs/timeline_loss_anchors_v1.md.
2. The screen after the unmaking is sparse and wants a full rework, nearer the founding screen. At 01:04: "move off the old campus entirely", layout left to Claude's judgement.

## TE1 as built (applied, uncommitted, over TA1)

Through `Claude outputs/timeline_end_te1/apply_te1.py`: two new files (`Scripts/UI/TimelineEndScreen.cs`, `Scenes/UI/TimelineEnd.tscn`) and nine surgical edits. Same checks as before. Not compiled on Claude's side.

- **TE1-1. One screen for every ending:** the last Anchor broken, the Convergence lost or held, the reading let go at the Conjunction. The router's unmaking, the Conjunction's "Let It Unmake", the Convergence's outcome beat and a reloaded lost save all go to it.
- **TE1-2. Layout:** a header (what ended, and the reading's record: number, year, lunation, discipline, expeditions); three framed columns (What the Guild Keeps, What Is Unmade, Last Works); then The Next Reading (Regalia carry, the eight disciplines) and one bar with Save and Quit to Title and Begin the Next Reading.
- **TE1-3. "Keeps" shows totals,** not what this reading added: nothing records a reading's starting state, and a diff would need a new saved snapshot. Disciplines, mastery (top four), cards known, Regalia, shards, buildings standing, lore, and the next reading's Anchors.
- **TE1-4. Last Works:** the reading's leftover gold and materials can raise a tier on any building already standing (`CampusConstruction`, the same gate and purchase the hub uses). New buildings are not offered: they need a site on the campus map. This keeps the one thing the old campus was doing for the loop at this moment, which is turning a dead reading's purse into something permanent.
- **TE1-5. Declaring is still possible here,** because a discipline's teacher belongs to the reading that is ending. An eligible discipline's button sits its practical (`DisciplineExam.Sit`, which now returns to this screen) or declares it outright when the practical is already passed. The conferral page is not shown here, only a line.
- **TE1-6. A discipline is selected, then begun:** one press no longer starts the next reading. The previous discipline is preselected when it is declared, else Adept.
- **TE1-7. The ritual left the standalone campus:** `CampusScreen.BeginNextCycle`, its title-bar "Begin the Next Reading" button, `CampusContext.BeginNextCycle`, and `CampusExpeditionPanel`'s picker and Regalia section are deleted (about 290 lines). `TimelineEndScreen` is now the only caller of `SaveManager.BeginNewCycle`.
- **TE1-8. No top bar over the ending** (`HudManager.IsHiddenScene`).

Audit item 3.4 (the "retired" campus screen still owning the most important transition) is closed by this. The standalone campus is still entered from the prologue and the pause menu; those are what is left before it can be deleted.

## Gate TE1

1. Godot builds (the new scene is plain text; Godot writes the script's .uid on import).
2. Lose two fights with the wizard on the board: the second ends the timeline and opens the new screen with "The Timeline Is Unmade".
3. The three columns read true for the save; the top bar is not drawn over them.
4. Last Works: with enough gold, raise a tier; the purse drops and the notice names the building.
5. Pick a declared discipline, Begin: the transition reads "A New Reading" and lands in the home city of a new world, Anchors full, the raised tier still standing.
6. At a Conjunction, "Let It Unmake" opens the same screen titled "The Reading Closes".
7. Quit to title from the screen after an unmaking and continue the save: it returns to the screen.
8. If a discipline is eligible: its button sits the practical and comes back here.

## Open

- By eye: the layout at 1920 by 1080, and whether "Keeps" should become "what this reading added" (needs one saved snapshot at a reading's start).
- Rulings still on defaults: TA3 (what raises the Anchor maximum), TA1-4 (a yield breaks an Anchor), W1-4 (the Sally Port).
- Not built: the throw-back, the Register's line, corruption as enemy power.
- Next: the stride carve spec (C3).
