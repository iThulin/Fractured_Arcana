# Session log — 2026-07-29 — Pending-gold HUD readout + ambush toast NRE + first successful RunEventLog run

Same session as the earlier 2026-07-29 logs. **Written to disk uncommitted — user to compile, verify, commit.**

## Milestone: RunEventLog validated end-to-end
User's first full run with the journal (cogwork_reach, Arcanist): `run_20260729_160516.csv` captured the complete loop — 2 combat victories (22g+25g), 4 narrative choices (65g), a signed deal (+4g), rest (+15g), outpost (+25g), per-step chronology with terrain, and `run_end extracted … 156g/32sp BANKED`. The CSV answers the original "where did my gold go" question by construction.

## Bugs from this run's console log
1. **ToastManager.Push NRE (crash, repro: patrol ambush).** `OnPatrolCapturedPlayer` called `CommitCombat` (which `ChangeSceneToFile`s) and THEN `AnnounceDossierMet` → `_toasts.Push` → `GetTree()` on a detached node → NRE. Fixed twice over: AnnounceDossierMet moved BEFORE CommitCombat (the dossier record is what matters; the toast was about to be destroyed anyway), and `ToastManager.Push` now early-returns when `!IsInsideTree()` (guards every future post-scene-change caller).
2. **Stale UID warning** `Battlefield.tscn:39` → `Painterly_rocks_mountain.tres` (the .tres is old-format with no uid). Removed the `uid=` attribute from the ext_resource line; Godot resolves by path and will re-stamp a uid on next editor resave.
3. **CanopyMeshes empty** warning — config gap (no canopy blob mesh assigned in the Battlefield scene), cosmetic, NOT fixed; assign a mesh in the editor when art exists.

## Feature: expedition stake on the top bar (user design)
`HudManager.RefreshReadouts` now renders `Gold  <banked>  (+<carried> unbanked)` whenever an expedition is live, reverting to plain `Gold <banked>` at run end. Carried amount sourced via new `GetExpeditionPendingGold()`: `PlayerSession.IsOnExpedition` gate → live `ExpeditionManager.GoldEarned` when the expedition scene is current (verified: ExpeditionManager IS ExpeditionScene.tscn's root script) → `EncounterRouter.Instance.SavedGoldEarned` during combat/negotiation round-trips. Change-guarded per frame like the existing readouts. Splinters intentionally not shown (not at risk on failure; bar stays uncluttered) — trivial to add later in the same spot.

## Ops note — mtime/cache traps hit this session (for future sessions)
- A re-staged file's LOCAL copy under uploads can remain the FIRST stage's content (dir-cache); the stage RESPONSE metadata (bytes/mtime) is host-truth. Same-turn reads after `dispatched:true` are unreliable. When in doubt, verify content via `device_bash` md5/grep against reconstruction.
- False alarm resolved: ExpeditionManager on device was NEVER clobbered — `device size 193641 = original 187235 + exactly the hook additions`; reconstruction from the pristine base + this session's edit list reproduced the device file md5-identical (`cc8010e4…`), then the new dossier-reorder edit was applied on top. The `PlayerSession.NoFog` block is original code, not a user edit.
