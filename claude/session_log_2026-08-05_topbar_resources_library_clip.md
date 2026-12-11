# Session log — 2026-08-05 — Top-bar resource strip + library clip fix

Cloud session (repo cloned from GitHub at **8bcb684**, 2026-08-04 "Added adept start
and card unlock mechanics"). **NOT written to the user's working tree** — the device
bridge had no folder grant, so changes were delivered as
`topbar_resources_library_clip.patch` (+ zip of the 5 full files) into the chat.
**UNCOMMITTED until the user applies + commits.**

## 1 — Library screen clipped under the global top bar

`Scenes/UI/CardLibrary.tscn`'s Margin had `margin_top = 12`, but the HUD bar
(HudManager, layer 90) floats 60px over scene content. Fix in `CardLibraryUi._Ready`:
when NOT opened as an inline pause overlay (`ReturnScenePath != PauseMenu.InlineSentinel`),
override the Margin's top margin to `12 + HudManager.BarHeight`. Inline pause mode is
skipped because the pause host (layer 100) renders above the bar. The .tscn was not
touched.

## 2 — Top bar v2: [Lunation, Gold, Splinters, Materials] left cluster

`HudManager.cs` rework (user-specified order):
- Left cluster is now Lunation, Gold (UITheme.Gold), Splinters (ArcaneBlue),
  Materials (TextPrimary).
- Each currency is a `ResourceReadout` (base label + red Danger "+N" delta label,
  hidden at 0, tooltip "At risk: earned this expedition but unbanked — lost unless
  you extract"). Replaces the old `(+N unbanked)` gold-only suffix.
- `GetExpeditionPendingGold()` → `GetExpeditionPending()` returning a
  (gold, splinters, materials) tuple; reads live ExpeditionManager on the overworld
  or EncounterRouter.Saved* during combat/negotiation round-trips.

## 3 — Design rulings (AskUserQuestion, user picked all three recommendations)

1. **Splinters are now forfeited on failed runs.** `BankResources(extracted:false)`
   no longer banks `SplinterEarned` (previously "discoveries retained, spoils lost"
   kept them). RunEventLog failure line updated: "FORFEITED: N gold + M splinters lost".
   The bar's at-risk display now tells the truth for all three currencies.
2. **MaterialEarned pending channel plumbed now.** `ExpeditionManager.MaterialEarned`
   (reset at run start, saved/restored via new `EncounterRouter.SavedMaterialEarned`
   at all four router save sites + RestoreFromCombat, banked into
   `save.BuildMaterials` on extraction only). No encounter grants materials yet —
   readout shows +0 until a gathering system exists.
3. **Compact red "+N" format** with tooltip, not verbose "(+N unbanked)".

## Files changed
HudManager.cs, CardLibraryUi.cs, ExpeditionManager.cs, EncounterRouter.cs,
RunEventLog.cs.

## Verify (static only — no .NET SDK on the cloud box)
Braces/parens balanced on all 5 files (36/36, 113/113, 607/607, 21/21, 64/64).
No stale refs to `_goldLabel` / `GetExpeditionPendingGold` / `MakeReadout`.
`Control.MouseFilterEnum.Stop` (not `MouseFilter.Stop`) per CombatUI convention.
All library entry points checked: scene-change paths get the new margin; pause-inline
gets the sentinel. **In-engine confirm owed:** library no longer clips; bar shows 4
readouts; red +N appears during a run and clears on extract/fail; failed run banks
nothing.

## NOT done / caveats
- CampusGuildPanel's last-run banner still shows raw earned splinters on a failed run
  (same pre-existing ambiguity as gold — "earned" ≠ "kept"). Cosmetic; revisit if it
  confuses.
- `PlayerSession.StartWithSplinters` debug grant (+5000 SplinterEarned) is now losable
  on failure like everything else.
- CampusScreen keeps its own separate resource banner (line ~979) — untouched,
  slight duplication with the global bar now.
