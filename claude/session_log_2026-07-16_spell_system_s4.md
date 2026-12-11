# Session Log — 2026-07-16 — Overworld spell system S4 (built; delivered DIRECT TO DISK via bridge)

Spec: `overworld_spell_system_v1_1.docx` §4a/§8a/§11/§14-S4. **The bridge fully recovered this session** — device_list_dir/stage/commit AND device_bash all worked. All 16 files were committed straight to the working tree with mtime guards, zero rejections; byte sizes verified against the bridge's own listing (the 7/12 truth rule). No zip.

Base = the user's working tree ON TOP OF `1caed08` (S3 commit) — the tree carried uncommitted check-resolution edits plus art-side work, so S4 was built from staged working copies, NOT from HEAD. S3 checks were resolved by the user before this session; leftover minor items deferred to the art pass.

## What shipped (15 modified + 2 new)

New: `Scripts/Systems/Overworld/Spells/SpellAcquisition.cs` (all acquisition rules + tuning knobs in one static class), `docs/s4_verification.md` (20 checks, 4 predictions).
Modified: OverworldSpellManager, OverworldSpellRegistry (Learnables()), GrimoirePanel, GrimoireState, ExpeditionManager, ScoutReportPanel, NarrativeEncounterData, NpcArchetype, NegotiationState, NegotiationManager, NegotiationContext, StrategicView, CampusScreen, arcanist.json (identify description de-stubbed).

- **Generals un-seeded**: GrimoireState defaults now empty. Existing saves grandfathered (ruled with user — seeded knowns load from the save file untouched; only new cycles start empty). Learnable pool = 8 school exemplars + 4 Generals = 12; registry count stays **36**.
- **Lore-POI drops** (§11): `EncounterChoice.SpellReward` authored seam + 30% bonus roll on any resolved Narrative POI against a terrain-flavored pool (Volcanic→ember_ward, Forest/Swamp/Marsh→thornwall, Ruins→pallid_bargain, Mountain/Hills→fulminant_charge/attuned_recall, Snow/Tundra→stasis_snare, Grassland/Road→beguile, ArcaneGround→ley_tap; fallback any unknown learnable). OnNarrativeCompleted now takes the hex terrain.
- **Negotiation tuition** (ruled with user: visible term, Cordial-gated): a "spell_tuition" DealTerm injected at table-open (Merchant/Scholar 75%, others 35%; stale term stripped first — loader caches shared instances). `DealTerm.SpellId` + `NegotiationState.GetSpellOutcome()` grants ONLY on DealAccepted ∧ Cordial; result panel says so either way ("offer dies with the tone"). Flows through NegotiationContext.SpellGranted → OnNegotiationReturned. Works for Parley-Compulsion tables too.
- **Speak with the Fallen**: 20% per cast also teaches (terrain-flavored at party tile).
- **Scrolls** (§8a): Scriptorium section on CampusScreen's Expedition tab (ruled with user — interim home, ungated per R6; campus rework moves it under Scribe's Tower/R8). Price = max(30, 25×EssenceCost) gold. Cast path: Grimoire panel Scrolls section → `RequestScrollCast` → `_scrollSpellId` flag → zero Essence INCLUDING corruption surcharge; consumed only on successful resolve (G5 — cancel/refuse keeps the scroll); once-per-expedition caps + contextual gates still bind (Retrace scroll can't break the G1 cap); Emulate not scribable; LastCastSpellId still set (Emulate may copy a scroll cast at cost+1).
- **Launch prep UI** (§4a): the deploy-confirm dialog on StrategicView (widened 560×430) gained a Grimoire section — innates line, companion-granted line (+1✦ / Adept waived), Prepared (k/N) toggle flow over KnownSpellIds with N = 2 (+1 Adept — Versatility's slot lands), sanitize pass (prepared ⊆ known, ≤N), scroll satchel summary. Persists via MarkDirty → Deploy's SaveIfDirty.
- **Identify implemented** (last unbuilt key): Tile targeting, valid = Revealed unconsumed Combat/Prison POI within 6. Rolls the encounter EXACTLY as OpenScoutReport (same archmage roll + pools), **pins it** in a static dict keyed by world "col,row"; OpenScoutReport uses the pin so the fight matches the vision (G5). ScoutReportPanel gained intel mode (`ShowIntel`: ARCANE SIGHT title, no Engage, Close, stored handlers NOT fired). Pins survive combat round-trips; cleared on fresh deploy + all three expedition-end paths; NOT serialized — app restart mid-expedition re-rolls (accepted limit, in code + verification doc P3).

## Rulings this session (all four asked, user took recommendations)

1. Tuition = visible term, Cordial-gated. 2. Scrolls = campus Expedition-tab Scriptorium, gold formula. 3. Un-seed = new cycles only, current save grandfathered. 4. Lore drops = authored seam + 30% bonus roll.

## Verification — ALL 20 CHECKS PASS (user, same day)

User ran `docs/s4_verification.md` and confirmed every check including all three exit criteria (#8 learn-persists, #15 zero-Essence scroll consumed, #18 identify pin). Cloud build was impossible this session (sandbox network fully dark — apt/nuget/pypi/npm all 403); compensations were a brace/string balance parse on every edited file, a JSON pool-integrity script, and cross-ref greps against a device source snapshot. NOT yet git-committed as of log time.

## S4.1–S4.2 — same-day iteration (user-driven, verified in play except final batch)

- **S4.1 Grimoire detail card** (GrimoirePanel): native tooltip REMOVED; hovering any spell/scroll row opens a fully opaque card to the panel's right (bottom-aligned sibling on the HUD canvas, MouseFilter Ignore, freed in _ExitTree): name (magnitude tint), school·category·magnitude (+innate/once tags), live cost breakdown (tax + surcharge), full wrapped description, block reason on disabled rows. Constants: DetailGap 8 / DetailWidth 340. HUD bg alpha forced to 1 — follows art-pass palette.
- **S4.2 road safety** (ExpeditionManager, user ruling): steps along a ROAD EDGE (or vestigial Road tile) pay NO terrain-hazard drain and NO supply-leash drain ("the road bears your supply"); corruption drain deliberately still applies (G4). Early-game lone-wizard exploration fix; step-cost road discount already existed. User: traversal now feels right. Dial-back option if too generous: roads reduce leash by 1 band instead of zeroing.
- **S4.2 Grimoire overflow**: spell list wrapped in a ScrollContainer clamped to 55% viewport height (MaxListViewportShare) — debug's 36 rows scroll; wheel-over-panel now scrolls the list, not the camera zoom.
- **S4.2 hover-through-UI**: per-frame MouseIsOverUi() in PositionTooltip — GuiGetHoveredControl + rect fallbacks (_uiHoverBlockers: stat panel, Grimoire, ledger panel/buttons, extract/return, scout+narrative panels, info label) + top-bar strip (mouse.Y ≤ HudManager.BarHeight). Tile readout never prints through UI.
- **S4.2 settlements visible afield**: POIType gains Settlement/Seat (APPEND-ONLY — debug int casts), drawn as a larger GOLD DIAMOND vs the small POI hex, fog-gated as usual. `StampCivicPois()` in ExpeditionManager stamps world Settlement/Seat POIs onto loaded hexes after Build and after every slide (never overwrites encounter POIs) — chosen over editing WorldWindowBuilder because the bridge could not serve a trusted copy (see incident). Hover names them; Arcane Literacy adds "trade · staging"/"a seat of power". OnPartyArrived ignores them (no switch case) — visual only; staging grants unchanged.

## INCIDENTS (bridge; read before next session)

1. **Bridge file tools wedged AGAIN mid-session** (S3 pattern: get_device_info registered, file tools absent) right when S4.2 needed WorldWindowBuilder — recovered ~1h later when the user re-added the folder. Interim zip delivery went badly (below). Lesson stands: package zips only as last resort, and prefer per-file bridge commits the moment tools return.
2. **device_bash tar/reads are UNTRUSTWORTHY**: a tarball made via device_bash silently truncated WorldWindowBuilder.cs (7,145 of 11,397 bytes) and OverworldMovementCost.cs; later device_bash stat showed IMPOSSIBLE states (S3-era and even 7/12-era file sizes alongside today's files) while the bridge LISTING showed the true (current) state. Reconfirmed truth ranking: device_list_dir/stage/commit sizes ≻ git object store ≻ device_bash file reads. Also: device_bash mkdir/mv now fail with spurious "No such file or directory" in this repo.
3. **Zip extraction mishap (user-side)**: of the 4-file S4.2 zip, only ONE file reached disk — OverworldHex.cs content saved under the WRONG NAME at `Scripts/Systems/Overworld/GrimoirePanel.cs` (browser save-as filename reuse), duplicating class OverworldHex → 60 compile errors. Fixed by re-committing all four S4.2 files over the recovered bridge (byte-verified) + user manually deleting the stray `Overworld/GrimoirePanel.cs` (+ .uid) — the bridge cannot delete files.

## Repo warnings for the user (cumulative)

- Delete: stray `Scripts/Systems/Overworld/GrimoirePanel.cs` + `.uid` (incident 3 — REQUIRED for a clean build; may already be done), stale `.git/index.lock` (if no git process running), `src_s4_tmp.tgz` at repo root, `_claude_tmp/` (7/15 extracts), possibly `_wtest_.tmp` and an empty `_to_delete/` if it exists.
- Working tree still interleaves the user's pre-S4 mods with S4/S4.1/S4.2 — not separable by file list; commit as the user prefers.

## Tuning watch

SpellAcquisition constants: 30% narrative / 20% speak-fallen / 75%-35% tuition offer / scroll gold max(30, 25×cost). Road-leash exemption generosity (dial-back = 1-band reduction). Grimoire panel P1 height concern superseded by the scroll clamp; deploy-dialog size P2 still open. Supply HUD readout shows positional band even while a road carries you — make road-aware if it confuses in play.

## Next

- **S5** (last phase this cycle): SpellcraftAid/Transgression echo emission through CouncilEcho with §6a routing (call sites in OverworldSpellManager's resolution step — the witness stub prints there today), toasts, tier-3 corrupted-cast deterministic exposure event (R15), Parley Compulsion end-to-end echo semantics (Cordial cancels in flight), True Names negotiation pre-read. Exit: Overt necromantic cast in kingdom territory lands on the Court Wizard at next lunation, traceable in the Herald's Report.
- Identify pin serialization only if P3 bites. Grimoire collapse-to-icons polish still pending from S2. Settlement hexes: consider an on-arrival interaction (market? rumor?) when the campus/economy rework lands — today they are visual only.
