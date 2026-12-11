# Session log 2026-10-14: the other six seats (task 9)

## Done

- **Six seat arcs on Wenna's kit** (task 9), one package and one doc each, built against `main` at `ba8a0bb` together with Part I v1.0.2 and Wenna's arc:
  - **Aurel Pendry, The Unrevisable** (`arc_aurel_v1`): 9 panels, 15 beats, 14 lines. Trials are a town's failing ward (`on_settlement_enter`, a real town only) and a wound (`on_shard_zone`), in either order; then The Sixty Pages (the three errors) and The Annotation.
  - **Hess, The Ninth Ending** (`arc_hess_v1`): 3 panels, 6 beats, 8 lines. No trials: The Crow, a hidden audit of given road deeds, Why She Left at the third (160 raw, lands as 48), Her Chair.
  - **Joren Kall, The Argument's Verdict** (`arc_joren_v1`): 10 panels, 17 beats, 15 lines. Trials are fights won inside weather, two different voices (storm, ice, fire); then What He Told the Storm and Where the Weather Stops (three answers, as lore).
  - **Cael Morn, The Seventh Layer** (`arc_namer_v1`): 10 panels, 14 beats, 11 lines. Three favors in order (their forces met, another seat's audience, an accepted deal), the withdrawn paper as the coerce, Layer Five (45), The Gate. Quest objectives rename themselves (`doneText`).
  - **Ondria Vell, Last Orders** (`arc_conductor_v1`): 10 panels, 13 beats, 15 lines. The bar night, the first two different deeds as last orders, Whose Fault, Twenty-Six.
  - **Bram Korro, Not Yet, But Close** (`arc_engineer_v1`): 9 panels, 13 beats, 12 lines. The next two fights, won or lost; The Third Trial (the governor); Page Forty-Four.
  - Each package patches its own `resolution_<seat>`. All seven audience patches apply together in any order.
- **Five shadow arcs** for the traitor pool, gated on the Eternal flag `coconspirator_<id>`: a shadow ask, a shadow revelation and two endings, "What Did He Show You?" (penance on unite, treachery on coerce), after angle 4 or Part III.
- **`docs/archmage_arcs_v1.md`**: the six together. T9-1 to T9-8 in full, each seat's rulings as one line, the shadow rule, tuning, triggers and packages.
- **Part I v1.0.2**: the first angle has two empty chairs, since the Witness leaves before the naming (prologue P2). The doc counts four road encounters. PI-1 to PI-12 recorded as ruled.
- **Wenna's doc** re-rendered as ruled (W5-1 to W5-9). The data and patch are byte-identical to `arc_wenna_v1.zip` as first sent.
- **`docs/story_wiring_v1.md`**: the task 9 additions (`audience`, `weather` and `given` hook arguments, list-valued `when`, the `traitor` context argument, `QuestObjective.DoneText`) and C3's two lines.
- **Canon sheet v1.5**: PI and W5 ruled; §7.1 the seat arcs, §6.5 the shadow arcs, §4.5 the debate the seats carry, §12 the new rulings, §14 updated.
- **Tooling** (in every package's `_build`): `seatkit.py` (the kit as code, with its checks), `render_seat.py`, a spec and a doc module per seat, `simulate_seats.py` (all six arcs with Part I and Wenna, every trial order and weather, both unite routes, second readings, all five shadow arcs to both endings), `render_overview.py`. The reference scheduler now computes sway in single precision, as `ShiftSentiment` does. 43 new faults, all caught (77 in all).
- **Delivered:** `seat_arcs_v1.zip` (the six seats, Part I v1.0.2, Wenna's package and the docs).

## Decided as defaults (no ruling yet)

- T9-1 to T9-8, AU-1 to AU-6, HS-1 to HS-8, JK-1 to JK-7, CM-1 to CM-7, OV-1 to OV-6, BK-1 to BK-7.
- Tuning: worst completed paths are Aurel 48, Hess 48, Joren 56, Cael 49, Ondria 46, Bram 48 (Wenna 45).

## Found

- The prologue has the Witness leave her chair before the naming, so Part I's first angle was wrong to show one empty chair (fixed in v1.0.2).
- The campus and strategic appliers skip `RevealPois`, so Joren's "strategic reveal" ships as lore (JK-5).
- `CampaignState.CoConspirator`'s comment is stale (still open from the convergence spec).
- `ShiftSentiment` runs in single precision; every amount the arcs use lands where double precision said it would.
- The outline gives Hess's "eight endings" sentence to both her audience and the Warden arc's Communion. It moves to her chair (T9-8); W4 owes the Communion its own line.
- T9-3 changes the mirror beat in the frame doc and the convergence spec: a coerced traitor betrays the hall a second time.

## Open

- Rulings: T9-1 to T9-8 and each seat's (`docs/archmage_arcs_v1.md`).
- Next: task 10, W4: the six angles, the fragment frames and the Warden arc. Angle 4 must match the shadow answers (T9-5), and the Communion needs its own line (T9-8).
- Later: task 11 (Parts II and III), task 12 (finale copy, W6, which reads `shadow_<id>_penance` and `_treachery`, `aurel_annotation` and `namer_seventh_layer`), task 13 (W7: quest, lore and Register bodies; every lore id granted so far needs one).
- Rebuild after a workspace reset: unzip `seat_arcs_v1.zip` and the prologue package into fresh directories. Then run `python3 -I <pkg>/_build/build_pkg.py spec_<seat> <repo> <prologue_pkg> <out> <pkg>/_build --with <each other package>`. Simulate with `_build/simulate_seats.py <repo> <part_one> <wenna> <aurel> <hess> <joren> <namer> <conductor> <engineer>`, fault-test with `_build/negtest.py`, and render the overview with `_build/render_overview.py <out_md> <head>`.
