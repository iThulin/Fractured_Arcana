# Session Log — 2026-07-22 — Companion arcs: delivery seam + first four arcs

**Commit:** `8f02bd9` (follows the Step 9 session, same day — see
`claude/session_log_2026-07-22_step9_campus_combat_roundtrip.md`)
**Spec:** `docs/quest_hooks_compendium_v1.md` §3 (companion arc hooks) + §7 Step 7 framework.

## Why a delivery seam was needed

Step 7 built the arc framework (data, loader, tracker), but `GetStageEncounterId`
and `CompleteStage` had **zero call sites** — arcs could be defined and listed in
the quest log, but no stage encounter could ever fire or complete. This session
built the seam on existing machinery:

- **CompanionArcTracker** — new encounter index (stage + remembrance ids →
  companion), `IsStageEncounter`, `StageEncounterEligible(encounterId, save)`
  (pick-time gate: recruited, prior stages done, party present when required,
  correct remembrance variant), `TryCompleteByEncounter(encounterId, save)`
  (advances the arc when a stage encounter resolves; returns refreshed status
  for toasting), `ClearEncounterIndex()` test hook.
- **NarrativeEncounterLoader** — `LoadForRegion` now includes a
  `companion_missions.json` pool; `PickRandom` gates arc encounters via
  `StageEncounterEligible` and **prioritizes eligible arc beats** over ambient
  content (you brought the companion on purpose — the loom answers);
  `FindMissionById` for campus launches.
- **QuestLogView** — `BuildInto` gained an optional
  `Action<CompanionArcStatus> beginMission` callback; mission cards for
  campus/any-located stages render a "Begin at the campus" button when a host
  supplies it (the global overlay stays read-only).
- **CampusScreen** — passes `OnBeginCompanionMission` (resolves the stage
  encounter id campus-side incl. remembrance variants, launches on the campus
  narrative host); `OnCampusNarrativeCompleted` calls `TryCompleteByEncounter`
  + toasts. **ExpeditionManager.OnNarrativeCompleted** does the same
  expedition-side.

Recruitment note: these four are roster companions (recruited with gold on the
Companions tab), and the tracker's `IsRecruited` reads the roster first — so no
recruit encounters were needed; `recruitFlag` left empty by design.

## The four arcs (Data/Companions/Arcs/ + Data/Encounters/companion_missions.json)

Archetype mapping from compendium §3 onto the existing roster:

| Companion | Arc | Archetype | Stages (location) | Remembrance variant |
|---|---|---|---|---|
| **Wren Holloway** (Adept, washed out of 3 specializations) | The One Who Wasn't There | 3.1 Serren | The Third Room (expedition, party) → Through the Edge (campus) → A Fourth Specialization (campus; sets `campus_wren_room_chosen`) | Stage 1: you already know about the thesis |
| **Corvin Ashdown** (deserter, forty words a lunation) | Borrowed Words | 3.2 Vael | The Fights He Won't Fight (exp, party) → What the Cell Kept (exp, party) → The Sentence, Finished (campus — the relapse beat, borrowed diction) | Stage 3: interrupt the relapse before it lands |
| **Miro Fletch** (curious apprentice) | The Recurring Dream | 3.3 Imre | The Notebook (any) → The Question No Native Asks (exp, party) → Choosing to Matter (campus gate post) | Stage 2: answer before he asks |
| **Seraphine Duskwell** (traded across a table in a bargain) | The Terms of Transfer | 3.6 Ashwell-flavored | The Audit (exp, party) → The Original Instrument (exp, party) → Renegotiation (campus) | Stage 2: she leads, and asks how the other her took it |

Flag conventions per §6: `arc_<name>_<n>` timeline completion flags,
`remember_<name>_<n>` Eternal remembrance flags, `arc_<name>_complete` +
`remember_<name>_arc_complete`, `hall_anchor_<name>` for the Hall. 16 encounters
total (12 stages + 4 remembrance variants), all choices completing (arcs are
scenes, not tests); a few carry `loreId` unlocks.

All JSON cross-validated (stage ordering, every encounterId + remembrance id
resolves, schema fields match CamelCase deserialization). **No compile run** —
same constraint as the whole session; user builds in Godot.

## How to verify (~5 min)
1. Build. Console on campus should show `CompanionArcLoader: loaded arc for …`
   once the Quests tab opens (4 arcs).
2. Recruit Wren/Corvin/Miro/Seraphine (Companions tab) → Quests tab shows
   COMPANION MISSIONS with their stage-1 cards; Miro's "The Notebook" (location
   any) has a **Begin at the campus** button.
3. Begin Miro's Notebook → campus narrative panel → any choice → toast
   "Miro Fletch — \"The Recurring Dream\" advances (1/3)".
4. Take Corvin in the party on an expedition → first narrative POI should
   strongly prefer "The Fights He Won't Fight" (arc priority) → resolve →
   toast; without him in party, the encounter never appears.
5. Complete an arc → "… complete." toast, RenownAnchor recorded, Hall fields
   ready for the Remembrancer's Hall integration.
6. Next cycle (unmake): completed stages' `remember_*` flags persist → stage
   replays use the remembrance variants (e.g. Corvin's relapse interrupted).

## Remaining (updated)
- Arcs for the other 12 companions (same pattern; maren_gravesong — she records
  the names of the dead — is the natural HonoredDead-reader arc next).
- Ripples + echoes content (`ripples.json`, echo encounters) — machinery still
  content-less.
- SwayResistance tuning, NegotiationDeal/Walkaway raising, resolution boss
  difficulty, per-archmage coerce leverage flags, walkable campus.
