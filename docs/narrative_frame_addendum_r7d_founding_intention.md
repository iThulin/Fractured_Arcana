# Narrative frame addendum R7d: the intention is stated at founding

**Status:** CANONICAL, ruled 2026-10-26 (Magos).
- **What it changes:** it amends R7b in `docs/narrative_frame_addendum_r7_register.md` and narrows R6 (`docs/narrative_frame_intro_finale_v1.md`, section 3, Beat 1).
- **Precedence:** where they conflict, this addendum wins.
- **Why separate:** it is recorded on its own, as R7 was, so the earlier reasoning stays readable.
- **Amended the same day by R7e** (`docs/narrative_frame_addendum_r7e_intention_first_goal.md`): the intention no longer sets the practical, every candidate sits the common one, and the founding screen shows the seven schools locked. The rest of this addendum stands.

**Why it changed:** the 2026-10-26 playtest note, "The choice of a school after you already have selected your school in the first screen feels weird." Two screens asked about a school:
- the founding screen's browser, a reader locked to Adept since 2026-08-04
- the Examiner's question at Beat 1

## The ruling

- **The intention is stated on the founding screen.** The browser offers all eight schools (R7e: with the seven shown locked), plus "Leave my intention unstated" (R7b's "declines to say"). The guild still founds as an Adept (A1): the mark is an intention, never the guild's school.
- **At Beat 1 the Examiner reads it back** from her copy of the schedule instead of asking: *"Before the board sits, a formality they will ignore. The discipline you intend to be named, as you filed it: {school}."* Her reply is the line the question already had for that school, so the nine replies are unchanged.
- **R6 is narrowed.** "There is no school-selection screen here or anywhere at new game" now means there is no screen that selects the guild's school. The founding screen states an intention, and it confers, grants and locks nothing.

## Unchanged from R7b

- **Recorded, never binding.** It set the prologue's practical (as amended 2026-10-13) until R7e withdrew that. It is now the first goal.
- **The Register writes it in the margin,** in your own hand, on the morning of Commencement. It is still the Register's first entry.
- **Permanent and unrevisable.**
- **Vocabulary:** "intend", never "choose", "pick" or "select". The founding screen says "state" and "intend".
- **The callbacks** are unchanged (the R7b table, and `docs/chronicle_part_one_v1.md`).

## As built (2026-10-26)

- **Storage:** the meta flags the question always wrote, not the `EternalLedger.StatedIntention` string R7b named:
  - `stated_intention_set`
  - `stated_intention_<school>` or `stated_intention_unstated`
  - plus `stated_intention_founding`, which routes Beat 1 to the read-back
- **Fallback:** a save founded without an intention is still asked. That covers an older save mid-prologue, a debug save, and a host that skips the founding screen.
- **Details:** `docs/prologue_founding_and_checklist_v1.md`.
