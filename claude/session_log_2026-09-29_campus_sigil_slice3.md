# Session log, 2026-09-29: campus doctrines slice 3 (Teleport Sigil, portal strikes)

Spec: `docs/campus_building_upgrades_design_v1.md` §10 and §10a. Applied uncommitted to the Mac tree on top of slices 1 and 2; patch copy `Claude outputs/campus_sigil_slice3_2026-09-29.patch`. 12 files, +802/-20. **Not compiled.**

## Built

- **`teleport_sigil.json`** rewritten: T1 The Waygate (200g), T2 The Recall (350g), T3 The Open Circle (600g) with doctrines Gate Network and Sally Port (Sally Port `blocked`: the wizard's summons is unbuilt). The placeholder free T1 is gone.
- **`TeleportSigil.cs`**. Travel: `IsSigilWaystone` is asked by `FieldMarch.IsWaystone` after its own three. T1: staging points sourced Outpost / Secured / Shard, and guild-held supply caches. T3 Gate Network: settlements (not the guild home) of kingdoms whose stance is Allied. T2 Recall: `FieldPostings.CanRecall` no longer needs the detachment on a waystone; `FieldMarch.CanTeleportTo` lets a Travelling party step to the dock (Teleport now also zeroes `TravelDayAccum`).
- **Portal strikes** (`TeleportSigil.TickLunation`, `Resolve`; `StrategicView.PortalStrike.cs`). Rules in spec §10a. `CycleState.PortalKnowledge`, `PendingPortalStrikeKingdomId`, `PortalStrikeLaunched`. Offered by `_Ready` after the castle's and a posting's owed fights (never from inside the tick, so no stacked dialogs; a guard flag stops a second dialog). `LaunchPortalStrike` refuses when nothing is owed; a strike that cannot build a roster or compile the map closes harmlessly. A launched fight that never returned (quit mid-combat) is un-marked on the next load, so it is offered again rather than blocking strikes for the rest of the cycle. Home party: `ExpeditionRunKind.Castle` (the wizard and `ActivePartyCompanionIds`).
- **Repair** (`CampusConstruction.RepairCost / CannotRepairReason / TryRepair`): 3 materials per missing integrity point. Campus build card shows a Repair row; the city-view strip turns its button into Repair while damaged. `CannotBuildReason` refuses an upgrade on a damaged building. A destroyed building (integrity 0: existing rule, tier 0 and unsited) recomputes campus effects.
- **Debug:** Guild panel, STRATEGIC: "Force Portal Strike" (needs a sited Sigil; offered on the next strategic-map load).
- **Asserts:** `CharterSaveAssert` gains the portal fields and their legacy defaults.

## Rulings made in-session

1. Portal-strike spec (§10a): who, when, win, loss, seal, repair. All starting values.
2. Recall keeps the existing meaning (a detachment rejoins its party); the Sigil only removes the "must stand on a waystone" condition. The spec's "recalled to the dock" wording is superseded.
3. The Sigil's campus click stays strip-only (no panel); warnings about who knows the pattern arrive on the scrying desk.

## Known gaps

- No rubble on a destroyed building's tiles (siege doc §4b).
- The castle defence has the same stuck-launched pattern the portal strike now avoids; not changed here.
- Whether the dispatch UI offers "step to the dock" to a party mid-march depends on the click path calling `CanTeleportTo` for a Travelling party; verify in engine.

## Owed

- `dotnet build`; `.uid` for the two new scripts.
- Assert Round-Trips: CHARTER section ALL PASSED (now with portal fields).
- In-engine: build and site the Sigil; a party steps to a secured outpost or held cache. T2: recall a detachment standing off-waystone; order a march, then step home to the dock mid-road. T3: charter the Gate Network with an Allied kingdom; step to its town. Strike: Force Portal Strike, open the strategic map, the dialog offers Seal the rift / Break the circle. Fight: the map is the campus around the Sigil, survive 8 rounds. Lose once: Sigil and one building damaged, gold reduced, repair buttons appear. Break the circle: only the Sigil is damaged.
