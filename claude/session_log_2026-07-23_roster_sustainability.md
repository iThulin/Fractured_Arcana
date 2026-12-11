# Session Log — 2026-07-23 — Roster sustainability: unlock enforcement, rotation, reprises, tranche-2 arcs, new companions

**Commit:** `7cd7be7`. Follows `claude/session_log_2026-07-22_companion_arcs_first_tranche.md`.
User concern: "will 16 companions sustain multiple playthroughs without arc-replay tedium?"

## The finding that reframed it

`unlockCondition` on companion JSON was **display text only — no code ever flipped
IsAvailable**. The recruitable roster was effectively the 5 starters, forever; the
other 11 were unreachable (the field's own comment: "gameplay logic in Phase 3",
never built). Also relevant: `MaxPartySize = 2` — headcount was never the
bottleneck; arc coverage and repetition structure were.

## What shipped (all four user-approved levers)

### 1. Unlock enforcement — `CompanionUnlocks.cs` (NEW)
`Sync(save)` runs on every campus RefreshAll, flips `IsAvailable` from real save
state, returns newly-available names (toasted "X can now be recruited"). Rules:
combat record (kael/sable 2, miro 3, corvin 4 × `deed:combat_won` — now recorded
in `EmitCombatDeed`), fenna = any building completed (`qe_building_completed`),
maren = 3 honored dead, ruslan = corruption anywhere, seraphine =
`qe_negotiation_deal`, ondrej = auto-SECONDED (recruited outright) when
`qe_archmage_united_aurel`. Grant-style stay encounter-driven: bram (new wilds
rescue encounter), isolde (court favor — still unwired, the one gap).
`unlockCondition` display text synced to the enforced rules.

### 2. Starter rotation
`SeedCycleRotation(save)` in `EnsureCycleWorld` (after EchoSeeder): of the 5
base-available starters, a cycle-seeded Fisher-Yates picks **3** present per
rendering (flag-gated once per cycle; never un-hires). Each run's hiring hall
differs.

### 3. Arc reprises (the anti-tedium mechanic)
`CompanionArcData.RepriseEncounterId` + tracker support: when
`ArcCompleteMetaFlag` is on the ledger (arc finished in ANY prior timeline) and
the arc isn't complete this cycle, the reprise supersedes the ladder — one
authored beat, any location, no party requirement, completes ALL stages at once
(`TryCompleteByEncounter` loops CompleteStage). Mission cards show
"✦ you have walked this road with them before — a reprise will serve" + Begin
button. All 8 arcs have authored reprises.

### 4. Tranche-2 arcs (8/16 companions now have arcs)
- **Maren Gravesong — The Longer Ledger**: corrects the guild's honored-dead
  ledger → records names as corruption un-writes them → reads every name aloud
  one evening. Remembrance: her own marginalia from a lost rendering.
- **Ruslan Vane — Nowhere to Send It**: the wage with no address → within sight
  of his corrupted village (second chimney from the well) → the campus fund
  builds roofs. Remembrance: the handshake he remembers making.
- **Bram Thistlewade — The Grove That Held**: recruit via new rescue encounter
  `cm_bram_rescue` (CompanionUnlock reward, surfaces in the mission pool as an
  ordinary encounter); arc = the grove that refused the blight → cuttings
  planted at the Second's edge → the second grove. Remembrance: the grove
  remembers you both.
- **Dagny Thornhelm — The Route**: the route she guarded twelve years → meeting
  the buyer (nobody is a villain; that was never the shape of the wound) → the
  Thornhelm Round, charted on the campus, unsellable. Remembrance: she has the
  words ready this time.

### 5. New companions (+4, roster now 20)
- **Odile Vantrec** (Fighter, guardian/duelist) — marshal of a fallen province;
  unlocks when any siege falls (`qe_siege_fell`).
- **Petra Quillane** (Arcane) — copyist who finds her own handwriting in books
  she never wrote; unlocks only when a prior timeline exists (LoopHistory ≥ 1)
  — a companion who cannot exist in a first rendering.
- **Harl Denner** (Ranger, marked/volley) — thirty-year warden of a sealed
  sanctum; unlocks when any fragment trial is passed.
- **Tamsin Greywood** (Fighter, duelist/reckless) — hedge-knight collecting
  stories; unlocks at 5 lore entries.
No arcs yet (future tranche); stats mirror class peers; empty card lists (torrin
precedent). **No portraits authored — check how/whether companion art is keyed
by id and whether a fallback renders.**

## Sustainability math after this pass
Party of 2 × rotation (3 of 5 starters) × 15 gated unlocks tied to playstyle ×
8 arcs (each 3 stages + remembrance variants + one-beat reprise on repeats) —
a favorite's story is 3 beats the first time, 3 *variant* beats the second,
and one beat forever after. 41 encounters in the mission pool.

## Remaining
- Arcs for the other 12: elara, fenna, isolde, kael, ondrej, sable, torrin,
  yara + the 4 new. (isolde also needs her court-favor grant wired.)
- Ripples + echoes content (still the biggest dormant machinery).
- SwayResistance tuning, resolution boss difficulty, walkable campus.
- **No compile run** (standing constraint) — user builds in Godot; this pass
  touched CompanionArcTracker/Data, QuestLogView, CampusScreen,
  ExpeditionManager, NarrativeEncounterLoader + new CompanionUnlocks.cs.
