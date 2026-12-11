# Session log 2026-10-15: the angles and the Warden (W4, task 10)

## Done

- **`chronicle_angles_v1`** (`docs/angles_and_warden_v1.md`), built against `main` at `ba8a0bb` with the prologue, Part I, Wenna and all six seats:
  - **Angles 2 to 6** as C2 hall beats, one per placing click, in fixed order (R9), each told through the brought fragment's frame: The Hand (the ward-stone that morning), The Window (Kassian's face once, "Now."), The Reading (the night before, word for word with this save's traitor's shadow ending), The Margin (the Erratum leaves the name blank), The Rushed Hand (the Provost's look).
  - **The Warden arc,** three encounters in The Convergence region's pool (fires today, no wiring): The Road Down (the seventh angle: the Witness stops for one breath), The Ring of Stones, The Land Will Hold ("At the end, the land will hold."). A Druid path at each stage; anyone else gives gold or a night for nothing at the ring. Sets `warden_communion_earned`.
  - **Fragment recover lines:** the six hard-coded counts ("Three remain") replaced by a line sending the fragment home. Same ids, titles and effects.
  - **Two quests:** The Six Angles (objectives rename to the angle names) and The Land Counts Seven.
  - One patch, `encounter_pools_angles.patch`, which applies with Part I's pool patch and the seven audience patches in either order.
- **Part I v1.0.3:** the hall's first report and resting panel are fallbacks, so a placing click always plays its angle; the Binding Thread's frame drops "that morning".
- **Bram v1.0.1:** in both shadow endings his other hand is raised toward the lectern, as in the prologue and angle 6, not in a pocket.
- **`docs/story_wiring_v1.md`:** the `fallback` beat field and its second pass (C1), the angles' story file kind (`arc: angles`), the hall's angles 2 to 6 (C2), and the proposed `excludedFlag` on pool encounters (C5 item 9).
- **Task 9's rulings recorded as ruled** (accepted with the go-ahead, no overrules); the six seat docs and `docs/archmage_arcs_v1.md` re-rendered.
- **Canon sheet v1.6:** task 9 ruled; W4's canon as defaults (§2, §3.6, §4.3, §6.3, §8.1, §8.3, new §8.5, §10.2, §12, §14).
- **Tooling** (in every package's `_build`): `content_w4`, `schedule_w4`, `spec_w4`, `doc_w4`, `render_w4`, `simulate_w4`. The build gains a `prepare` hook (records built from live entries), region-pool seams with region and producibility checks, `requiredSchool` and `spellReward` checks against `main`, replaced live entries checked and counted only where they changed, and `fallback` validation. 23 new faults; 100 in all, every one caught.
- **Delivered:** `angles_warden_v1.zip`.

## Decided as defaults (no ruling yet)

- W4-1 to W4-16 (`docs/angles_and_warden_v1.md`).

## Found

- Part I's hall report and resting panel would have shadowed every later angle (the angle queued behind them). Fixed with the `fallback` field.
- Bram's shadow endings put his casting hand in a pocket, against the prologue. Fixed.
- The Binding Thread's frame said "that morning", which is false for the night-before and weeks-before angles. Fixed.
- The copy rules forbid "communion", so the Warden's boon is called the Warden's Watch on screen; the flag keeps its name.
- Pool encounters cannot be excluded by a flag, so arc stages (the fragment arcs' too) can come round again each reading. Proposed `excludedFlag`.
- The fragment recover beats counted down as if fragments came in one order. Fixed.

## Open

- Rulings W4-1 to W4-16.
- Next: task 11, Parts II and III. II-4 (the Erratum's second message on the Moment Eternal's placement) must be queued, not immediate; reports 2 and 3 should be fallbacks; Part III opens on the fourth angle seen (outline 1.2), which W4 now sets.
- Later: task 12 (finale copy, W6: the shadow flags, `aurel_annotation`, `namer_seventh_layer`, and the Warden's Watch from `warden_communion_earned`) and task 13 (W7: lore bodies, now including `the_hand`, `the_window`, `the_reading`, `the_margin`, `the_rushed_hand`, `the_seventh_angle`, `the_ring_of_stones`, `the_land_will_hold`).
- Rebuild after a workspace reset: unzip `angles_warden_v1.zip`, `seat_arcs_v1.zip` and the prologue package into fresh directories. Build with `python3 -I <pkg>/_build/build_pkg.py spec_w4 <repo> <prologue_pkg> <out> <pkg>/_build --with <every other package>`. Simulate with `_build/simulate_w4.py <repo> <part_one> <wenna> <aurel> <hess> <joren> <namer> <conductor> <engineer> <w4>`, and fault-test with `_build/negtest.py`.
