# Session log 2026-10-14: Wenna's arc (W5) and phone-first docs

## Done

- **Wenna Aldric, The Fifteenth Failure** (task 8): `arc_wenna_v1.zip` and `docs/archmage_arc_wenna_v1.md`, built against `main` at `ba8a0bb`.
  - Six panels: The Curriculum, three examination panels (field, table, road), Number Fifteen, One Hour. Six beats, eleven lines, quest `q_resolve_wenna`.
  - `patches/resolutions_wenna.patch` rewrites `resolution_wenna` (same id, title and verbs). `git apply --check` is clean.
  - The seat kit: the seven steps and the tuning rule the other six arcs follow (task 9).
- **`docs/story_wiring_v1.md`**: one engineering doc for C1 and C2 (moved out of the Part I doc) and C5, the seat-arc wiring (sway fields on choices, a per-reading deed tally with `on_deed`, `on_lunation_turn`, `on_audience_open`, a `screen` argument, two `QuestEvents` lines).
- **Part I v1.0.1**: the story file gains `lineTokens`, the token-to-lines-key map the engine had no way to learn (three tokens use another key). The doc is re-rendered phone-first. Copy unchanged.
- **Canon sheet v1.4**: PI-1 to PI-12 and W5-1 to W5-9 recorded as defaults; §4.4 spelled American; §14 updated (no `firstContactLine`; the audience patch; the outline's Part I deltas).
- **Docs are phone-first now**: summary, rulings as a list, the script with choices as short blocks, every table in an appendix. The build fails a doc with a table before its appendix.
- **Tooling** (in each zip's `_build`): one generic build (`build_pkg.py` plus a spec module per package), a reference C1 scheduler (`c1_reference.py`) that the simulations run over the shipped JSON, shared renderers, and fault injection (34 faults, all caught). New checks: every flag a beat, choice or quest waits on is produced somewhere; every line a beat can reach is keyed on something it supplies; cross-package id, title and quest collisions.

## Decided as defaults (no ruling yet)

- PI-1 to PI-12 were not explicitly ruled; they stand as defaults until overruled.
- Arc compression is gated on knowledge flags (`chronicle_wenna_examined`, `chronicle_number_fifteen_heard`), not dossier tiers, so C5 needs no tier flags.
- Number fifteen played early (unite already open) stands in for the examinations still owed, and stops an unsent curriculum.

## Found

- Part I's story JSON lacked the token-to-key map (fixed in v1.0.1).
- Wenna's live audience counted "fifteen examinations, fourteen marked" against her archmage file's seventeen failures (fixed by the patch).
- `HandleCampusResolutionChoice` returns before applying `SetFlags`, `SetMetaFlags` and `LoreId`, so unite and coerce choices cannot carry them (a constraint; the build enforces it).
- Wenna's hand is "careful script" in the prologue (P4); the arc uses that, not a new description.

## Open

- Rulings W5-1 to W5-9 (`docs/archmage_arc_wenna_v1.md`).
- Next: task 9, the other six seats and five shadow endings. At Wenna's amounts Ondria and Cael fall short of the 45 target, Hess (resistance 0.7) far short, and Bram overshoots.
- Rebuild after a workspace reset: unzip both packages into fresh directories, then `python3 -I _build/build_pkg.py spec_wenna <repo> <prologue_pkg> <out> _build --with <part_one_pkg>` (and `spec_p1` the same way, `--with` the Wenna package). Simulate with `_build/simulate_p1.py` and `_build/simulate_wenna.py`; fault-test with `_build/negtest.py`; render the wiring doc with `_build/render_wiring.py <out_md> <head>`.
