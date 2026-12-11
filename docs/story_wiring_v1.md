# Story wiring v1: C1, C2, C5, C6, C7 and the C3 pin

**Status:** Draft for review, 2026-10-14. Read against `main` at `ac7ad6d`. The engine work the story packages need, in one place: C1 (the chronicle scheduler) and C2 (the Ceremony Hall), moved here from the Part I doc, and C5 (seat arcs), new with Wenna's arc. C3 (the archmage fields and the traitor pin) and C4 (the prologue director) stay in `docs/main_story_outline_v1.md` and `docs/prologue_script_v1.md`, except the two lines of C3 the seat arcs read, which are specified here.

**Updated 2026-10-14 for task 9** (the other six seats, `docs/archmage_arcs_v1.md`): three hook arguments (`audience`, `weather`, `given`), list-valued `when`, the context argument `traitor` and the pin's Eternal flag, and one quest log field (`DoneText`). Each is a line or two at a site this doc already names. Everything else is unchanged.

**Updated 2026-10-15 for W4** (the angles and the Warden, `docs/angles_and_warden_v1.md`): one beat field (`fallback`, C1), the angles' story file (C1 Data), the hall's angles 2 to 6 (C2), and one proposed field for pool encounters (`excludedFlag`, C5 item 9). The Warden arc itself needs no wiring: it ships in the fragment-arc format.

**Updated 2026-10-15 for Parts II and III** (`docs/chronicle_part_two_v1.md`, `docs/chronicle_part_three_v1.md`): one hook (`on_fallen_seat`, raised where the Wizard's Party lands on the Convergence's tile), three context arguments (`answered_seats`, `corrupted_seats`, `lunations_left`), and the hall's second and third reports and the Erratum's second message (C2). The Remembrancer's Hall's anchoring is still owed (C2, last item). Nothing else changes.

**Updated 2026-10-22 for the finale** (`docs/chronicle_finale_v1.md`): C6, new, is what the Convergence director needs from the story data: one hook (`on_convergence`, raised once per step), one beat field (`flagArgs`, C1), one scheduler call for director lines (`ChronicleScheduler.Line`, C1), the lists the director composes, a few fields on `ConvergenceState`, and the C3 finale lines. Nothing else changes.

**Updated 2026-10-22 for W7** (`docs/lore_codex_v1.md`): C7, new, is the Hall of Lore's codex: a loader for `Data/Lore` and the Hall's renderer, shipped as a drop-in file and one patch. It needs no other piece and works on `main` today. The data fixes found with it are listed at the end, and the export loader fix it led to (found item 9) ships as its own patch, `export_loader_fix.patch`. Nothing else changes.

**How this doc is made:** the build tools render it from the same hook vocabulary every story package is checked against (`_build/hooks_common.py`), and `_build/c1_reference.py` is a working reference of the C1 rules below. The packages' simulations run it over the shipped JSON.

## Summary

Seven pieces of work, in order:

1. **C1, the chronicle scheduler** (1.5 to 2 sessions). Nothing in Part I or the arcs fires without it. It loads `Data/Story`, listens on the hooks below, writes flags, fills tokens and queues panels for quiet moments.
2. **C2, the Ceremony Hall** (half a session once C1 exists): one campus landmark whose click raises `on_hall`. It plays all six angles once W4 is in, and Parts II and III add two reports and the Erratum's second message. Part III also needs one raise in `FieldMarch` (`on_fallen_seat`).
3. **C5, seat arcs** (about one session): two fields on `EncounterChoice`, a per-reading deed tally, three new raise sites and two `QuestEvents` lines; task 9 adds three hook arguments and one quest log field, and W4 proposes one field for pool encounters.
4. **Two lines of C3** (with the traitor pin, whenever it lands): the pin writes `coconspirator_<id>`, and C1 reads it as the context argument `traitor`. The finale adds the two finale lines to the pool of five.
5. **C6, the Convergence director's story half** (inside the convergence spec's I2 to I6): raise `on_convergence` once per step, compose four lists from director lines, and keep the few values a reload must show the same way.
6. **C7, the Hall of Lore** (an hour, and independent of the rest): copy one file in, apply one patch, append one bark. The codex then shows each lore entry's title and body under its subject, for the ids `main` grants today and every id the story packages add.
7. **The one-line fixes** found while writing (the last section).

**Confidence:** high that the data shapes are complete (the reference implementation runs every package end to end); moderate on the raise sites, which are read from code and not run.

## C1. The chronicle scheduler

### Data

- Every file in `Data/Story` is a story file. A part file carries `part` (a number); any other story file carries `arc`, its id: a seat id for the seat arcs, `angles` for the hall's angles (W4). Both kinds carry `encounterFile` (the panel file in `Data/Encounters`), `lineTokens`, `beats` and `lines`. The `_doc` key is ignored.
- Load order: part files by number, then the rest by file name. Beats are evaluated in that order, and in file order within a file.
- Panel files named by `encounterFile` are loaded by id only and never join a random pool.
- `lineTokens` maps each line token a file's beats use to a key in that file's `lines`. Lines and groups are file-local: a beat reads only its own file's lines, and a group name is scoped to its file.

### Beat fields

- `id`: unique across all story files (the queue persists it).
- `hook`: the hook this beat listens on.
- `when`: argument values that must all match (case-insensitive); a value may be a list of alternatives, any one of which matches (task 9).
- `requires`: flags that must all be set, in either layer.
- `excludes`: flags none of which may be set (new with C5's arcs).
- `layer`: Eternal writes `once` to `MetaNarrativeFlags`; Timeline to the cycle's `WorldFlags`.
- `once`: the beat never fires while this flag is set in its layer.
- `alsoSetMeta, alsoSetTimeline`: extra flags written when the beat fires.
- `rememberFlag`: an Eternal flag; the beat's line lookups see `remembered=true` when it was set before this firing (new).
- `group`: beats sharing a group are alternatives: after one fires, the rest of the group are skipped for this raise.
- `show`: a panel id.
- `bark`: a Register bark key, fired through `RegisterManager.Fire`.
- `lore`: a lore id granted on firing.
- `delivery`: `immediate` returns the panel to the caller; otherwise it is queued.
- `fallback`: when `true`, the beat is evaluated only when nothing else on this raise showed or queued a panel (W4). The hall's first report and resting panel use it, so any other hall beat comes first.
- `tokens`: the tokens this beat provides to its panel.
- `lineArgs`: per-token overrides for the line lookup.
- `flagArgs`: line-lookup arguments read from flags (the finale): each maps an argument name to a flag, with `{arg}` substitution; during this beat's line lookups the argument is `true` when the flag is set in either layer, otherwise `false`. The finale reads `aurel_annotation`, `namer_seventh_layer`, `warden_communion_earned`, `shadow_{traitor}_penance` and a few more this way.

`{arg}` substitution applies in `once`, `show`, `requires`, `excludes`, `rememberFlag`, the `alsoSet` lists, `lineArgs` values and `flagArgs` flags, drawing on the hook's arguments and the context arguments. Authoring metadata such as `outline` never ships.

### Rules

1. `ChronicleScheduler.Raise(hook, args)` adds the context arguments, then evaluates every beat on that hook across all story files, in load order.
2. A beat fires when every `when` pair matches, every `requires` flag is set (`GuildSaveData.HasFlag`, both layers), no `excludes` flag is set, and its `once` flag is not set in its layer. A group fires at most once per raise.
3. **Fallbacks last:** evaluate every beat without `fallback` first. Only if that pass showed and queued nothing, evaluate the `fallback` beats, in the same load order and with the same group rule (W4).
4. Before writing anything, a beat with `rememberFlag` notes whether that Eternal flag is already set, and passes `remembered` to its line lookups.
5. Firing writes `once` and the `alsoSet` flags, grants `lore`, fires `bark`, and either returns the panel (`immediate`; the first such panel per raise, any others are queued) or queues it.
6. **Panels never interrupt.** The queue lives on `CycleState` (story file, beat id, panel id and the resolved token values) and drains one panel at a time on `on_scene_ready`. Flags are written at firing, so persisting the queue is what keeps a beat from being lost to a crash or a scene change.
7. **Tokens** resolve lazily, only those the text contains: globals, then hook arguments, then derived values, then lines. A line lookup matches the hook's arguments, the context, `remembered` and the beat's `lineArgs` for that token; the first line whose `when` pairs all match wins (the rule of `RegisterBark.Matches`), so each key's fallback, with an empty `when`, comes last. Expand once more, since a line may hold tokens. Drop any paragraph that resolves to nothing, so an empty `{remembrance}` leaves no gap, and trim the rest. A token with no value stays literal, so a missing line shows on screen instead of failing quietly.
8. **Display:** clone the panel with the resolved text, the way `EncounterAssembler.ForDisplay` does, and never mutate the cached one. Apply outcomes through the host's own applier (`StrategicView.ApplyNarrativeOutcome`, or the campus path), which C5 teaches to apply sway.
9. **Silence in the prologue:** no beat fires while `RegisterManager.PrologueMode` is set, and every Part I beat after the first requires `chronicle_part_1`.

### Hooks and raise sites

- **`on_scene_ready`** (C1; `screen`): StrategicView and CampusScreen, whenever the screen is idle (no panel, no dialog, no transition, not in combat). Drains the chronicle queue, then evaluates state-only beats. screen is "strategic" or "campus" (C5).
- **`on_settlement_enter`** (C1; `home`, `kingdom`, `settlement_name`, `audience`): WorldAtlas3D.EnterCityView (an NPC city; the guild home passes home=true), and the archmage audience (ResolutionEncounterBuilder) with home=false and the seat's name. audience=true only from the audience raise (task 9), so a beat can wait for a real town.
- **`on_combat_start`** (C1; `borrowed`, `prologue`): CombatManager, the round 1 player turn, beside the combat.basics fires. borrowed=true when any enemy has FactionId "astrologer", is fracture_keeper, or belongs to an archmage whose disposition is Corrupted. prologue=true while RegisterManager.PrologueMode is set. Skip under CombatSim.
- **`on_combat_end`** (C1; `won`, `borrowed`, `prologue`, `archmage`, `corrupted_seat`, `weather`): ExpeditionManager.RestoreFromCombat (beside EmitCombatDeed), win or loss. archmage is the attributed archmage (_pendingCombatArchmageId or router.SavedCombatPatrolArchmageId). corrupted_seat=true when that archmage is Corrupted in this reading. weather is EncounterRouter.SavedWeather at launch, lower case (clear, rain, fog, gale, storm, blizzard, ashfall); read it before the router clears it (task 9).
- **`on_forces_met`** (C1; `archmage`, `coconspirator`, `corrupted`, `remembered`): ExpeditionManager.AnnounceDossierMet (all four call sites), called on EVERY crossing, not only the first ever. Ignore "wilds" and "astrologer". coconspirator=true when the id is this save's pinned co-conspirator (C3). remembered=true when meta flag chronicle_first_contact_<id> was set before this raise.
- **`on_declaration`** (C1; `school`, `first`, `shape`, `answered`, `faculty`, `intention`): CampusGuildPanel, right after DeclarationService.Declare succeeds. The caller shows the conferral panel in place of its dialog (delivery immediate). The Part I doc (I-5) defines shape.
- **`on_shard_zone`** (C1; `how`, `fragment`): FieldPostings survey completion (zone.Surveyed = true) with how=surveyed, and the Wizard's Party first stepping onto any tile of a zone's footprint with how=entered.
- **`on_hall`** (C2; `pending`, `pending_fragment`, `placed`): A click on the Ceremony Hall landmark. pending=true when a collected fragment has not been placed (meta fragment_<key>_collected without fragment_<key>_placed); placed is the count of placed fragments, 0 to 6.
- **`on_new_reading`** (C1; `previous`, `outcome`, `echoes`): Every campus scene while LoopHistory is not empty (the once flags keep it to one showing per reading). previous is the number of the reading that last closed; outcome is its LoopRecord.Outcome; echoes=true when EchoSeeder seeded any echo this reading.
- **`on_continue`** (C1; no arguments): StrategicView, after SaveManager.ContinueCampaign (both call sites).
- **`on_companion_join`** (C1; `companion`, `known`, `remembered`, `anchored`, `reading`): CompanionRoster.TryRecruit and GrantFromEncounter on success, and at each sortie start for every companion in the active party (this covers the helmsman, who is re-seeded every reading). The scheduler sets timeline flag met_<id> when a companion joins, and when a reading closes (BeginNewCycle) it copies every met_<id> to the Eternal flag known_<id>. known=true when known_<id> is set or any remember_<id>_* flag exists; remembered=true when the companion's arc was completed in an earlier reading (its arcCompleteMetaFlag, e.g. remember_brannoc_arc_complete). anchored=true for the Remembrancer's Hall companion.
- **`on_lunation_turn`** (C5; no arguments): StrategicView.RunLunationTick, at the end of the tick, once per new moon.
- **`on_deed`** (C5; `deed`, `given`): ChronicleScheduler.RaiseDeed(deed, given), which first adds one to this reading's tally for that deed. deed=field from ExpeditionManager.EmitCombatDeed (a fight won). deed=table from NegotiationManager.RecordDeal when the deal was accepted. deed=road where a narrative encounter from a random pool is answered: StrategicView.OnCityEventCompleted, the TriggerCityStory completion, and ExpeditionManager.OnNarrativeCompleted after its resolution and guardian early returns. Chronicle panels and audiences never count. given=true only on a road deed whose chosen choice costs something (a negative goldDelta, hpDelta, stepDelta or reputationAmount) and grants nothing (no positive gold, hull, steps or reputation, and no card, spell, item, companion, codex entry or revealed points); otherwise false (task 9).
- **`on_audience_open`** (C5; `archmage`, `unite_open`): CampusCouncilPanel.OpenResolutionEncounter, before BuildAudience. unite_open is CampaignState.ResolutionOptions(id, save.HasFlag).canUnite at that moment. When the raise returns a panel (delivery immediate), show it first and open the audience when it completes, so the audience reads sentiment after the panel's sway.
- **`on_convergence`** (C6; `step`, `path`, `traitor_disp`, `disp_wenna`, `disp_aurel`, `disp_hess`, `disp_joren`, `disp_namer`, `disp_conductor`, `disp_engineer`, `fragments_home`, `reports`, `council_split`, `dissent`, `seats_present`, `anchor`, `highest`, `intention_match`, `honored`, `lost_phase`, `council_votes`, `dissenter_names`, `front_news`, `companion_fates`, `reading_recap`): ConvergenceDirector (C6), once at each step of the finale, in the order the finale doc gives (docs/chronicle_finale_v1.md, How it plays). Every finale beat is immediate: show the panel the raise returns, apply the chosen choice through the narrative applier, then raise the next step; a step that returns nothing is skipped. path is none until the commitment, then restoration, harness or synthesis (the code ids; Harness displays as Dominion). traitor_disp is the pinned co-conspirator's disposition this reading, or none before C3. disp_<seat> is each seat's disposition. fragments_home counts placed fragments; reports counts examiner_report_1 to 3. council_split comes from the council's votes, one per companion present: empty with nobody to vote, unanimous when every vote is the same path, majority when one path has more than half of them, otherwise split. dissent is true when anyone dissents after the commitment. seats_present counts seats other than Wenna's that are allied or coerced, leaving out the traitor's seat unless the traitor is allied (a coerced traitor breaks the glass again). anchor is none until the anchor step; at that step and after it, on Restoration only, it is the seal anchor's companion id, or wizard when nobody qualifies. highest is the school with the most SchoolMastery points (ties in CardSchool order), lower case; intention_match is true when it is the stated intention's school. honored is true when the guild has honored dead. lost_phase names the phase a defeat came in (the defeat step only, otherwise none). council_votes, dissenter_names, front_news, companion_fates and reading_recap are text the director composes from this file's director lines.
- **`on_fallen_seat`** (C1; no arguments): FieldMarch.Arrive and FieldMarch.Teleport, when the party carrying the wizard (A1; at baseline the only field party) lands on the tile of the PoiKind.Convergence POI, WorldData.ConvergenceX and ConvergenceY: the fallen seat, Kassian's seat in the running world. Raised on every such arrival (Parts II and III). Show the panel it returns over the strategic view.

### Context arguments

Computed once per raise and available everywhere a hook argument is:

- `reading` (C1): CycleState.CycleNumber.
- `practical` (C1): the school (lower case) of this save's prologue_practical_<school> meta flag, or empty.
- `weakest_1` (C5): the deed (field, table or road) with the lowest tally this reading; ties go table, then road, then field.
- `weakest_2` (C5): the next lowest deed by the same rule; never equal to weakest_1.
- `traitor` (C3): the id of this save's pinned co-conspirator, or empty (task 9; the seat arcs' recoloring lines key on it).
- `answered_seats` (C1): how many seats are answered in this reading: placed archmagi whose disposition is Allied, Coerced, Overthrown or Corrupted, the dispositions CampaignState.AllArchmagiResolved counts (0 to 7; Parts II and III).
- `corrupted_seats` (C1): how many placed archmagi are Corrupted in this reading (0 to 7; Part II, the Deal).
- `lunations_left` (C1): CycleState.Calendar.LunationsRemaining: the new moons left before this reading's Conjunction, 0 once it is reached (Part II, the Deal).

### Tokens the scheduler computes

Line tokens come from the files' lines. These come from code:

- `{wizard_name}` (global, Part I): GuildSaveData.WizardName. Fallback: the candidate.
- `{guild_name}` (global, Part I): EternalLedger.GuildName. Fallback: the guild.
- `{traitor_full}` (global, Part I): fullName of the pinned co-conspirator (C3). Fallback: one of the archmagi.
- `{traitor_short}` (global, Part I): callName of the pinned co-conspirator (C3). Fallback: the traitor.
- `{settlement_name}` (arg, Part I): WorldSettlement.Name. Fallback: The town.
- `{companion_name}` (arg, Part I): the joining companion's Name. Fallback: Your old companion.
- `{archmage_full}` (derived, Part I): fullName of the archmage argument (C3). Fallback: one of the archmagi.
- `{corrupted_faction}` (derived, Part I): corruptedFactionName of the archmage argument. Fallback: the Astrologer's.
- `{faculty_name}` (derived, Part I): the faculty's clean display name: an archmage's fullName or a companion's Name, never the "(arc 2)" / "(allied)" debug suffix that FindFacultySource adds today. Fallback: someone who stayed.
- `{intended}` (derived, Part I): the school named by EternalLedger stated intention (stated_intention_<school>), display name. Fallback: none given.
- `{door_region}` (derived, Part I): the region or kingdom display name of this reading's guild home settlement. Fallback: somewhere new.
- `{traitor_redemption}` (derived, the finale): finaleRedemptionLine of the pinned co-conspirator (C3, this package's patch). Fallback: I know where I am standing this time. I chose it.
- `{traitor_second}` (derived, the finale): finaleSecondBetrayalLine of the pinned co-conspirator (C3, this package's patch). Fallback: He showed me the ending again. I am only choosing where to stand when it arrives.
- `{anchor_name}` (derived, the finale): the anchor companion's Name (the anchor argument). Fallback: one of the guild.
- `{council_votes}` (arg, the finale): the director: one council_vote line per companion present, in roster order, one paragraph each. Fallback: (empty).
- `{dissenter_names}` (arg, the finale): the director: the dissenters' names, as a list (A, B and C). Fallback: (empty).
- `{front_news}` (arg, the finale): the director: one front_news line per front, in front order, one paragraph each. Fallback: (empty).
- `{companion_fates}` (arg, the finale): the director: one fate line per companion present, in roster order, one paragraph each; the anchor is left out. Fallback: (empty).
- `{reading_recap}` (arg, the finale): the director: one recap line per closed reading in LoopHistory, then one for this reading, one paragraph each. Fallback: (empty).

### Shape (C#)

```csharp
public class ChronicleBeat {
    public string Id = "", Hook = "", Layer = "", Once = "", RememberFlag = "", Group = "",
                  Show = "", Bark = "", Lore = "", Delivery = "";
    public bool Fallback;   // W4: evaluated only when nothing else on the raise fired a panel
    public Dictionary<string, string> When = new();
    public List<string> Requires = new(), Excludes = new(), AlsoSetMeta = new(),
                        AlsoSetTimeline = new(), Tokens = new();
    public Dictionary<string, Dictionary<string, string>> LineArgs = new();
    public Dictionary<string, string> FlagArgs = new();   // the finale: argument -> flag
}
public class ChronicleLine { public string Key = "", Text = ""; public Dictionary<string, string> When = new(); }
public class ChronicleFile {
    public int Part; public string Arc = "", EncounterFile = "";
    public Dictionary<string, string> LineTokens = new();
    public List<ChronicleBeat> Beats = new(); public List<ChronicleLine> Lines = new();
}
public class ChronicleQueued {   // CycleState.ChronicleQueue
    public string File = "", BeatId = "", PanelId = "";
    public Dictionary<string, string> Tokens = new();   // the resolved values
}
public static class ChronicleScheduler {
    public static NarrativeEncounterData Raise(string hook, Dictionary<string, string> args);
    public static NarrativeEncounterData RaiseDeed(string deed, bool given = false);   // C5
    public static void DrainIfQuiet(string screen);
    // The finale (C6): the first line of `key` in `file` whose `when` matches args, its
    // {tokens} filled from args, then the globals; null when nothing matches.
    public static string Line(string file, string key, Dictionary<string, string> args);
}
```

Load with the same `JsonSerializerOptions` as `NarrativeEncounterLoader` (camelCase, `IncludeFields`). **Asserts at load:** every `show` resolves (for every value of an argument it substitutes), every `lineTokens` key exists in its file, every line token a beat declares is in `lineTokens`, and no beat id repeats across files. **Test:** the queue round-trips through a save.

## C2. The Ceremony Hall

- A landmark `ceremony_hall` ("The Ceremony Hall", hex label `CH`) in `CampusLandmarkRegistry`, near the belfry: the campus's oldest building. Unlike the six restoration landmarks it is never restored, and its beats come from the scheduler: a click raises `on_hall` and shows what comes back: the next angle when a fragment is waiting (Part I's angle 1, W4's angles 2 to 6), otherwise a due report, otherwise the resting panel. The report and the rest are `fallback` beats (Part I v1.0.3), so nothing on a placing click can shadow an angle.
- `pending` is true while any `fragment_<key>_collected` meta flag has no matching `fragment_<key>_placed`; when several wait, place them in `ShardZones.FragmentKeys` order. The angle beat sets the placed flag and `angle_<n>_seen`.
- W4 ships the beats for angles 2 to 6 (when `placed` is 1 to 5). Parts II and III ship the second and third reports, which wait for a click with nothing to place (`pending=false`), so they never shadow an angle and always come before the resting panel, and the Erratum's second message on the Moment Eternal's placement, which is queued, not `immediate`, so the angle the same click plays shows first. The reports' once flags differ from the flags their choices set, so one report cannot chain into the next on the same click.
- **The Remembrancer's Hall** (Part II): its room ships as a chronicle panel at a quiet campus moment, and sets `remembrancers_hall_named`. The anchoring scene and the companion carry-over across `BeginNewCycle` are quest spec section 8 item 6, still owed: a landmark for the Hall, a scene that asks one companion to stay (gate it on `remembrancers_hall_named`), and one field carried forward (the spec suggests `CycleState.AnchoredCompanion`). Every companion arc already names its `hallAnchorFlag`; nothing writes one yet.
- Optional: tint the sphere's warm pieces.

## C5. Seat arcs

What every archmage arc needs (Wenna's is the first; `docs/archmage_arc_wenna_v1.md`).

**1. Sway on choices.** Two fields on `EncounterChoice`:

```csharp
public string SwayArchmage = "";   // whose sentiment this choice shifts
public int SwayAmount = 0;          // the raw shift, before swayResistance
```

Every narrative applier calls one shared helper after its other effects: `StrategicView.ApplyNarrativeOutcome`, `CampusScreen.OnCampusNarrativeCompleted` (after its resolution early return) and `ExpeditionManager.OnNarrativeCompleted`.

```csharp
if (!string.IsNullOrEmpty(choice.SwayArchmage) && choice.SwayAmount != 0)
    save.Cycle?.Campaign?.ShiftSentiment(choice.SwayArchmage, choice.SwayAmount);
```

`ShiftSentiment` already applies the archmage's resistance (rounding toward zero, never below one), clamps, ignores answered seats and moves Unknown to Neutral. Until these fields exist the JSON reader ignores them, so the panels load and do not sway.

**2. A deed tally and `on_deed`.** `CycleState.ReadingDeeds` (a `Dictionary<string, int>`, new each reading). `ChronicleScheduler.RaiseDeed(deed, given)` adds one, then raises `on_deed` (`given` is task 9's, below):

- `field`: `ExpeditionManager.EmitCombatDeed`, beside `RecordDeed("combat_won")`.
- `table`: `NegotiationManager.RecordDeal`, inside `if (_state.DealAccepted)`.
- `road`: `StrategicView.OnCityEventCompleted`, the completion of `TriggerCityStory`, and `ExpeditionManager.OnNarrativeCompleted` after its resolution and guardian early returns. Chronicle panels and audiences never count; they are shown by their own hosts.

**3. `weakest_1` and `weakest_2`,** context arguments: the two deeds with the lowest tally this reading, ties going table, then road, then field. With an empty tally they are table and road, which is also the fallback if the tally is cut.

**4. `on_lunation_turn`,** raised at the end of `StrategicView.RunLunationTick`.

**5. `on_audience_open`,** raised in `CampusCouncilPanel.OpenResolutionEncounter` before the audience is built:

```csharp
var save = Ctx?.Save; var campaign = save?.Cycle?.Campaign;
bool uniteOpen = campaign.ResolutionOptions(archmageId, save.HasFlag).canUnite;
var pre = ChronicleScheduler.Raise("on_audience_open", new() {
    ["archmage"] = archmageId, ["unite_open"] = uniteOpen ? "true" : "false" });
if (pre != null) { Ctx.ShowNarrative?.Invoke(pre, () => ShowAudience(archmageId)); return; }
ShowAudience(archmageId);
```

`CampusContext.ShowNarrative` gains an optional continuation, run after the panel's outcome is applied. The audience is built afterwards, so its buttons read the sentiment the panel just changed.

**6. `screen` on `on_scene_ready`:** `strategic` or `campus`, so a beat can wait for the campus.

**7. `QuestEvents`:**

- Restore the corruption raises in `CorruptionSpread`'s advance loop: `QuestEvents.Raise(QuestEvents.CorruptionAdvanced, kingdom, $"lv{level}")`, and on a flip `QuestEvents.Raise(QuestEvents.ArchmageCorrupted, kingdom, archmageId)`. The arcs stop on `qe_archmage_corrupted_<id>`; Part I's 4.5 ripple gates on `qe_corruption_advanced_lv2`.
- In `QuestEvents.Raise`, when the event is `ArchmageUnited`, `ArchmageCoerced` or `ArchmageOverthrown` and a qualifier is given, also set `qe_archmage_answered_<qualifier>`. One place covers the campus, the field and the overthrow return.

**8. Task 9 additions** (the six seats, `docs/archmage_arcs_v1.md`):

- `audience` on `on_settlement_enter`: `true` from the audience raise, `false` from a city. Aurel's failing ward waits for a real town.
- `weather` on `on_combat_end`: `EncounterRouter.SavedWeather` at launch, lower case, read before the router clears it. Joren's trials are fights won inside fronts.
- `given` on `on_deed`: `true` only for a road deed whose chosen choice costs something (a negative `GoldDelta`, `HPDelta`, `StepDelta` or `ReputationAmount`) and grants nothing (no positive gold, hull, steps or reputation, and no card, spell, item, companion, codex entry or revealed points). Hess's hidden audit counts them. The deed tally and `weakest_1` / `weakest_2` are unchanged: a given deed is still a road deed.
- `when` values may be lists (C1 above): Joren's voices span several weathers, and Cael's third layer waits for any of the other six seats.
- `QuestObjective.DoneText`: when not empty and the objective is done, `QuestLogView` shows it instead of `Text`. Cael's favors rename themselves ("Carry the Namer's parcel" becomes "Layer Two: Provenance"). Without it the plain text stays.

```csharp
public string DoneText = "";   // QuestObjective: shown once the objective is done
string shown = done && !string.IsNullOrEmpty(o.DoneText) ? o.DoneText : o.Text;
bool given = deed == "road" && Costs(choice) && !Grants(choice);   // at the three road sites
ChronicleScheduler.RaiseDeed(deed, given);
```

**9. W4: `excludedFlag` on pool encounters** (proposed). A string on `NarrativeEncounterData`; when it names a flag that is set, `NarrativeEncounterLoader.PickRandom` skips the encounter, beside its `RequiredFlag` gate. The Warden arc's three stages carry it, so a finished stage stops appearing; until it exists the reader ignores the key, and a stage can come round again in a later reading, harmlessly (its choices set the same flags). The fragment arcs could use it too.

```csharp
public string ExcludedFlag = "";   // NarrativeEncounterData (W4)
if (!string.IsNullOrEmpty(enc.ExcludedFlag) && save != null && save.HasFlag(enc.ExcludedFlag))
    continue;   // PickRandom, after the RequiredFlag check
```

**Not needed:** dossier tier flags. Arc compression is gated on Eternal flags the arcs' own choices set (W5-4), so the tier ladder in the quest spec stays a court-layer feature. No new UI.

**Constraints the arcs respect:**

- `HandleCampusResolutionChoice` returns before the normal applier, so a unite or coerce choice cannot carry flags, lore or sway. The arcs key on the `QuestEvents` flags instead; the build rejects an audience choice that tries.
- A choice's `requiredFlag` hides it entirely when unmet, and every host passes `save.HasFlag`, which reads both layers, so Eternal flags gate choices too.

## C3. The two lines the seat arcs read

The traitor pin (canon R3: fixed per save) is C3's, specified in the outline. The seat arcs need exactly two things from it:

- **When the pin is made** (new game), add the Eternal flag `coconspirator_<id>` to `MetaNarrativeFlags`. Each traitor-pool seat's normal ask, revelation and hour inside exclude it, and its shadow arc requires it.
- **C1 exposes the pinned id** as the context argument `traitor` (empty before the pin). The Register's recoloring lines in the shared trial panels key on it.

The shadow endings also key on `qe_archmage_united_<id>` and `qe_archmage_coerced_<id>`, which `QuestEvents` already sets, and wait for `angle_4_seen` (W4) or `chronicle_part_3` (Part III); both are produced now. The finale adds two archmage fields for the same pool (C6 item 8).

## C6. The Convergence director: the story's half

The convergence spec (`docs/convergence_finale_spec_v1.md`, I2 to I6) owns the director: the phase machine, the fights, the ledger and the fronts. This section is only what the story data needs from it. The finale ships as a part file (part 4, `chronicle_finale`) on one hook, and its panels are the spec's `convergence_beats.json`: the director asks C1 for each step's panel instead of sequencing panel ids itself. The script is `docs/chronicle_finale_v1.md`.

**1. One raise per step.** `ChronicleScheduler.Raise("on_convergence", args)` once at each step, in this order: `gathering`, `council`, `commit`, `dissent`, `nod`, `fracture`, `mirror`, `fracture_won`, `threshold`, `question_1`, `question_2`, `question_3`, `reckoning`, `reckoning_mid`, `reckoning_won`, `aftermath`, `anchor`, `fates`, `conferral`, `minutes`; and `defeat` in place of the rest when a finale fight is lost. Show the panel that comes back, apply the chosen choice through the narrative applier, then raise the next step. A step that returns nothing is skipped. Every finale beat is immediate and has no once flag, so a reload that raises a step again shows it again. Where the director's own screens and the fights go between the steps is in the finale doc (How it plays).

**2. The arguments,** computed at each raise (the hook list in C1 has the full definitions):

- `path`: `none` until the commitment. The card the player picks sets `convergence_path_<path>`; read it into `Convergence.Path` (the spec's capitalized value) and pass the lower-case code id from then on. Harness shows as Dominion.
- `traitor_disp` and `disp_<seat>`: the `CampaignState` dispositions, lower case. `traitor_disp` is `none` before C3.
- `fragments_home`: placed fragments. `reports`: how many of `examiner_report_1` to `_3` are set.
- `council_split`: one vote per companion present (item 4): `empty` with nobody to vote, `unanimous` when every vote is the same path, `majority` when one path has more than half, otherwise `split`.
- `dissent`: anyone Dissenting after the commitment. The spec's rule, with the lean standing in for its school table: a companion whose lean is not the chosen path and whose loyalty is below Trusted.
- `seats_present`: seats other than Wenna's that are allied or coerced, leaving out a traitor who is not allied (a coerced traitor breaks the glass again).
- `anchor`: `none` until the anchor step; from then on, on Restoration only, the seal anchor's companion id or `wizard` (item 5).
- `highest`: the school with the most `SchoolMastery` points, ties in `CardSchool` order, lower case. `intention_match`: `true` when it is the stated intention's school.
- `honored`: the guild has honored dead (`Ledger.HonoredDead`). `lost_phase`: `fracture`, `threshold` or `reckoning`, on the defeat step only.
- The five text arguments, which the director composes (item 4).

**3. Director lines.** The keys in `chronicle_finale.json` that no token uses are the director's own: `ChronicleScheduler.Line(file, key, args)` returns the first line whose `when` matches, its `{tokens}` filled from the arguments the director passes. The finale doc's Appendix E lists every key, its arguments and its caller tokens, and the build checks that every combination of arguments finds a line. They cover the council, the ledger and its invocations, the fronts, the fights' banners (`objective`, `fracture_wave`, `warden_banner`, `activation`, `absence`, `weapon`, `reckoning_shift`), the fates, the minutes and the era banner.

**4. The lists the director composes,** one paragraph each, joined with a blank line:

- `council_votes`: one `council_vote` per companion present, in roster order, with `lean` (from `council_lean`: by the companion's id, else school, else personality trait, else restoration), `arc` (`complete` when `remember_<x>_arc_complete` is set) and `companion_name`.
- `dissenter_names`: the Dissenting companions' names, as "A, B and C".
- `front_news`: one `front_news` per front, in the order observatory, stair, door, with `result` (held or lost) and `holder` (`named`, with `holder_name`, when someone was posted).
- `companion_fates`: one `fate` per companion present, in roster order, leaving out the anchor, with the state: `leaves` for a Dissenter; `unique` for a finished arc at Trusted or above; `distant` for a finished arc below Trusted; `unfinished` for an unfinished arc at Trusted or above; `plain` otherwise (the spec's matrix).
- `reading_recap`: one `recap` per closed reading in `LoopHistory` (by its `Outcome`), then `current` for this one, with `reading_ordinal` (first, second, and so on).

**5. The seal anchor (F-13).** On Restoration, at the anchor step: the companion present with a finished arc, at Trusted or above and not Dissenting, with the highest loyalty (ties in roster order). If nobody qualifies, `wizard`: the player stays in the glass for the rest of the reading, the post-victory screen offers Let It Rest only, and the `LoopRecord` carries the spec's distinct note. Either way the anchor joins `HonoredDead` (the spec).

**6. What a reload must show the same way.** Add to `ConvergenceState`, so a raise after a reload composes the same text:

```csharp
public Dictionary<string, string> CouncilVotes = new();   // companion id -> path code, at the council
public List<string> Dissenters = new();                     // at the commitment
public Dictionary<string, string> FrontResults = new();    // front -> "held" or "lost"
public Dictionary<string, string> FrontHolders = new();    // front -> companion id, when posted
public string AnchorId = "";                               // a companion id or "wizard"
```

**7. The mechanics the copy assumes,** one ruling each in the finale doc, so overruling one removes one line:

- F-3: without `aurel_annotation` the Anchor starts the Fracture wounded.
- F-4: with `namer_seventh_layer` the Fracture's second wave does not spawn.
- F-13: the anchor rule above.
- F-15: the fronts are the spec's three, with news for each.
- F-17: each `synthesis_kept_<n>` not set adds 0.1 to the Reckoning's difficulty (the spec's gated beats).

**8. C3, the finale lines.** `FinaleRedemptionLine` and `FinaleSecondBetrayalLine` on `ArchmageData` (strings) for the pool of five, from the finale's patch, applied after the prologue's. C1 derives `{traitor_redemption}` and `{traitor_second}` from the pinned co-conspirator, with fallbacks.

**9. Defeat and the routing.** On a lost finale fight, raise `defeat` with `lost_phase` and show its panel in place of the placeholder (the spec's reel-back is in it, word for word), then route as the spec says. After the minutes the live routing stays: Perfect the Timeline (with `era_banner` and `year`) or Let It Rest. The placeholder finale (`StrategicView.OpenAnchorhold` and `ShowConvergenceOutcome`) goes when the director lands.

## C7. The Hall of Lore (W7)

### Data

- Every `.json` file in `Data/Lore` is a lore file: `version`, `categories` (subject titles in display order) and `entries`, each `{id, title, category, body}`. `_doc`, and any key that starts with an underscore, is a note. W7 ships `chronicle_lore.json` (the ids the story packages grant) and `world_lore.json` (the ids `main` grants today).
- Bodies are static text with no tokens, so the codex needs no context from the save. W7's build checks that every lore id the game grants (choices, beats, quest rewards, negotiation clauses and the ids `CampusLandmarkData.cs` sets in code) has exactly one entry.

### The loader (`LoreCodex.cs`, a drop-in)

- Loads once, mirroring `QuestLoader`'s JSON options, files in ordinal name order. The first file to list a category places it; a repeated id keeps the first entry and logs an error.
- `LoreCodex.Group(unlocked, out uncatalogued)` returns the subjects in data order, then any subject the data does not list, in first-unlock order; each subject's entries in unlock order. A repeated id counts once, and an id with no entry comes back in `uncatalogued`.
- It drops `QuestLoader`'s `GlobalizePath` existence check: `DirAccess.Open` returns null for a missing directory in the editor and in an export alike (see the fixes below).

### The renderer (`QuestLogView.BuildLoreInto`, a patch)

- An empty Hall is unchanged: the same stub line.
- Otherwise it raises `lore.first_entry` (an explain bark, once, appended to `barks.json`), then shows each subject as a small heading in the quest log's category style, and each entry as its title with the body under it.
- An unlocked id with no entry keeps today's prettified line, under the heading Unindexed, so a save from before `Data/Lore` loses nothing.
- The campus Quests tab and the global quest log both call `BuildLoreInto`, so both get it.

**Install:** put `LoreCodex.cs` in `Scripts/Data/FeatureBuilders/` (Godot writes its `.uid` on the next scan), `git apply patches/quest_log_codex.patch`, append the bark, and copy `Data/Lore/`.

**Verified:** a C# lexer accepts every file on `main` and both new pieces; every API they use is already used on `main`; `_build/simulate_lore.py` mirrors `Group` and the renderer over the shipped JSON. **Not compiled:** there is no .NET SDK here, so the first build is the real test.

## Found while writing (one-line fixes)

1. **The wizard's name is lost at every new reading.** `WizardName` lives on `CycleState`, and `SaveManager.BeginNewCycle` builds a fresh `CycleState` without copying it, so from the second reading every `{wizard_name}` reads "Wizard", including the finale's "[WizardName], of [GuildName]". Copy it in `BeginNewCycle`, or move it to `EternalLedger`. High confidence (read from code; `NewGameScreen` is the only writer).
2. **Corruption no longer raises quest events.** See C5 item 7.
3. **`DeclarationService.ConferralLine` finishes the wrong sentence** and prints the faculty with `FindFacultySource`'s debug suffix ("Maren Gravesong (arc 2)", "The Reviser (allied)"). Part I's conferral panel replaces it; `{faculty_name}` needs the clean name.
4. **The prologue's full skip does not set `prologue_practical_<school>`.** C4 should set it for the practical the stated intention selects, so `{practical_name}` resolves later.
5. **The campus applier cannot reveal map points.** `CampusScreen.OnCampusNarrativeCompleted` and `StrategicView.ApplyNarrativeOutcome` skip `RevealPois` (only the expedition applies it), so Joren's "strategic reveal" ships as lore. Add the call if a campus beat should ever reveal the map.
6. **`CampaignState.CoConspirator`'s comment is stale** (it says the archmage beside The Convergence; the generator takes the last tier-3 region). The convergence spec noted this; it is still open.
7. **The Conjunction panel says "refuse the reset"** (`StrategicView`, the unresolved gate body), against the lexicon (canon sheet 10.2: never "reset"). Suggested: "Or refuse to let it go, and hold this timeline into another year." Found with Parts II and III.
8. **The placeholder victory text argues his side.** `StrategicView.ShowConvergenceOutcome` says the timeline "ended where it was always going to end": the Astrologer's view, where the finale's last word over him is "Not as read." Until C6 replaces the panel, suggested: "Whatever else is true of this timeline, it ended in the one room nobody could read, and you were the one still standing in it." Found with the finale.
9. **Three loaders may load nothing in an exported build.** `QuestLoader`, `UnitRegistry` and `ItemDatabase` each check `DirAccess.DirExistsAbsolute(ProjectSettings.GlobalizePath(...))` on their `res://Data/...` folder before opening it. Godot's documentation says `globalize_path` with `res://` does not work in an exported project, so in an export the check can fail and the quest log, the unit roster and the item list come up empty. **Fixed by `export_loader_fix.patch` (2026-10-22):** the check goes, and its message moves into the branch that already handles `DirAccess.Open` returning null; in the editor nothing changes. To test it, run an export from outside the project folder, because the preset exports into it, next to the source `Data` folder. If an export still logs "no quests directory", add `*.json` to the preset's include filter: Godot's export page lists `.json` among the non-resource files. High confidence on the documented behavior, moderate on the outcome (not run in an export). Found with W7, whose loader leaves the check out.

**Data fixes already shipped:** Part I's story file lacked the token-to-key map (`lineTokens`), fixed in Part I v1.0.1; Wenna's live audience counted "fifteen examinations, fourteen marked" against her archmage file's seventeen failures, fixed by `arc_wenna_v1`'s patch; Part I's first angle showed one empty chair on the dais where the prologue leaves two (the Witness walks out before the naming), fixed in Part I v1.0.2; the hall's report and resting panel would have shadowed every later angle, fixed in Part I v1.0.3 by the `fallback` field; the fragment recover beats counted down ("Three remain") whatever the order, fixed by W4's pool patch; and a few sentences guessed a pronoun for the traitor, who is whoever the save pinned, fixed with the finale in Part I v1.0.4, W4 v1.0.1 and Part III v1.0.1. With W7: six sentences described the gatehouse as it was before its wards are raised again (five said they were still breaking), which stops being true once Raise the Threshold Wards is done, fixed in W4 v1.0.2, Aurel's arc v1.0.1 and Cael's arc v1.0.1; five campus quests opened on an objective like "Find the ring the half-rung bell", and Leave a Mark's summary was a note about the encounter layer, both fixed by W7's quest patches.

**Checked, no change needed:** `ShiftSentiment` computes in single precision (`(int)(delta * (1f - resistance))`). The reference scheduler now does the same, bit for bit, and every amount the arcs use lands where double precision said it would.

## Checklist for the implementing session

- New: `ChronicleData.cs` (the classes above), `ChronicleScheduler.cs` (load, raise, resolve, queue, drain).
- `CycleState`: `ChronicleQueue`, `ReadingDeeds`.
- `EncounterChoice`: `SwayArchmage`, `SwayAmount`; one sway helper called by the three appliers.
- Raise sites: every hook above. The C5 ones are `RunLunationTick`, `EmitCombatDeed`, `RecordDeal`, the two city completions, `OnNarrativeCompleted` and `OpenResolutionEncounter`.
- `CampusContext.ShowNarrative(enc, then)`.
- `QuestEvents`: the two corruption raises and the answered flag.
- Task 9: `audience`, `weather` and `given` at their raise sites; list-valued `when` in the beat matcher; the `traitor` context argument; `QuestObjective.DoneText` in `QuestLogView`.
- C3 (whenever the pin lands): write `coconspirator_<id>` at new game.
- W4: `ChronicleBeat.Fallback` and the second pass in `Raise`; optionally `NarrativeEncounterData.ExcludedFlag` and its check in `PickRandom`.
- `CampusLandmarkRegistry`: `ceremony_hall` (C2).
- Parts II and III: `on_fallen_seat` in `FieldMarch.Arrive` and `FieldMarch.Teleport` (the party carrying the wizard, on the Convergence's tile); `answered_seats`, `corrupted_seats` and `lunations_left` beside the other context arguments.
- The finale (C6): `ChronicleBeat.FlagArgs` and its lookup; `ChronicleScheduler.Line`; the director's raise at each step, the four composed lists and the anchor rule; the `ConvergenceState` fields above; `ArchmageData.FinaleRedemptionLine` and `FinaleSecondBetrayalLine`.
- W7 (C7): `LoreCodex.cs`, `patches/quest_log_codex.patch`, the `lore.first_entry` bark and `Data/Lore/`. It can land before everything above.
- Before any export build: `export_loader_fix.patch` (found item 9).
- Test by playing the packages' simulations in-engine: the same raises, the same panels. `_build/simulate_p1.py`, `_build/simulate_wenna.py`, `_build/simulate_seats.py`, `_build/simulate_w4.py`, `_build/simulate_p23.py` and `_build/simulate_finale.py` list them in order; `_build/simulate_lore.py` is the codex's.

