# Session log — 2026-09-16 (later) — Negotiation v3 "The Ledger" built into the Godot project

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`, base commit `43ce7bb` (tree was clean). **All files written to the working tree via the device bridge; UNCOMMITTED; UNBUILT** — no .NET SDK on mac-lan and none reachable from the cloud container (dot.net, NuGet and apt all blocked), so verification was static. **Godot build is the gate.** Spec: `docs/negotiation_ledger_spec_v1.md` (as-built deltas recorded at its top).

## Rulings taken on the spec's four open questions (user said "ready", defaults applied)
1. Credit shown as a band ("in your debt" / "square"); Embassy tier 2 shows the number.
2. Refused clauses stay refused for the table.
3. Survivor exploitation stays an authoring matter (negative rep on exploitative asks); no rule.
4. Portrait is a layered rig, not a 36-PNG stance sheet.

## Files (13 C# / tools, 24 JSON)

**Rewritten (complete drop-ins, Claude-authored):**
- `Scripts/Systems/Negotiation/NpcArchetype.cs` — v3 model: `Clause` (+ `ClauseSide/Kind/State`, `CounterStyle`, `NegotiationMood`), `LegacyDealTerm` (shim parse only), `NegotiationEncounterData` (`startingGoodwill`, `counterStyle`, `distrustsSchools`, `confidence`, `clauses`), `ArchetypeBehavior` tables (§5a/§5b/§5c, charm gain, press cost, argue strength, `SweetenerClause`). `TensionZone`, `NpcStance`, `NpcResource`, `DealTerm` are GONE.
- `NegotiationTuning.cs` — every v3 constant.
- `NegotiationState.cs` — the ledger engine: Ask/AcceptCounter/DeclineCounter/Concede/Probe/Argue/Charm/Press/Offer/Demonstrate/CallIn/Wait, reactions with honest bands, mid + final demand beats (Opportunist visible twist), grievance-gated squeeze, goodwill-0 collapse, par brute force + par-relative stars, school moves re-targeted, Chronomancer rewind snapshot, courier/war-room/chronicle/dossier hooks, outcome getters for every reward verb. `OnReaction` event feeds the UI's FX; `NegotiationLogKind.NpcLine` added.
- `NegotiationBarks.cs` — reaction-band bark tables per archetype, beats, squeeze, collapse, player spoken verbs; `ContinuityLine` and `SchoolMoveLine` kept verbatim.
- `NegotiationManager.cs` — slip-as-verb UI (THEY HOLD | THE LEDGER | YOU HOLD), token chips on the table with targeting modes, one button per selected slip, FX tweens per the spec's contract, counter/squeeze/receipt modals, animated portrait wiring. **All integrations preserved**: court-standing goodwill, Beguile (+goodwill), §6b/§6c/§6d chronicle, tuition injection (Warm-sealed clause), supply-cost strip, supply-lines intel clause, C5 patron token, dossier seam, Courier/War Room/Embassy hooks, §6a Regard at table, `DealRecord` + deeds + five-star renown, telemetry, `EncounterRouter` return, escalation flag.
- `NegotiationPortrait.cs` — rig (`NegotiationPortraitRig`, top-level): head/hair/brows/eyes/mouth layers from `Assets/Portraits/Negotiation/{archetype}_{layer}.png` with procedural fallbacks; expression (brows + resting mouth), typed line with mouth flap, blink timer, synthesized archetype voice via `AudioStreamGenerator`. `VoiceEnabled` flag.
- `NegotiationContext.cs` — `FuelDelta` (was `StepsDelta`), `ChartRadius`, `RevealPoiKinds`, `AnchorHere`, `SafeConductSteps`, `LoreUnlocks`; `SetResult` extended.
- `NegotiationEncounterLoader.cs` — v2→v3 `MigrateLegacy` shim with a `PushWarning`; per-table clone kept.
- `NegotiationTelemetry.cs` — new file `negotiation_telemetry_v3.csv`, v3 columns.
- `tools/verify_negotiations.py` — rewritten for the v3 schema; derives enums/fields/archetype tables from source; runs the par solver per table. **Passes: 0 errors, 0 warnings on all 24 tables.**
- `tools/convert_negotiations_v3.py` — NEW one-shot converter (legacy terms → clauses + archetype-flavoured augmentation + balance tweak table + hand-authored jade_coast_merchant / generic_idealist). Needs the pre-v3 files in a `legacy/` folder (recover from git).

**Surgical patches (developer's files, exact-match):**
- `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` — `OnNegotiationReturned`: `StepsDelta`→`FuelDelta`, then `ApplyNegotiationMapRewards(hexCoord)` (NEW: chart via `SpellChartHexRadius`, reveal via NEW `RevealPoiOfKind` = the chart-packet path, anchor → `Grimoire.DealAnchors` + waystation marker, safe conduct → `SuppressAllPatrols`, lore → `UnlockedLoreEntries`); `SupplyDistanceAt` and `OnSupplyAnchor` count `DealAnchors`.
- `Scripts/Data/SaveState/GrimoireState.cs` — `DealAnchors` list (additive; cleared in `BeginExpedition`). One save-graph addition.

**Data:** all 24 `Data/Negotiations/*.json` rewritten in v3 form (every table ≥4 clauses a side; par +5..+13; naive take-all/give-all always below par). Original v2 files are in git history only.

**Untouched:** `NegotiationDragDrop.cs` (chip widget reused as-is), `DealRecord.cs` (`Zone` now carries the Mood name), `tools/negotiation_squeeze_sim.py` (v2 sim, now stale — delete or ignore).

## Static verification done
- Bracket parity (interpolation-aware) on every file: clean.
- Cross-reference of every `_state.*`, `NegotiationBarks.*`, `NegotiationTuning.*`, `ArchetypeBehavior.*`, `_portrait.*`, `NegotiationContext.*`, `ReactionKind.*` used vs defined: clean.
- Repo-wide grep for dead v2 symbols outside the Negotiation folder (`TensionZone`, `NpcStance`, `DealTerm`, `StepsDelta`, `OnStanceChanged`…): none.
- `verify_negotiations.py` on-device: 0/0.
- Par for the two canonical tables matches the spec (9 / 9).

## Known risks (things the compiler will tell you first)
- `NegotiationPortrait.cs`: `AudioStreamGenerator`/`AudioStreamGeneratorPlayback` API and `DrawSetTransform`/`DrawArc` signatures — written against Godot 4.2; if 4.3+ complains about `DrawArc` args, swap to `DrawCircle(..., filled: false, width: 2f)`.
- `NegotiationManager.cs`: `Callable.From(PlayPendingFx).CallDeferred()`; `MakeColumn(..., out _)`; tween on container-managed `position` (transient, harmless).
- `NegotiationState.Emit` has two overloads `(kind, band, params string[])` and `(kind, band, int from, params string[])`; all call sites are positional.
- JSON: `side`/`kind` are written capitalized (`"Theirs"`, `"Gold"`); `JsonStringEnumConverter` reads case-insensitively anyway.

## Playtest checklist
1. Open any negotiation POI. Three columns render; portrait rig draws (procedural face), opening line types out with the voice. Toggle the voice off in code (`VoiceEnabled`) if it grates.
2. Click a THEY HOLD slip → one button "Ask for it". Ask something cheap first (agree bark band 0). Ask something dear (counter modal or refuse; refuse dims the slip and marks it "refused").
3. Click a YOU HOLD slip → "Give it". Concede something they value ≥3 → goodwill cell animation + "generous" line.
4. Click Insight → highlighted slips; click one → violet glow, ◉ N pip appears.
5. Persuade a theirs slip → amber shiver, ◉ N↓. Persuade a rider → struck.
6. Intimidate → table shakes, grievance line appears under the bark; the hint names the squeeze target. Shake hands → squeeze modal with shown odds and cause.
7. Bring a Necromancer to `generic_idealist` (Sister Maretta): grievance from table-open (creed clash).
8. Warm close (Charm ×2 on an Idealist + a generous concession): sweetener clause appears in the receipt; `confidence` line (where authored) is spoken at the Warm moment.
9. Sign a table with `chartRadius` / `supplyAnchorHere` / `safeConductSteps` clauses → return to the map: "The deal reaches the map: …" toast; supply readout changes near the hex; patrols stand down.
10. Hall of Records shows the deal with `Zone` = Warm/Even/Cold and `Score` = surplus.
11. Run `python3 tools/verify_negotiations.py` after any JSON edit.

## Next
- Godot build → fix whatever the compiler names → in-game pass over all six archetypes → tune `NegotiationTuning` and the per-table `npcValue`s from `negotiation_telemetry_v3.csv`.
- Content pass: a few migrated clause texts still say "steps" / "3 hexes" (legacy wording); the `confidence` lines could use a spoken-voice rewrite.
- Art: 6 rigs × 9 layers per the contract in `NegotiationPortrait.cs`; real VO stingers for opening/walkaway/accept/squeeze only.
- `tools/negotiation_squeeze_sim.py` is v2; retire it.
