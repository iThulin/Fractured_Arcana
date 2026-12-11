# Session log — 2026-07-17 — Hall of Records + portraits + school moves

Third and fourth negotiation-v2 rounds (after core implementation + encounters/barks, see `claude/session_log_2026-07-17_negotiation_v2.md`). Files written to `D:\Development\Fractured Arcana`, **not git-committed**.

## Round 3a — Hall of Records (negotiation doc §7b)

- `Scripts/Data/SaveState/DealRecord.cs` — **NEW**: one negotiation resolution (cycle, npc, archetype, faction, outcome Signed/WalkedAway/TheyLeft/Collapsed, stars, score, gold, rep, zone, turns, spell). Record-only, grants no power (tier-3 rule).
- `Scripts/Data/SaveState/EternalLedger.cs` — added `List<DealRecord> DealRecords` beside HonoredDead ("the loom remembers the deals"). Append-only, survives cycle resets. Additive-safe: old ledger JSON loads with the list empty.
- `Scripts/Systems/Negotiation/NegotiationManager.cs` — `RecordDeal()` fires on EVERY resolution: appends the DealRecord, counts deeds (`negotiation_resolved`, `negotiation_deal_signed`, `negotiation_five_star_deal` via `RecordDeed`), and on a 5★ deal writes a `RenownAnchor { MilestoneId = "FiveStarDeal" }` — the milestone the RenownAnchor doc-comment already named as its example. `SaveManager.MarkDirty()` after. Skips silently when no ActiveSave.
- `Scripts/Systems/Campus/CampusScreen.cs` — new 7th campus tab **"Records"**: aggregate line + newest-first rows, capped at 50.

## Round 3b — Phase 4 portrait stance pipeline

- `Scripts/Systems/Negotiation/NegotiationPortrait.cs` — **NEW** widget: `{archetype}_{stance}.png` → `{archetype}_base.png` → styled placeholder, hit/miss caching, dip-fade on stance swap, zone-tinted ring.
- `NegotiationManager.cs` — portrait mounted between title and NPC name; SetStance on OnStanceChanged, SetZone on OnTensionChanged.
- `Assets/Portraits/Negotiation/README.md` — **NEW** art contract (6 archetypes × 5 stances + 6 bases = 36 PNGs, ~512², no baked border).

## Round 4 — Phase 5: school signature moves + building hooks

All eight schools get a once-per-negotiation signature move (free action unless noted), in `NegotiationState.UseSchoolMove` with a UI row in the manager (button + per-school picker):

- **Adept — Improvise**: +1 leverage token of choice (picker).
- **Elementalist — Show of Power**: pull a clause 2 steps, burn 1 NPC Resolve, tension +1. Consumes the turn (picker for target).
- **Druid — Quiet Grove**: tension −2 and stance rerolls.
- **Necromancer — Commune**: learn next stance + flip one hidden term.
- **Tinker — Fabricate**: +1 Offering; next Offering doesn't feed NPC Resolve (`_freeOfferingArmed`).
- **Enchanter — Beguiling Weave**: set current stance to choice (picker).
- **Arcanist — Omniscient Read**: `NextStanceKnown` stays true for the rest of the table (`_omniscient` hook in AdvanceStance).
- **Chronomancer — Rewind**: full-table snapshot (`CaptureRewindPoint` at the top of all 6 player actions, Chronomancer-only) restored on use — positions, pools, tension, patience, stance, flags. The log is deliberately not rewound ("only you remember").

Building hooks (`NegotiationManager.InitializeNegotiation` reads Ledger.Buildings):
- **Courier Station dossier** (`NegotiationState.ApplyCourierDossier`): T1 next-stance known at open; T2 + one hidden term flagged; T3 + 1 Insight. Stacks with the building's existing generic +Connections token.
- **Embassy tier 2+ briefing**: `PredictNpcMove()` (pure mirror of NpcTurn priorities — keep in sync!) shown as a live intent line under the NPC pool.

**Loader fix (latent bug)**: `NegotiationEncounterLoader.Load` now returns a per-table CLONE via JSON round-trip; cache keeps pristine data. Previously revealed hidden terms, Beguile-shifted StartingTension, and injected tuition terms leaked across visits to the same encounter.

## Verification

Static only (no .NET in sandbox): brace balance, 6/6 CaptureRewindPoint sites, all 8 schools covered in state+barks, manager↔state API cross-refs, loader clone path. Rounds 1–3 all compiled clean on first Godot build.

## Next steps

1. Godot build; test per school (debug the school via NewGameScreen). Key checks: Rewind restores board exactly; Tinker's next Offering doesn't raise their pool; Arcanist forecast persists; courier dossier lines at table open; embassy briefing line updates each turn and matches what the NPC then does.
2. Remaining Phase 4 art: portrait PNGs, table backdrops, chips/tweens presentation pass.
3. Tuning pass from playtests (stance weights, odds, pools, star thresholds).
