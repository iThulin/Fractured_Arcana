# Session log — 2026-07-29 — Stance switcher UI (stances were unreachable)

Same session as the other 2026-07-29 logs. Two files written to disk **uncommitted — user to compile, verify, commit**: `CombatManager.cs`, `CombatUI.cs`.

## Diagnosis: the stance system was complete but had no entry point
User: "stances aren't working at all — no way to change a martial companion's stance." Audit found every layer implemented and wired EXCEPT the control:
- `StanceRegistry` — Fighter/Ranger stances authored (aggressive, defensive, guardian, …) with passives, attack mods, special tags.
- Companion JSONs carry `availableStanceIds` (e.g. torrin_ironward: defensive, guardian).
- Spawn populates `Unit.AvailableStances` and defaults `ActiveStance` to the first.
- Turn start applies stance passives; the martial attack resolver reads all stance fields; CombatUI showed the active stance name as a read-only label.
- `CombatManager.TrySwitchStance(unit, stance)` — full legality (1 AP via `MartialAPCosts.SwitchStance`, once per turn, trained-list check, armor swap) — **ZERO CALLERS**. Nothing in the codebase ever invoked it.
- Second latent bug: `Unit.HasSwitchedStanceThisTurn` was set in TrySwitchStance and **never reset** — even with a control, switching would have worked once per COMBAT, not per turn.

## Changes
1. **CombatUI.cs** — new `StanceSwitchRequested(string stanceId)` signal; `_stanceRow` (HBox) built under the existing `_stanceLine` in the left unit panel; `RefreshStanceRow(unit, isEnemy)` rebuilds one button per trained stance on every `ApplySelectedUnit` — active stance highlighted (primary style) + disabled; others disabled when already-switched-this-turn or AP < cost; tooltips carry the stance description + cost/turn rules. Hidden for enemies, non-martials, and single-stance units. Row also hidden on the null-unit branch.
2. **CombatManager.cs** — wires the signal beside EndTurnPressed; `OnStanceSwitchRequested` guards (selected unit martial, PlayerTurn phase), resolves the id in `AvailableStances`, calls `TrySwitchStance` (which already refreshes UI + logs). Turn-start loop now resets `HasSwitchedStanceThisTurn = false` beside the stance-passive re-apply.

## Retest recipe
Field Torrin Ironward (defensive + guardian). Select him: two stance buttons appear under `[Defensive]`; active one lit and disabled. Click Guardian: 1 AP spent, log line "switches to Guardian stance", label updates, both buttons disable for the rest of the turn ("Already switched this turn" tooltip). Next player turn: buttons re-enable. Single-stance martials and wizards show no row.

## Related notes
- Companion JSON `availableStanceIds` are only 2 per companion today; the Training Grounds tab (CampusScreen "Training") is the intended place to learn more — not audited this pass.
- Stance PASSIVE application timing (`ApplyMartialStancePassives` at turn start + inside TrySwitchStance) untouched.
