# Current state and standing rulings (written 2026-12-10)

A cold-start brief for a session that has not seen the design conversations.
Rulings live in the spec they belong to. This file says which workstream is
live, which rulings have no spec of their own, and what is still open. When
this file and a spec disagree, the spec wins. When a spec and the code
disagree, the code wins and the spec needs a correction.

Status lines at the top of a spec record the moment it was written ("not
compiled", "uncommitted on top of ..."). They are not kept current. Check
`git log` and the code before trusting one.

## Where work stands

- Working branch: `combat/c3-posts`. `main` was last merged on 2026-11-24.
- Engine: Godot 4.8 stable, Mono build, since 2026-12-10 (was 4.6). The Mac
  checkout has to move to 4.8 before it pulls the migration commit.
- Live workstream: the combat overhaul (`docs/combat_overhaul_v1.md`), in this
  order.
  1. Stages C1 to C9. Specs are `docs/combat_c1_*` to `docs/combat_c9_*`. The
     as-built record for C5 to C9 is `docs/combat_c5_c9_as_built_v1.md`.
  2. C10 work intent and C11 destroy and seize (`docs/combat_c10_*`,
     `docs/combat_c11_*`). C11 was debug launcher only when its spec was
     written.
  3. Procedural combat (`docs/procedural_combat_integration_v1.md`, rulings
     PG1 to PG8). Stage PC1, the encounter director and three templates
     (`docs/procedural_combat_pc1_templates_v1.md`), was confirmed building
     and running on 2026-12-08.
  4. Place-first maps (`docs/place_first_maps_v1.md`, rulings PF-R1 to PF-R4):
     the village place, then village variety (`docs/village_variety_v1.md`),
     then advancing fights (`docs/advancing_fights_v1.md`).
- Latest session record: `claude/session_log_2026-12-10_village_look_and_fill.md`.
  It and the advancing fights spec each end with a "to verify" list. Work
  through those lists before building on top of either.

- The Necromancer redesign is built (2026-12-27). Record and open rulings:
  `claude/session_log_2026-12-27_necromancer_redesign.md`.

- Thirteen small fixes from the audit recheck are built (2027-01-02), not played by hand. Record
  and open rulings: `claude/session_log_2027-01-02_small_fixes.md`.

- The Druid redesign is built (2026-12-28), not played by hand. Record and open rulings:
  `claude/session_log_2026-12-28_druid_redesign.md`.

- The Adept's ten cards, Breadth and the off-school draft slot are built
  (2026-12-28), not played by hand. Record and open rulings:
  `claude/session_log_2026-12-28_adept.md`.

- The Tinker redesign is built (2026-12-28), not played by hand. Record and open rulings:
  `claude/session_log_2026-12-28_tinker_redesign.md`.

- Archmage set pieces (`docs/archmage_set_pieces_v1.md`, ruled 2026-12-28): the
  shared parts and all seven fights are built, not played by hand. Next: Magos plays
  them, then a balance pass. Records and open rulings:
  `claude/session_log_2026-12-28_archmage_set_pieces.md`,
  `claude/session_log_2026-12-30_archmage_set_pieces_bram_cael.md`,
  `claude/session_log_2026-12-30_archmage_set_pieces_wenna_joren.md`,
  `claude/session_log_2026-12-30_archmage_set_pieces_aurel_hess.md`.
- The Eternal Academy (`docs/eternal_academy_v1.md`): campus projects paid for across
  timelines. All seven work packages are built, not played by hand: every shared building's
  tiers 2 and 3, all six landmarks with their services, the home fights that bring back a
  ruin or an overrun hall, a school seat for every school, and (package 6) companion
  appointments, moving halls, connections, plinths and honors, and (package 7) a simple model
  for every building, landmark and tier. Sound is put off. A new guild starts
  with 60 materials, so no building can be bought before an expedition. Records:
  `claude/session_log_2026-12-29_eternal_academy.md`,
  `claude/session_log_2026-12-30_eternal_academy_catalogue.md`,
  `claude/session_log_2026-12-30_eternal_academy_restoration.md`,
  `claude/session_log_2026-12-30_eternal_academy_seats.md`,
  `claude/session_log_2026-12-30_eternal_academy_people_and_grounds.md`,
  `claude/session_log_2026-12-30_eternal_academy_looks.md` and
  `claude/session_log_2026-12-30_eternal_academy_first_return.md` (open rulings).

- The last four unfinished cards are in the draft pool, and every card text fits its
  card (2026-12-28). Not played by hand. Record and open rulings:
  `claude/session_log_2026-12-28_last_cards_and_card_text.md`.

- The Convergence finale: spec ruled 2026-12-27
  (`docs/convergence_finale_v3_siege.md`). All 4 stages are built, not played by hand. Records:
  `claude/session_log_2026-12-27_finale_stage_1.md`, `..._stage_2.md`, `..._stage_3.md`
  and `..._stage_4.md`.

## Standing rulings that have no spec of their own

- Order of work (2026-12-08): finish the gameplay workstreams above in order,
  then playtest the campaign loop end to end, then minimal scheduling changes,
  then build and validate the Millford storyline across timelines, then
  reassess. No story engine work until procedural combat lands. Story work
  until then is writing and specs only. See
  `docs/story_growth_rulings_2026-12-08.md`.
- Narrative requirements are recorded in the combat and negotiation specs
  without raising their priority: guard and escort promises, civilian escort,
  and temporary safe conduct. See
  `docs/negotiation_promises_addendum_n1_narrative_requirements.md` and
  `docs/procedural_combat_addendum_n1_civilian_escort.md`.
- Combat maps (2026-12-08 and 2026-12-09): one combat tile is about 2 metres.
  Buildings are full cover. Maps are blocked out now and get finished art
  later. A place is authored at real size and the fight's playable area is
  cut out of it. A fixed play area suits most fight types. Advancing play
  areas are used where they fit. There is no tile budget yet.
- Card and hand design is outside the combat overhaul.
- Break points (morale) were dropped on 2026-11-23. The slay objective took
  their place.
- Only a guard held by an archmage's own soldiers offers "Force it" or "Slip
  past". Other guards are fought.
- Leaving a fight: each unit reaches the exit itself, leaves with one click,
  and pays movement to do it.
- Tactical rules are deterministic where a choice exists between a threshold
  and a roll.
- Balance constants are starting values. They are tuned by play, not by
  analysis.
- Placeholder visuals follow one channel per kind of thing: a boundary is a
  wall or line, an area is a ground pattern, a place is a shape or icon,
  changing state is motion, and colour means ownership only. See
  `docs/field_visual_vocabulary.md`.
- The field uses free movement over guarded terrain with no drawn node graph.
  See `docs/province_field_v1.md`.
- The MacBook is the performance target. See `docs/performance_targets_v1.md`.

## Open rulings

- PG2 and PG3 of the procedural combat integration (skipping the objective
  interface and the utility AI) are not ruled. Magos considers both important
  and wants the reasons for skipping before ruling.
- Readability style guide rulings RG1 to RG4
  (`docs/readability_style_guide_v1.md`).
- Whether the emergency extract from the field stays (raised 2026-11-10).
- What slipping past a guard is for. Played on 2026-11-24 and judged "ok",
  with the purpose unclear.
- Class capstones are held back until later in the design
  (`docs/class_capstones_v1.md`).
- Whether the six UI rules in README section 8 are all still needed. The
  project moved from Godot 4.6 to 4.8 on 2026-12-10 and runs on Windows. The
  rules were written for 4.6 on the Mac and have not been re-tested there
  under 4.8. Keep following them until they are.

## Known holes in the design record

- Three docs are cited by code and exist nowhere:
  `docs/movement_effects_refactor.md` (cited in `ElementalistEffects.cs`),
  `docs/k1_verification.md` (cited in `CompanionDefinition.cs`), and
  `docs/k2_verification.md` (cited in `CompanionInjurySystem.cs`).
- The files under `claude/` and many under `docs/` were written before the
  2026-08-19 dash purge or outside its scope, and still contain em dashes.
  The purge checks in `CLAUDE.md` cover `Scripts`, `Data`, `Scenes` and
  `README.md` only. Do not copy that punctuation into new text.
