# Narrative frame addendum R7: the Register and the stated intention

**Status:** CANONICAL, ruled 2026-10-02 (Magos). Amends `docs/narrative_frame_intro_finale_v1.md`. Where the two conflict, this addendum wins for §2, §3 Beat 1, §4, §8 and §10. The frame doc is otherwise unchanged. Recorded separately so the frame's reasoning stays readable, the same pattern as `progression_card_acquisition_v1_1.md`.

## R7a. The Register is canon

**The Commencement Register** ("the Register") is the book the Provost was writing graduates' names into at Commencement (Beat 2: *"Step forward and be written."*). The Sundering stopped it mid-sentence, on the player's name. It is inside the Long Second, so it persists across every timeline (R5).

It can't finish a sentence, so it keeps starting them. It is the game's babbling narrator, onboarding voice, and the record of the unfinished conferral (R6). Full design: `docs/the_register_v1.md`. Combat form for Arcanists: `docs/class_identity_arcanist_v1.md` §2.

**Additions:**
- **§2 Names:** add the row *The babbling book → the Register (the Commencement Register). It is the literal page R6's unfinished sentence is written on.* The name "the Errata" is rejected: too close to the Erratum.
- **§4 Loop fiction:** add the row *The Register remembers across timelines → it was never in the timeline; it is the page you were being written on.*
- **§8 Tone crib:** the Register speaks in the frame's stillness and ink vocabulary (unfinished ink, the margin, the minutes, struck through, written again). It never uses clock imagery; clocks belong to the Astrologer. It follows the naming vocabulary: disciplines are *conferred, named, declared*, never chosen.

## R7b. The stated intention is canon (was a §10 PROPOSAL)

**At Beat 1, the examiner asks which discipline you *intend* to be named into.** The player answers with one of the eight schools, or declines to say.

> **EXAMINER:** "Before the board sits, a formality they will ignore. What do you intend to be named?"

**Rules:**
- **Recorded, never binding.** The answer gates nothing, grants nothing and costs nothing. The board never gets to rule on it (Beat 3).
- **The Register writes it in the margin.** It is the Register's first entry and the last thing it writes before the Sundering. The note is in the margin because the line itself (the conferral) never finishes.
- **Permanent and unrevisable.** It is a record of a frozen moment. Stored as `EternalLedger.StatedIntention`: a school id, or `"unstated"`.
- **Vocabulary:** "intend", never "choose", "pick" or "select" (§8).

**Callbacks (the Register speaks them):**

| Trigger | Line shape |
|---|---|
| First declaration **matches** the intention | The margin note is inked into the line: *"As intended. Let it be written—"* |
| First declaration **differs** | The Register notes the divergence without judgement. If the intended school's faculty source was lost this timeline (companion dead, archmage overthrown), it says so. This is the proposal's main value. |
| Intended school declared **later** | *"The margin note is struck through and written again, in ink."* |
| Intention was `"unstated"` | First declaration: *"No intention was entered. The board would have argued for an hour. Let it be written—"* |
| *(optional)* Finale conferral | A single reference to the margin note, the first thing ever written about you. |

**Cost:** one ledger string, one choice panel in Beat 1, and about 26 lines (8 schools × 3 callbacks, plus the unstated variants) in `Data/Register/barks.json`.

## R7c. Closed and still open (§10)
- **Closed:** the stated-intention proposal (now R7b).
- **Still open:** whether the player's *personal* name is supplied at the finale conferral; Erratum mid-game appearances; frozen-bystander interactivity; the fallen-seat region.
