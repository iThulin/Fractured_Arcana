# Session log — 2026-07-21 — Archmage dossier content pass (quest spec §4 wiring)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-fable-5.
**UNCOMMITTED** (6 files this batch; backups in `_to_delete/*.dossierbak`).
Implements the first slice of `docs/quest_system_narrative_spec_v1.md` §4 — the
dossier layer that finally SPENDS the `weaknessHints` authored in every archmage JSON.
Also ruled + recorded this session: **Remembrancer's Hall unlocks via the Moment
Eternal** (spec ruling #5; §5c + §9 updated in repo docs/ and project docs/).

## What was built
Permanent (EternalLedger) dossier flags per archmage — `dossier_<id>_met` +
`dossier_<id>_hint_1..3` — stamped by live play, surfaced as a new **"Dossiers"**
quest group whose cards render the revealed hint TEXT inline (gold), unrevealed as
"— an unrecorded weakness —".

- **Met** ("dossier opened"): seeing an archmage's own forces — a scout-report combat
  whose composition the archmage pool actually supplied, a patrol interception (fight
  OR compelled parley). Toast + quest-unlock diff (QuestNotifier pattern).
- **Hint reveal**: each field VICTORY over that archmage's forces reveals the next
  authored weakness hint, with a toast quoting it.
- **The Astrologer** (no patrols — his forces are the weather): dossier opens on the
  first witnessed corruption advance; each archmage lost to corruption (flip at
  level 3) reveals one of HIS hints. Silent stamps (strategic layer has no toast pipe).

## Files
- **`Scripts/Systems/Campaign/DossierService.cs`** *(new)* — static flag arithmetic:
  `MetFlag`/`HintFlag`, `IsMet`, `HintsRevealed`, `EnsureMet` (idempotent; filters ""
  / "wilds" / unknown ids), `RevealNextHint` (returns the revealed text or null).
- **`Data/Quests/dossiers.json`** *(new)* — 8 permanent quests, category "Dossiers",
  gated on `dossier_<id>_met` (locked = "❖ An archmage whose forces you have not yet
  crossed."), 4 objectives each (met + 3 hints), `rewardLore: dossier_<id>_complete`.
  Summaries written in each archmage's established voice (wenna/aurel/hess/joren/
  namer/conductor/engineer/astrologer).
- **`EncounterRouter.cs`** — new `SavedCombatArchmageId` (POI-combat attribution;
  patrol ambushes keep using `SavedCombatPatrolArchmageId`). Reset in CommitCombat,
  set AFTER it (the established patrol pattern).
- **`ExpeditionManager.cs`** — `_pendingCombatArchmageId` field; OpenScoutReport draw
  split (`archDef` captured so attribution exists ONLY when the archmage pool supplied
  the composition) + met stamp at scout time (seen ⇒ met, even on retreat); OnEngage
  sets router attribution post-commit; patrol ambush + parley branches stamp met; win
  handler (RestoreFromCombat) reveals the next hint with toast + quest diff; new
  `AnnounceDossierMet` helper (Snapshot → EnsureMet → toasts).
- **`CorruptionSpread.cs`** — Astrologer stamps in the AdvanceCorruption write-back
  loop (met on any advance; `RevealNextHint("astrologer")` on each archmage flip).
- **`QuestLogView.cs`** — "Dossiers" in the category array (shared by campus tab AND
  global overlay); dossier-card hint rendering via `ArchmageRegistry` +
  `DossierService.HintFlag`.

## Verify (static only — no .NET SDK, per practice)
Line-bounded string/comment stripper: all five .cs SELF-BALANCED on {}/()/[]
(ExpeditionManager delta exactly +5 brace pairs / +23 paren pairs = the authored
blocks). dossiers.json parses; per-quest invariants asserted (gate == first objective
flag, permanent, category, 4 objectives; ids match the 8 archmage JSON ids). Symbols
confirmed in-tree: `_toasts`/ToastManager, `QuestToastKind`, `ArchmageDefById` (5 refs),
`WeaknessHints`/`DisplayName` fields, `QuestNotifier.Snapshot/NotifyNew`,
`SaveManager.ActiveSave/MarkDirty`, QuestLoader globs all `Data/Quests/*.json`.

**In-engine confirm owed:** get intercepted by a named archmage's patrol → "Dossier
opened: The …" toast + "New quest" toast + card appears under DOSSIERS; win → hint
toast quoting the JSON text + gold hint line in the card; corruption tick → Astrologer
dossier appears in log; an archmage falls to corruption → his hint reveals; Shift-check
the global quest overlay shows the same group (shared renderer).

## NOT done / caveats
- **Dossier tier UNLOCKS (spec §4b — court shortcut, coercion discount, foreknowledge
  dialogue) not built** — there is no live resolution pipeline to hook yet
  (`SetDisposition` has no gameplay call sites). The flags are the substrate; tiers
  spend them when resolution mechanics land.
- Identify-pinned fights carry **no** dossier attribution (pin predates this pass;
  noted inline). Warfront siege fights attribute normally when the archmage pool
  supplies the composition.
- Parley-branch "dossier opened" toast may not display (immediate scene swap) — the
  stamp itself is safe; the quest card shows on return.
- 8 locked dossiers render as 8 rumor lines under DOSSIERS from run 1 — intentional
  (shows the collection's size), flag if it reads as clutter.
- Hint reveal order is fixed (authored order 1→3), one per victory, no dedup vs
  which units you actually fought.
- Uncommitted; `_to_delete/*.dossierbak` (4) await manual delete.

## Parked
Dossier tier unlocks (needs resolution pipeline) · `q_resolve_<id>` timeline arcs ·
co-conspirator bespoke dossier (needs intro encounter) · layer re-tag + Eternal/This
Timeline log regroup (spec §7) · Unfinished Business archive · quest event-source shim
(spec §8.1) · Remembrancer's Hall (build AFTER wipe/archive loop; unlock = Moment
Eternal per ruling #5).
