# Systems audit, 2026-11-09

Audited: `iThulin/Fractured_Arcana` at `f055aa5` ("Elementalist initial card expansion", 2026-11-09), read against the project's specs, session logs and rulings. Static analysis only: nothing was compiled or run. Reference counts are name-based, so "never called" means "no other mention of that name anywhere in Scripts or Scenes".

Asked (Magos): which files and systems are half-built, or not needed in the final game, so the systems work can be closed before art and UI.

---

## 0. The answer, and the case against the premise

The premise was "a bunch of files and systems that are not needed". The code says otherwise. There is almost no dead code:

| Measure | Result |
|---|---|
| C# | 566 files, 240,427 lines |
| Types nothing references | 9 of 1,221 |
| Methods nothing calls | about 107 of 6,500 (about 810 lines) |
| Card effects a card uses but no code registers | 0 |
| Registered effects no card or unit uses | 27 of 291 |
| Cards | 247, all parse; 241 ready, 6 wip, 0 stub |
| TODO / FIXME in code | 5 / 0 |

Deleting everything provably dead removes under 1% of the codebase. Confidence: high.

The real problem is the opposite of dead files. **Nothing has been retired.** The strategic layer has been redesigned four times since July (2D region map, expedition window, bastion plus field party, provinces), and each redesign was built on top of the last one, which stayed live. On top of that, five rulings from October and November were never built, so the code still plays the design they replaced. The feeling of "half-implemented and unneeded" is accurate, but it lives in running code, not in orphan files, and no file sweep will fix it. It takes three decisions (section 6).

"Finishing up the systems work" is not where this is. Three structural questions are open, and each one reshapes content that is being written now: how the map is explored, how a timeline is lost, and where the wizard stands. Confidence: high.

---

## 1. Where the code is

| Cluster | Lines | State |
|---|---|---|
| Combat engine and terrain | 62,400 | The most finished part. Played. |
| Card effects, loader, UI | 24,500 | Sound. Four schools reworked, four not (section 2). |
| Tile-scale expedition (ExpeditionManager 9,494; ExpeditionWindow3D 3,881; 2D grid, tokens, fog, anchors, camp sight, leads) | about 21,500 | Live, and ruled for partial retirement (X1, X2). Retirement not built. |
| Provinces layer (11-03 to 11-07) | about 16,500 | Compiles, asserts pass. Never played. Mostly on unruled defaults. |
| Field parties, postings, vocations, signatures, lens | about 7,700 | Live. Partly superseded by A1 and by provinces. |
| Courts, council, Veiled Concord | about 7,900 | Built. C5 and C6 leftovers. |
| Negotiation (v3.6, parley deck) | 6,600 | Confirmed working 09-21. Small legacy residue. |
| Prologue, Standing Orders, chronicle, Register | 10,100 | Chapters I and II play. III to V frozen. |
| Campus | 11,100 | Live. The standalone screen is "retired" and still load-bearing (3.4). |
| Asserts and dev tools | 11,100 | Healthy. Two Python tools have rotted (section 5). |

---

## 2. Rulings the code does not implement

These matter most. Content built or tuned now is built against the old design.

**2.1 The wizard leads the field (A1, ruled 2026-10-12). Not built.** `Administrator.cs` still runs the September model: on a field party's dive the wizard stays at the campus unless summoned for 5 splinters and 2 days, and the combat log says "The wizard directs from the campus". `CarriesWizard` exists only as a private helper in `ChronicleScheduler` whose own comment reads "Until A1's CarriesWizard flag exists". `SignatureService` and `CombatManager.RemoteCast` are the pre-A1 versions. None of A1's six build steps has landed. Confidence: high.

**2.2 Adept (ruled 2026-10-02). Not built.** `EncounterRouter` still applies the July ruling: the Adept never drafts and gets doubled splinters. No Breadth engine exists, and card data has one `school` field, so there is no Fundamentals / Adept-only split. Confidence: high.

**2.3 Druid (2026-10-02). Half built.** Deterministic growth and its forecast are in. The woad warband, Samhain, Imbolc, Ríastrad and Deadwood appear nowhere in code or cards. Confidence: high.

**2.4 Necromancer (2026-10-02). No trace.** No code cites the spec and no raise-an-enemy effect is registered, so "raised enemies keep their own attack and intent" is unbuilt. Confidence: moderate (card text may have been reworded without a code change).

**2.5 Tinker (2026-10-02). Partly built.** Traps are retired and the Conduit network exists. Construct parts were not found. Confidence: moderate.

**2.6 Standing Orders chapters III to V (O4 to O6). Frozen since 11-03.** The quorum, the doorway and the adoption can be completed only with the debug button; the file notes "the founding's end state is O6's to add". This is the chapter that explains persistence to the player, so the first-cycle arc currently has no ending.

**2.7 The stride's retirement (X1, X2, provinces section 10). Not built, and blocked.** It waits on the Resolve from Camp A/B, which has not been run. Two A/B switches (`DebugResolveFromCamp`, `DebugClassicExploration`) are threaded through nine files in the meantime.

**2.8 Smaller.** Troops fight only in the castle defence (PV7c unbuilt: deploy cards, sieges, fronts). PV8a-2 and PV8b unbuilt. Every capital province is named "Crownland" (PR1). School seats: one of eight exists (Crucible of Storms).

---

## 3. Superseded and still live

These are the real "not needed in the final state" candidates. None can be deleted today, because each still carries something.

**3.1 Tile-scale exploration, about 21,500 lines.** X2 ruled the 3D window the wrong tool for the wide map, and the provinces spec's table says the stride becomes "sites in the 3D window; the wide map is crossed by marching". Today it is still the only road from the map to a fight or a parley: `ExpeditionManager` and `EncounterRouter` are what launch `Battlefield.tscn` and `NegotiationScene.tscn`. The 2D map also still runs underneath the 3D window (the code says so at ExpeditionManager line 1298), six weeks after the ruling that the 2D map is no longer used. This is the single largest carve in the project, and it cannot be scoped until the A/B is played.

**3.2 Two castle movement models.** `CastleMarch` (flat cost to a staging point) and `CastleHops` (the province graph) both exist, joined by "worlds without provinces keep the old flat march". Every world gets provinces on load (`ProvinceBuilder.EnsureBuilt`), so the flat branch is unreachable in play. Confidence: moderate.

**3.3 Staging points, postings and overruns.** The provinces spec says held provinces replace staging points and that overruns become influence loss. `StagingPoint` is still referenced in 27 files; `FieldPostings` (1,455) and `PostingThreats` (320) still run on the tick. There are now six separate sources of "something attacks you" (CastleThreats, SortieThreats, FieldThreats, PostingThreats, the Keeper, a front reaching the camp). That is too many for a player to read. Confidence that consolidation is needed: moderate, pending play.

**3.4 The standalone campus screen.** Comments in three files call it retired. It still owns the cycle-end ritual: the school picker and `BeginNextCycle` live in `CampusExpeditionPanel` and `CampusScreen`, and the Conjunction's "Let It Unmake" changes scene to it. It is also entered from the prologue and the pause menu. Retiring it means moving the most important transition in the game first.

**3.5 The supply-cache overseer.** The verb was retired on 09-24. `ShowOverseerPicker` (94 lines) is dead, but `OverseerCompanionId` is still read in six files.

**3.6 Castle modules.** Eight data files. By the 11-03 review's own table, none serves the font or the claim (the castle's ruled identity), one serves the retired scout role, and two are priced in stride fuel.

**3.7 The 2D strategic renderer.** `StrategicView` keeps the MultiMesh tile, POI, settlement and border layers for "Standalone/debug" only. A few hundred lines in a 7,598-line file.

**3.8 Negotiation residue.** `NegotiationDragDrop.cs` (218 lines) is unreferenced; `NegotiationState` has eight dead forecast helpers; `NegotiationBarks` has six dead lines; `NegotiationTuning` keeps "legacy token economy" constants.

---

## 4. The time loop and meta-progression

It is more built than "not figured out at all", and the memory of it being inert is out of date. What exists and is wired:

- `SaveManager.BeginNewCycle` (archive, sweep, reseed) and `ContinueCampaign` (keep the timeline, next year), with `CampaignEscalation` (+8 corruption on every land tile and +10% region enemy difficulty per continued year).
- The Conjunction gate with its three states, and the Convergence as the finale once every seat is resolved.
- The draft pool reads `UnlockedCardBlueprintIds` and excludes Legendaries (`CardDatabase.GetDraftChoices`).
- School mastery, Regalia with carry slots, Declaration and the discipline exam, library commissions, minting, marginalia, card mastery.

What is missing is the part that makes it a loop:

**4.1 A timeline cannot be lost before the Convergence.** A lost fight returns to the map with "The castle withdraws". `BeginNewCycle` has exactly one caller, reached only from the Conjunction. `"CorruptionLoss"` exists as a string in two comments and one flavour table; nothing produces it. The persistence model (section 6) rests on corruption "eventually forcing a loss" so that Continue is a gamble. In code corruption has no terminal effect, so Continue is free: hold the timeline, take +10% enemies, repeat. Press-your-luck with no way to lose is not a choice. Confidence in the facts: high. This is one ruling, and it is the first thing to decide.

**4.2 The first cycle never explains persistence** (2.6).

**4.3 The finale is thinner than its state.** `ConvergenceState` carries `FrontAssignments`, `Morale`, `InvocationsRemaining`, `FragmentInvocationsRemaining` and `MirrorBeatPlayed`; nothing reads or writes any of them. Confidence that a multi-front finale was specced and not built: moderate.

**4.4 Ghost fields on the permanent save.** No reader and no writer: `EssenceBalance`, `LifetimeEssenceEarned`, `BeaconValue`, `BeaconThresholdsCrossed`, `CyclesCompleted`. Written and never read: `LoopRecord.ResolutionPath`, `LunationsElapsed`, `RunsCompleted`, `EssenceEarned`. The file header still names `DeedLedgerService` and `AssaultDirector`, which do not exist. The eclipse API on `CalendarState` (four methods, a list, a class) is dead; `BeginNewCycle`'s comment still promises "trace-back eclipse scheduling on losses". Either these are a planned Essence and Beacon economy, or they should go. They are in the one file whose schema is expensive to change later.

**4.5 Escalation touches only region encounters.** Shard guardians and archmage groups keep authored difficulty. Fine as a ruling (R-F1), untested as a curve.

---

## 5. Provable dead weight and tool rot

Small, safe, about an hour:

- **Tombstones** that say "safe to delete": `TilesetManifest.cs`, `TilesetRegistry.cs`, `HexGridManager.Props.cs`, and `Data/Tilesets/default_tileset.json`, which only they mention.
- **Unreferenced types:** `DualCardData` and the `CardData` class it uses (keep the enums in that file), `EncounterContext` (keep `EncounterContextCarrier`), `NegotiationTokenChip`, `NoOpEffect`, `StatusApplyEffect`, `AlwaysCondition`, and the enums `Controller`, `ItemUnitClass`, `SiegeVector`.
- **`WorldDebug.cs`** (363 lines): no caller. Keep only if you still run it by hand.
- **Largest dead methods:** `StrategicView.ShowOverseerPicker` (94), `CardUpgradeApplier.BuildUpgradedCard` (73), `HexGridManager` ridge, basin and hill generators (60), the `CalendarState` eclipse API (47), `CardDatabase.BuildWeightedDeck` (27).
- **27 orphan effect registrations.** Several belong to cards already ruled away: `ragnarok`, `imbue_all_tiles_random` and `elemental_convergence` (random elements ruled deterministic), `summon_living_spell` (Living Spell to be reworked), `dominate`, `place_glyph`, `bind_card`, `rewind_last`.
- **Other ghost state:** `CampaignState.Sentiments`, `GlobalStepCount`, `CorruptionTickInterval`, `LastCorruptionTickAt`; `CouncilState.PendingInterjections`; `GuildSaveData.CharterAlignment` and `FragmentProgress` (under a "Phase 3+ stubs" banner); `BuildingDefinition.IsUnlocked`, `UnlockRequirement`, `MaterialsCost`; retired enum members in `ItemDefinition`.
- **Named in code as waiting:** the Auction House (corrupted archmage relics cannot be granted without it); guild-owed favors (the decay logic runs, nothing mints one); `EncounterRouter.SavedStrideAmbush` ("inert until F6 ships").

Tools and documents:

- `tools/verify_content.py` reports 6 errors. Three are false: it does not know `excludedFlag`, which `NarrativeEncounterData` has. Three on `ripple_borrowed_overheard` need a look.
- `tools/verify_flags_and_quests.py` crashes on start: its regex no longer matches `QuestLogView`.
- `tools/verify_negotiations.py` passes, with two warnings: the Elementalist and Tinker parley sets have no Hold or Draw card.
- `README.md` describes Phase 3, one playable school, six schools, and a campus entry scene. All four are wrong.
- Project knowledge is at 1.82 MB of 2.00 MB with 418 docs. A few more session logs and it stops accepting writes. Roughly 250 of those docs are session logs older than the systems they describe.

---

## 6. What to do, in order

1. **Run the Resolve from Camp A/B** (two lunations each way). It has blocked the largest decision in the codebase for six days. Until it is run, 21,500 lines cannot be scoped.
2. **Rule the loss condition** (4.1). One decision. Then build Standing Orders III to V, which is where the player is told the rule.
3. **Build A1 or reverse it.** It changes who is on the board in every field fight. Card balance done before it is partly wasted.
4. **Play the provinces test plan.** PR61 to PR98 are built on defaults nobody has ruled. Expect to cut, not tune: six threat sources and six troop lines that fight in one battle type is more than the layer has earned.
5. **Finish class identity for Adept, Druid, Necromancer and Tinker before writing expansion cards for those four.** Otherwise those cards get written twice. Elementalist, Chronomancer, Enchanter and Arcanist are safe to expand now.
6. **Then carve:** the stride, the flat march, staging points, the overseer, the 2D renderers, and move the cycle-end ritual off the old campus screen.
7. **The hour of deletes in section 5**, and prune the project docs before the cap is hit.

Only after step 6 is "systems done" a true statement.

## 7. Limits of this audit

- No compile and no run. A method reached only through a Godot signal wired in the editor by a different name would show as dead; scene files were included in the search to reduce that.
- Data files loaded by directory scan (items, maneuvers, negotiations) cannot be judged orphaned from references alone and were not.
- Balance, feel and content quality were not assessed.
- The clone was shallow, so nothing here rests on history.
