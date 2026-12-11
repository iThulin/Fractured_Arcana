# Session log, 2026-11-10: the close-out rulings and W1, the wizard leads the field

Follows docs/systems_audit_2026-11-09.md. Rulings C1 to C4 and the first cleanup are recorded in docs/timeline_loss_anchors_v1.md (sections 1 and 8). Magos built the cleanup in Godot at 00:26: it compiled.

**Asked:** Magos, 00:26: "everything built and looks to have worked. lets continue". The anchor defaults (TA1 to TA6) were not answered and are taken as standing until ruled otherwise.

## W1: A1 steps 1 and 2 (applied 2026-11-10, uncommitted, over `f055aa5` plus the cleanup)

Through `Claude outputs/wizard_leads_w1/apply_w1.py`: one file replaced whole (`Administrator.cs`, Claude's own) and nine surgical edits. Every anchor matched exactly once; a dry run on a scratch copy, then the real run; a second run refuses; brace and paren balance unchanged in every C# file; no em dash; the JSON parses. Not compiled on Claude's side.

- **W1-1. `FieldParty.CarriesWizard` is derived, not saved:** the primary party (`field_1`) with no `ParentId`. The addendum proposed a stored flag; a derived one cannot disagree with the party list, so the phantom-hero case (a detachment that carries the wizard) cannot be saved at all. The same reasoning as D390.
- **W1-2. The wizard fights in every fight of the Wizard's Party.** `Administrator.WizardFieldsThisFight` returns true for it. Another party's dive fields the wizard only for a guardian or resolution fight, or when no companion can fight (both kept as safeties until the A2 gates are built).
- **W1-3. The summons is retired** (A4.2): the HUD button, `TrySummon`, the 5 splinters, the 2 days, and `SortieState.WizardSummoned` / `SummonDays`. Old saves that hold those two keys load: the serializer ignores unknown members.
- **W1-4. The Sally Port does new work,** because its old work was the summons: with it chartered, the wizard reaches a castle defense with no rounds lost. Words changed in `teleport_sigil.json`. A default, to be ruled.
- **W1-5. The wizard's carried HP:** the Wizard's Party sets out with the wizard whole (unless a castle sortie is live), and the dive's fights carry over as they do for companions.
- **W1-6. The Forces screen marks the party:** "(the wizard leads)".
- **W1-7. The assert** drops the summons checks and adds four: the primary party carries the wizard, a detachment never does, a second party does not, and the flag is not written to the save.

Files: `Administrator.cs`, `FieldExpeditionState.cs`, `ChronicleScheduler.cs`, `CombatManager.cs` (a comment), `CombatManager.CastleDefense.cs`, `ExpeditionManager.cs`, `ForcesScreen.cs`, `FieldExpeditionSaveAssert.cs`, `TeleportSigil.cs` (a comment), `Data/Buildings/teleport_sigil.json`.

## Gate W1

1. Godot builds.
2. Guild panel, Assert Round-Trips: the field expedition block passes, with the four A1 lines.
3. Take the field with the primary party and enter a fight: the wizard is on the board from the first fight, no "Summon the Wizard" button on the expedition HUD, and the combat log carries no line about the campus.
4. A second fight in the same dive: the wizard starts at the HP the first one left.
5. The Forces screen shows "(the wizard leads)" on the party.
6. A full lunation played this way. The addendum's question: does the wizard in the field restore "this is my wizard"? If not, stop before signatures and the lens (A1 steps 4 and 5).

## Open

- Rule W1-4 (the Sally Port's new effect) and TA1 to TA6.
- Next: Anchors (needs `EncounterRouter.OnCombatFinished` and the top bar), then the A2 gates with companion POIs, then the stride carve spec (C3).
- `tools/verify_flags_and_quests.py` still crashes; its repair is its own task.
