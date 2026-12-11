# Session log, 2026-11-10: TA1, Anchors built

Continues claude/session_log_2026-11-10_closeout_w1_wizard_leads.md. Spec: docs/timeline_loss_anchors_v1.md.

**Gate W1 passed** (Magos, 00:47: "everything worked as described"). He also noted that the opening story segment that explains what to do before the new moon needs work, to come back to after this work. That is the Standing Orders interval (chapters I and II, with III to V still frozen).

## Built and applied (uncommitted, over W1)

Through `Claude outputs/anchors_ta1/apply_ta1.py`: one new file (`Scripts/Data/FeatureBuilders/TimelineAnchors.cs`) and ten surgical edits. Same checks as W1: one match per anchor, a dry run on a scratch copy first, a second run refuses, brace and paren balance unchanged. Not compiled on Claude's side.

- **TA1-1. Two fields on `CycleState`:** `AnchorsSpent` and `TimelineLost`. The maximum is derived (2, +1 at Grand Hall II, +1 at Grand Hall III, +1 for three shards, cap 5), so only what is spent is saved. `TimelineLost` is saved so quitting between the fall and the campus ritual cannot undo it. No new struct.
- **TA1-2. The Grand Hall's tier is read without blight,** so an overrun hall cannot take an Anchor away mid-timeline.
- **TA1-3. The trigger is in `EncounterRouter.OnCombatFinished`:** a lost fight with the wizard on the board (CombatManager's spawn gate tells the router). Exempt: scripted fights (they return earlier), exams (`ExamFitting`), the Convergence (`Convergence.InProgress`), debug fights (they never reach the router).
- **TA1-4. Yielding from the pause menu is a lost fight** and spends an Anchor like any other. Otherwise a yield would be a free way out of every loss.
- **TA1-5. Castle defenses, portal strikes and district fights count** whenever the wizard is on the board. This gives the castle's fights the stakes Magos said they lacked.
- **TA1-6. With none left, the fall unmakes the timeline:** the transition reads "The Timeline Is Unmade" and goes to the campus, where the existing ritual (school picker, `BeginNewCycle`) runs and archives `WizardFallen`. A save reloaded in that state is routed back to the campus by `StrategicView._Ready`.
- **TA1-7. `CorruptionLoss` is struck** from the outcome comments and `EchoSeeder`'s phrase table; `WizardFallen` takes its place ("an ending in the field").
- **TA1-8. The top bar shows "Anchors N"** after Supplies.
- **TA1-9. The assert** (ProgressionSaveAssert) gains an Anchors block: the two fields round-trip, a new timeline has spent none.

## Not built in this slice

- **The throw-back** (spec rule 3): the party returned to the castle's tile and the wizard injured when an Anchor is spent. Today the loss returns to its host as before, with the Anchor's line in place of "The castle withdraws."
- **The Register's line** the first time one is spent (needs a bark and its key).
- **Corruption as enemy power** (TA5). Its own slice.
- The Standing Orders order that explains the rule (waits for PV8b).

## Gate TA1

1. Godot builds; Assert Round-Trips shows "Anchors: PASS".
2. The top bar reads "Anchors 2" on a save without Grand Hall II.
3. Lose a field fight (yield from the pause menu is quickest): the transition reads "An Anchor holds the wizard to this timeline. 1 left." and the bar reads 1.
4. Lose again: "The last Anchor holds..." and the bar reads 0.
5. Lose a third time: "The Timeline Is Unmade", the campus opens with "Begin the Next Reading", and the new timeline's bar reads 2 again.
6. Before step 5's ritual, quit and reload: the game returns to the campus's ritual, not the map.
7. Perfect the Timeline at a Conjunction with 1 left: the new year still reads 1.

Back up the save first: step 5 ends its timeline.

## Open

- Rulings: TA1 to TA6 (built on their defaults), W1-4 (the Sally Port), TA1-4 (the yield).
- Next: the throw-back and the corruption multiplier, or the stride carve spec (C3).
