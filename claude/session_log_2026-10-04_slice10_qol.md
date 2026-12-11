# Session log 2026-10-04: slice 10 (quality of life + two bugs)

Magos confirmed slice 9b works. This slice covers five requests. Cumulative patch vs 9d6d1ef: `Claude outputs/slice6_10_cumulative_2026-10-04.patch` (84 files; device md5 matches). Not compiled here.

1. **Once-per-fight halves.**
   - `CardHalf.OncePerFight` is parsed from `"once_per_fight": true`. Upgrade rungs can set it, because rungs are JSON patches applied before parsing.
   - The `GameState.OncePerFightSpent` key is the card blueprint plus top/bottom, so every copy shares the lock.
   - Enforcement:
     - `Rules.CanCast` refuses a spent half and logs a line.
     - `TryCast` marks the half spent after paying.
     - The hand shows a spent half as locked, through `CardUi.HalfSpentProvider`.
     - A spent half no longer opens a Reflex window.
   - Flagged at base: Ephemeris top, The Fixed Hour top, Temporal Sovereign top (file `chronomancer_temporal_sovreign`), Time Lord top, Omniscience bottom, The Grand Design (Enchanter) top, Conduit Singularity bottom.
   - Flagged from T4: Hollow Mantle bottom, March and Remember bottom, Assembly Line top.
   - Deliberately NOT locked, because recasting still gives value: anything per-target (Read Ahead, Binding Chains, Magnum Opus), anything that places or moves things (anchors, Phase tiles, permanent glyphs, pillars, hallowing), and reveal cards that also draw (Survey, Flare, Arcane Sight, Glimpse T4).
2. **Self-cast anywhere.**
   - `CardDropHandler.SelfCastRedirect` sends a half with self or none/global targeting to the caster's own tile, wherever it is dropped (off-board, vista ring, an uncastable tile).
   - A drop over the hand still cancels (`DeckUiManager.IsOverHand`).
3. **Opening camera.**
   - Round 1 runs `FrameOpeningView` 0.2 s after turn start (after the selection glide).
   - It calls `CameraController.FrameUnits(party, enemies)`: yaw from the party centroid toward the enemy centroid, centred between them, zoom = max(extent × 1.9 + 3, terrain floor), capped by the map's zoom ceiling.
   - Spawn-zone centroids (OrientCameraForCombat) missed reactive spawns and deployment variants.
4. **Chronomancer empty response windows.**
   - The window opens when the rules say a Reflex is castable. That includes paying from banked Foresight in the enemy phase (1:1) and the full-bank free Reflex.
   - The hand's affordability provider only counted mana, so nothing lit up.
   - The provider now mirrors `ManaCost.CanPay`: mana + Foresight in the enemy phase, or 99 with a free Reflex.
   - Also told Magos: the launcher's "Stop on enemy triggers" checkbox opens windows on purpose even with no castable Reflex, and the launcher now remembers that setting.
5. **The Register (talking spellbook) repeating tips.**
   - Once flags went only to `EternalLedger.RegisterSeen` + `SaveManager.MarkDirty()`. Nothing flushes a dirty save mid-fight, and debug fights never save, so quitting first lost them.
   - Fix: `RegisterManager` now also appends each seen id to `user://register_seen.txt` the moment it is marked, and loads that file in `_Ready`.
   - This file is per install, not per save slot.
