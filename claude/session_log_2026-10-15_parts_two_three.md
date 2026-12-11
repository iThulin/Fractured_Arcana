# Session log 2026-10-15: Parts II and III (W3, task 11)

## Done

- **`chronicle_part_two_v1`** (`docs/chronicle_part_two_v1.md`), The Counter-Reading:
  - **II-0:** Part II opens on the first of four: the counter-lens, the first unmaking, the second angle, or five seats answered (so it always opens before Part III). The Register divides into two volumes; the second is headed The Counter-Reading.
  - **II-1 The Counter-Lens:** at the first quiet campus moment after the observatory is restored, in any part. The sky he reads is script bent around a blank; his margin note, verbatim from the outline; his note to himself, "Read around it."
  - **II-2 The Offered Ending:** a Keeper envoy with a letter in Kassian's hand, once Part II is open and two seats are Corrupted or from the sixth new moon of a reading (Seizure is not built). Refuse ("As read."), accept (comes back unopened at the next new moon: "Not the answer I read. Interesting."), or not yet (the envoy returns every new moon). Quest: The Offered Ending, one objective, "Answer."
  - **II-4 The Second Message:** on the click that places the Moment Eternal, in any part, queued behind its angle; 138 words. The Register calls him "An Erratum".
  - **II-5 The Room That Holds One Chair:** one panel after the message: the tutor's office, one chair, a card in his hand ("For whoever stays."), named the Remembrancer's Hall with its cost written plainly.
  - **II-7 A Second Report:** a hall click with nothing to place, once Part II is open and three pieces are home or after a second declaration.
- **`chronicle_part_three_v1`** (`docs/chronicle_part_three_v1.md`), The Fallen Seat:
  - **III-0:** Part III opens on the fourth angle, five seats answered, or the third reading. The Register's last pages: the page it lacks is in his hand, at the seat where you died.
  - **III-1:** the fallen seat is the Convergence's existing POI, with one new hook (`on_fallen_seat`). A Shut Gate before Part III; from Part III, The Seat That Fell (the stone the town cut, your name first, a righted bowl with rain in it, the gate standing open, the Keepers aside) and The Hall Without a Roof.
  - **III-2 The Study:** his reading room, his voice from the roof (548 words): the Seal opened, not broken; the tourniquet; the cold room with the lamp; the dead he read by name and the one he cannot read; the seep unread; the deaths chosen; the spell was for the sentence, not for her; Aurel right about the reader inside the text; "Come to the Convergence."
  - **III-4:** One Seat Left at six seats (Every Seat Answered at seven at once); the seventh sets `chronicle_all_seats_once`.
  - **III-5 A Third Report:** the fallen seat walked or the fifth piece home.
  - Part III's flag opens every traitor's ending (III-3, the seat packages), with or without angle 4.
- **`docs/story_wiring_v1.md`:** the hook `on_fallen_seat` (FieldMarch), the context arguments `answered_seats`, `corrupted_seats` and `lunations_left`, the hall's reports and the Erratum's message (C2), the Hall's anchoring still owed, and one copy fix found ("refuse the reset" on the Conjunction panel).
- **W4's rulings recorded as ruled** (accepted with the go-ahead, no overrules); `docs/angles_and_warden_v1.md` re-rendered.
- **Canon sheet v1.7:** W4 ruled; Parts II and III's canon as defaults (§3.3, §4.2, §4.3, §4.5, §6.2 to §6.4, §8.1, §8.2, §10.2, §11, §12, §14).
- **Tooling** (in every package's `_build`): `content_p2`, `spec_p2`, `doc_p2`, `content_p3`, `spec_p3`, `doc_p3`, `render_part`, `simulate_p23`; the hook and context arguments in `hooks_common` and `c1_reference`. 44 new faults and Aurel's Part III fault retargeted: 144 in all, every one caught. Every earlier package rebuilds with identical data, and its simulation still passes.
- **Delivered:** `parts_two_three_v1.zip`.

## Decided as defaults (no ruling yet)

- PII-1 to PII-9 (`docs/chronicle_part_two_v1.md`) and PIII-1 to PIII-8 (`docs/chronicle_part_three_v1.md`).

## Found

- Seizure (shard spec P7) is not built, so R10's other two triggers carry the Deal.
- The Remembrancer's Hall is not built: no landmark, building, anchoring scene or carry-over. Every companion arc names a `hallAnchorFlag`; nothing writes one. Quest spec section 8 item 6 still owns the anchoring.
- The fallen seat already exists: the generator places `PoiKind.Convergence` at the convergence kingdom's capital ("the assault on it is a later phase and will hook here"). In expeditions it maps to no POI type.
- `AllArchmagiResolved` counts Corrupted seats as answered ("allied, bought, emptied, or lost"), so the story counts them the same way.
- The Astrologer's dossier objectives are written for fallen archmagi, and a choice cannot reveal the next hint in order, so the Deal grants lore instead (as PI-8).
- The live Conjunction panel says "refuse the reset", against the lexicon.

## Open

- Rulings PII-1 to PII-9 and PIII-1 to PIII-8.
- Next: task 12, the finale copy (W6). It reads `shadow_<id>_penance` and `shadow_<id>_treachery`, `aurel_annotation`, `namer_seventh_layer`, `warden_communion_earned` (shown as the Warden's Watch), `kassian_study_heard`, `deal_refused` and `deal_accepted`, and `examiner_report_3` (the nod completes at the Gathering); it sets `chronicle_convergence_entered` and `chronicle_convergence_won`.
- Then task 13 (W7: lore bodies), now including `the_margin_note`, `the_offered_ending`, `not_the_answer_i_read`, `the_second_message`, `the_remembrancers_hall`, `the_class_stone`, `the_fallen_seat` and `the_study`, with W4's eight.
- Engine work owed beyond C1 and C2: the Hall's anchoring (quest spec 8.6), and the fallen seat's assault (afterwards it is ordinary hostile ground).
- Rebuild after a workspace reset: unzip `parts_two_three_v1.zip`, `angles_warden_v1.zip`, `seat_arcs_v1.zip` and the prologue package into fresh directories. Build with `python3 -I <pkg>/_build/build_pkg.py spec_p2 <repo> <prologue_pkg> <out> <pkg>/_build --with <every other package>` (and `spec_p3`, built with Part II beside it). Simulate with `_build/simulate_p23.py <repo> <prologue> <part_one> <wenna> <aurel> <hess> <joren> <namer> <conductor> <engineer> <w4> <part_two> <part_three>`, and fault-test with `_build/negtest.py`.
