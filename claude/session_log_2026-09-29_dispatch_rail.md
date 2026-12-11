# Session log 2026-09-29: dispatch rail and a clickable map (field party increment 25)

Mirror of increment 25 in docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md.

Problem (Magos): forces were hard to select, and waystones were hard to hit. He worried a dispatch board would take over from the map. Ruled: build both the rail and the map fixes, with the map remaining where the plan is made.

Root causes: pieces had no pick at all. The ground raycast lands under the cursor, but beacon orbs float 3.6 units above their tile. In Move mode a step-through needed that exact tile.

Map (WorldAtlas3D.Dispatch.cs, partial):
- Screen-space picking runs before the ground ray. Targets are piece bodies and name labels, and beacon orbs, standards and affix letters. Pieces win over beacons.
- A piece hit raises `PiecePicked(id, col, row)`; the castle's id is "castle". A beacon hit raises `TilePicked` on the beacon's own tile.
- `DispatchMarks` rings: blue means step through, pale means walk or march. Cost labels always show on step-throughs, and on hover for the rest. `HighlightDispatch` needs no rebuild.

Rail (StrategicView.Dispatch.cs, partial):
- Docked under the Forces panel, and foldable.
- Shows the verb for where the force stands (Take the field / Sortie from here), then every reachable place with its method and cost, then a count of unreachable places.
- Hovering a row lights its ring. Pressing a row swings the camera there at the same zoom and opens the order.
- A step-through confirm offers "Step through and take the field". Walk and march reuse the existing confirms.

Clicks:
- Unarmed: a click on a piece selects it.
- Move armed:
  - a click on another piece means "go there";
  - a click on your own piece disarms Move;
  - a click within 2 tiles of a step-through target snaps to it, and the confirm offers "Walk to (x,y) instead".
- Walk and march targets never snap.

Logic (DispatchTargets.cs): rows come from `ExpeditionAnchors.All`, one per tile. The method and each refusal come from FieldMarch / CastleMarch; there are no new rules.

Also this session:
- Increment 24 compile fixes: the CS0136 `court` rename in FieldPostings, and `StringName.ToString()` in the place card.
- Removed the stray docs/_to_delete_upstream.bundle and a stale .git/index.lock.

Verification is static only: balance deltas vs HEAD unchanged, em-dash gates clean, no name collisions. In-engine confirm is owed; the list is in the running log.
