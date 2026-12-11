# Session log — 2026-07-31: Build Order v4 + negotiation queue closed

## Mandate
"Replace the stale roadmap with a current one, then close the negotiation queue."

## Context correction
`docs/build_order_v3.md` already existed and already declared `guild_expansion_action_plan.docx` superseded — but v3 was audited 2026-07-06, last touched 07-12, and is **61 commits / ~40 sessions stale** (it lists the entire overworld spell system as "Not started"; S1–S5 shipped 07-15/07-16). This session produced **v4**, not a first roadmap.

## Method
Bridge access to `D:\Development\Fractured Arcana` requested and granted (this session is bound to `desktop-2e3anmt` — the Windows box the 07-30 sessions could not reach). Repo inventoried directly at HEAD `331b910`. Four subagents digested ~105 project session logs and spec docs (07-09 → 07-30) into structured open-thread reports; findings then re-verified against the live tree rather than trusted from the logs.

## Prior queue — resolved
The 07-30 layout-final log's three next-session items:
1. **Verify on-disk = v6.3** — ✅ done. `git diff HEAD -- Scripts/Systems/Negotiation/` empty; `MakeTokenChip` count 0 (v6.3 marker); `PatienceFloorOverPool = 3` at `NegotiationTuning.cs:76`. v6.3 was already committed at `331b910`.
2. **Audit `Data/Negotiations/*.json`** — ✅ done, all 8 tables. Full table in `docs/build_order_v4.md` §8 and `docs/negotiation_v63_verification.md` §4.
3. **Commit** — ✅ already committed.

## Audit finding (negotiation tables)
Effective patience = `max(BasePatience, Resolve + Guile + 3)`. **No authored table is unwinnable.** The "Commander @4 / Survivor @3" cases the fairness pass was built to rescue were simulation constructs, not shipped data — the floor does real work on exactly two tables (Commander 6→7, Opportunist 6→8). Two watch items: **Opportunist is floored to 8, identical to Merchant**, erasing its impatience; **Survivor sits exactly on the floor at 6**, the tightest table in the game.

**No JSON changed — deliberately.** Those numbers were validated by a Monte Carlo (`negotiation_sim.js`) that is **not in the repo** and no longer exists; and this session has no Godot toolchain. Re-tuning validated balance data from static reasoning is the exact failure mode that produced the project's verification debt. Both questions are written as measurable playtest observations with the minimal one-value fix pre-identified for each.

## Deliverables
- `docs/build_order_v4.md` — replacement roadmap. §0 states the three structural facts; §1 full track status; §2 principles (v3's five + three new); Phases **E** (compile/verify/commit), **F** (the finale), **G** (content density), **H** (depth/polish); §7 scaffolding removal list; §8 negotiation audit; §9 risks; §10 next three sessions.
- `docs/negotiation_v63_verification.md` — consolidated checklist for every unplayed negotiation change since the v2 rebuild (layout, legibility, balance, table follow-ups, content gap, tooling regression).
- `docs/build_order_v3.md` — tombstoned in place with a supersession banner.

## The three facts that drove the plan
1. **The game cannot be won.** `CampaignState.AllArchmagiResolved()` — 1 definition, **0 call sites**. `CampusScreen` hardcodes `"ConvergenceDefeat"`. Fragment powers: zero references. Named "the next big build" on 07-23 and untouched for 8 days.
2. **~100+ files have never been compiled** (07-29 card/post-cast batch, 07-30 negotiation batch). Committed ≠ compiled ≠ played.
3. **Systems outran content ~10:1.** 100,779 LOC / 257 files / 26 subsystems, against 2 quest JSONs, 6 encounter files for 15 regions, 6 buildings, 8 negotiation tables. `PoiKind.Companion` is declared at `PoiKind.cs:55` and referenced **nowhere else** — companion-rescue POIs are dead enum despite companions carrying `unlockCondition: "Rescue: found at a companion POI in the wilds"`.

## Other verified-at-HEAD facts
177 cards (176 `ready`, 1 `wip` = `undertow`) · 84 units, **28 `debug_*`** · `dustreach_commander.json` still missing (fallback to `generic_merchant`, first logged 07-15) · boss encounters still hardcoded `"Brute"`/`"Wizard"` (14 hits) — enemy Step 3 unstarted · no `chassis` field in any unit JSON — U3f unstarted · `CampusHexGrid` **does** exist (2 files), resolving the 07-21 three-way doc contradiction.

## Owed to the user (bridge cannot do these)
- **`.git/index.lock` is present and cannot be removed over the bridge** (`rm` → "Operation not permitted"). It must be deleted by hand before the next commit. Created by a `git status` in this session — the standing "never run index-touching git commands from an agent session" rule from `HANDOFF_u3e.md` was violated; use `--no-optional-locks` (which this session switched to after the fact).
- Repo-root hygiene, also undeletable over the bridge: `src_s4_tmp.tgz` (728K), `_wtest_.tmp`, `build.log`, `FracturedArcana.csproj.old`, `FracturedArcana.csproj.old.1`.
- Working tree at session end: `M docs/build_order_v3.md`, `?? docs/build_order_v4.md`, `?? docs/negotiation_v63_verification.md`.

## Next
Phase E, item 1: Godot build of `331b910`.
