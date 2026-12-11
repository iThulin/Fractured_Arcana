# Story wiring, slice 1 as built (C1, C2, C3 and C5)

**What this is:** the as-built record for the first engine slice of `docs/story_wiring_v1.md`. It covers C1 (the chronicle scheduler), C2 (the Ceremony Hall), C3 (the pinned co-conspirator) and C5 (the seat-arc wiring). It records where the code departs from the spec or from its Python reference (`_build/c1_reference.py` in every story package), and the rulings made while building. C4 (the prologue director) and C6 (the Convergence director) are later slices.

**Status:** written to the PC's working tree on 2026-10-23, on top of `05114b0`. Builds clean (0 errors; the 5 warnings predate this slice).

## Files

- **New:**
  - `Scripts/Systems/Chronicle/ChronicleData.cs`: the beat, line, file and queue-entry shapes.
  - `Scripts/Systems/Chronicle/ChronicleScheduler.cs`: the scheduler, about 1,460 lines.
- **Changed (30):**
  - Save state: `CycleState`, `EternalLedger`, `SaveManager`.
  - Encounters and quests: `NarrativeEncounterData`, `NarrativeEncounterLoader`, `QuestData`, `QuestEvents`, `QuestLogView`, `QuestNotifier`, `CompanionRoster`.
  - Campaign: `ArchmageDefinition`, `CampaignGenerator`, `CampaignState` (a comment), `CycleInitializer`, `WorldGenerator`, `CorruptionSpread`.
  - Campus: `CampusContext`, `CampusCouncilPanel`, `CampusGridManager`, `CampusGuildPanel`, `CampusLandmarkData`, `CampusScreen`.
  - Strategic: `StrategicView`, `WorldAtlas3D`, `FieldMarch`, `FieldPostings`.
  - Elsewhere: `ExpeditionManager`, `CombatManager`, `NegotiationManager`, `RegisterManager`.

## Save fields

- **`CycleState.ChronicleQueue`** (`List<ChronicleQueued>`): panels waiting for a quiet moment, oldest first. `ChronicleQueued` is the one new save struct this session: the story file, the beat id, the panel id and every token value resolved when the beat fired.
- **`CycleState.ReadingDeeds`** (`Dictionary<string, int>`): this reading's tally of field, table and road deeds.
- **`EternalLedger.CoConspiratorId`** (string): the save's pinned co-conspirator.
- All three are additive, with no version bump. On first use, `ChronicleScheduler.AssertRoundTripOnce` round-trips them through `SaveManager.JsonOptions` and logs a `[Chronicle RoundTrip]` line.
- **`WizardName` now carries into each new reading** (`SaveManager.BeginNewCycle`, found item 1). Before this, `{wizard_name}` read "Wizard" from the second reading on.

## How a raise runs

1. **Load order:** part files by number (`part`), then every other story file by name. Beats are evaluated in that order, and in file order within a file. Groups are file-local.
2. **Arguments:** the context arguments are computed once per raise, then the hook's own arguments are laid over them.
3. **Two passes:** every beat without `fallback`, then the fallback beats, but only if no beat with a panel fired in the first pass.
4. **Eligibility:** every `when` pair matches (case-insensitive; a list means any of its values), every `requires` flag is set in either layer, no `excludes` flag is set, and the once flag is not set in the beat's own layer (Eternal reads MetaNarrativeFlags; Timeline reads the reading's WorldFlags).
5. **Firing:** `rememberFlag` and `flagArgs` are read first. Then the once flag, `alsoSetMeta`, `alsoSetTimeline`, the lore grant and the bark are written, in that order, with `{arg}` substitution.
6. **The panel:** its tokens are resolved now and stored with the queue entry, so a queued panel redraws exactly as it read when it fired. The token order is globals, then arguments, then derived values, then the beat's declared line tokens. Two passes; a paragraph that resolves to nothing is dropped.
7. **Delivery:** the first immediate panel goes back to the caller. Everything else waits on the queue.

## Where the code departs from the reference

1. **A missing line leaves its token literal** and logs a warning; the reference asserts. The load-time checks still flag any line token whose key has no lines.
2. **A panel already waiting is not queued twice** (same file, beat, panel id and tokens). Beats without a once flag, such as `iii1_seat_that_fell` and the Deal's envoy, can fire again before the first panel is read.
3. **Hook and context arguments are tokens,** after the globals and before the derived values. No line token shares a name with an argument; this was checked across all twelve story files.
4. **The fallback pass is gated on "a beat with a panel fired".** The reference asks whether anything was shown or the queue grew. The two differ only when deviation 2 drops an entry.
5. **Sites that cannot show a panel use `RaiseQueued`,** so an immediate panel waits on the queue like any other. These are on_settlement_enter, on_forces_met, on_combat_start, on_combat_end, on_shard_zone, on_companion_join, on_fallen_seat, on_deed, on_continue and on_lunation_turn. The fallen seat's three immediate panels therefore show at the strategic view's next quiet moment, about a second after the party lands.
6. **`DrainIfQuiet(screen)` returns one panel** for the host to show through its own narrative panel and applier. The order is: the prologue bridge, the queue, then (campus only) on_new_reading and whatever it queued, then on_scene_ready, then the queue again.
7. **`RaiseDeed` returns nothing** and queues.

**The cross-check.** All six package simulations ran twice on the installed data: once under the shipped reference, once under a copy patched with deviations 2 to 4. The six are Part I, Wenna, the six seats, W4, Parts II and III, and the finale. Both runs pass, and the traces of every raise and drain (336,567 events) are identical. Deviation 2 never fired on a simulated path. Deviations 1 and 5 to 7 are host-side, and the simulations do not model them.

## Rulings made under delegation

- **B-1, the prologue bridge.**
  - Until C4 runs the prologue, a save with neither `prologue_complete` nor `stated_intention_set` reads `prologue_skip_recap` (from `Data/Encounters/prologue.json`) at its first quiet moment.
  - Its one choice writes every prologue meta flag, `prologue_complete` and `prologue_skipped` among them. The next quiet moment then fires `i0_part_one`, which opens Part I.
  - Without the bridge, Part I would stay dormant: `i0_part_one` is the only beat that requires `prologue_complete`.
  - Existing saves see the recap once.
- **The hosts.**
  - StrategicView polls about once a second while the map is quiet: no panel, card, dialog, overlay, march or menu. The screen is "campus" in the home city view and "strategic" anywhere else.
  - CampusScreen polls only while it is hosted as the overlay. The standalone campus (the slot picker, the new-reading ritual) never drains.
- **The hall (C2).**
  - `ceremony_hall` is a landmark with `ChronicleHall = true`. A click raises on_hall through `GetEncounter`. It falls back to a plain "at rest" panel only when the story data is missing.
  - `SiteCeremonyHall` puts the hall on the first free candidate hex beside the belfry. The founding plaza (0,0) is never a candidate, and no candidate is another landmark's hex.
  - One beat that never completes keeps the hall's tint Active. Once stamped, its hex is unbuildable, so the hall stays put from load to load.
- **The pin (C3).**
  - `EnsureCoConspiratorPin` runs in `CycleInitializer.EnsureCycleWorld`, before its early return. The strategic scene calls that on every load, so every save is pinned the first time it opens the world.
  - A save from before the pin keeps the co-conspirator its current reading already placed, when that archmage is in the pool of five. Otherwise one is drawn at random.
  - The pin writes the Eternal flag `coconspirator_<id>`.
  - `CampaignGenerator` puts the pinned archmage in the last tier-3 slot every reading. The betrayal rule is re-checked for whoever that displaces.
- **The Wizard's Party.** Until A1 adds a carries-the-wizard flag, this is the primary field party: `field_1`, with no parent.
- **on_shard_zone with how=entered fires from two places:**
  - the Wizard's Party stepping onto a zone in FieldMarch (a march step or a waystone);
  - any expedition party crossing into a vault's bounds.
- **on_combat_end:**
  - It is attributed to the patrol's archmage on an ambush, else to the fight's archmage, else to the audience's.
  - The weather is read at on_combat_start and kept, because the router clears it before the expedition comes back.
- **on_continue** is raised inside `SaveManager.ContinueCampaign`, which covers both call sites.
- **The audience's on_settlement_enter** (audience=true) is raised in `CampusCouncilPanel.ShowAudience`, once the audience is built. A seat with no audience raises nothing.
- **on_audience_open's panel shows first.** The audience opens when that panel completes (`CampusContext.ShowNarrativeThen`), so its buttons read the sentiment the panel just moved.
- **A finished objective's quest toast** shows its doneText when it has one, as the quest log does.
- **When a reading closes:**
  - every `met_<id>` becomes the Eternal flag `known_<id>`;
  - a queued panel from an Eternal beat carries into the next reading, because its once flag is already written;
  - Timeline entries die with the timeline.
- **on_new_reading** is raised at every campus quiet moment while LoopHistory is not empty. The once flags keep it to one showing per reading.

## Not in this slice

- **C4, the prologue director.** `RegisterManager.PrologueMode` exists and silences the scheduler, but nothing sets it yet.
- **C6, the finale.** `ChronicleScheduler.Line` is ready for the director, but nothing raises on_convergence yet.
- **A1, wizard leads.**

## Rulings (settled 2026-10-23)

1. **Campus Overthrow fights get on_combat_end.** They return to the campus, not through `ExpeditionManager.RestoreFromCombat`, so slice 1 raised nothing for them. Joren's and Bram's trials count any fight won. Ruling: add the raise on the campus return (slice 2).
2. **Shard-zone entry counts for any expedition party,** not only the wizard's, until A1 settles who carries the wizard.
3. **The recap stays on old saves.** The bridge shows the full-skip recap once on a save that predates the prologue, rather than setting its flags silently.
