# Session log, 2026-10-22: the finale (W6, task 12)

**Asked:** "Ok looks good. Go ahead and start the finale copy" (first sent 2026-10-15, again today). It also ruled PII-1 to PII-9 and PIII-1 to PIII-8 as recommended.

**Delivered:** `finale_v1.zip`, with the finale package, three point releases and seven docs. Everything was built and checked against `main` at `ac7ad6d` (Arcanist cards, one commit past `ba8a0bb`; it touches no story data).

## What shipped

- **`chronicle_finale_v1` (new).** 27 panels, 27 beats and 496 lines on one hook, `on_convergence`, plus one patch: the C3 finale lines for the pool of five, stacked on the prologue's archmagi patch. About 12,000 words written once; filling the traitor and companion lines in per person adds about 5,600 more. It grants eight lore ids.
- **Part I v1.0.4, W4 v1.0.1 and Part III v1.0.1.** Each drops a pronoun the copy had guessed for the traitor, who is whoever the save pinned. Four sentences and one choice label changed in all; everything else is byte for byte the same.
- **Docs:**
  - `docs/chronicle_finale_v1.md` (new; rulings F-1 to F-17 pending).
  - `docs/canon_sheet_v1.md` v1.8: Parts II and III ruled, and the finale's canon added as defaults.
  - `docs/story_wiring_v1.md`: C6, new, is the director's story half.
  - Part II and Part III docs re-rendered as ruled.
  - The Part I and W4 docs note their point releases.

## Decisions to rule (F-1 to F-17, all recommended yes)

- **Wiring and staging.** The finale is data on one hook (F-1). The door is the east doors (F-2). Aurel's annotation makes the spell miss (F-3). Cael's seventh layer turns back the second wave (F-4).
- **Who stands where.** The mirror beat follows the verb (F-5). The council is authored for each of the 21 companions (F-6). The nod finishes at the Gathering (F-7).
- **The conferral.** The stopped line finishes with the guild (F-8). Who speaks it depends on Wenna and the path (F-9). The Examiner gives her opinion (F-10).
- **Kassian.** His entrance (F-11). His end is a chair (F-12).
- **Restoration.** The seal anchor, with a qualifying rule that reconciles both specs (F-13).
- **The rest.** Each world names its cost (F-14). The three fronts (F-15). Defeat keeps the spec's words (F-16). Synthesis keeps on what you learned (F-17).

## Found and fixed while writing

- **Pronouns.** The traitor and the companions were "they" in shared lines, right next to "his own chair". Lines about them are now written once and filled in for each person.
- **Council.** The council's tally had said "three things" for any split. `council_split` now has a stated rule: unanimous, majority (more than half), split or empty.
- **Archmagi present.** A coerced traitor who breaks the glass again no longer counts among "the archmagi who came". One archmage alone gets their own conferral line.
- **Restoration with missing pieces.** It no longer claims six lights, or seven, and zero pieces has its own Threshold and aftermath text.
- **Smaller fixes:**
  - Dominion no longer "comes back through the breach" after the Reckoning.
  - The wizard anchored in the glass is read the morning's count.
  - The minutes no longer open with "And".
  - The dissent panel reads right for one dissenter.
  - Corvin says ten more words, not nine.
- **Companion details grounded in their arcs.** Odile's gate, Brannoc's years, Miro's dreams and Wren's fourth specialization now match the arcs. Hess left her chair "before the wards broke", no longer "a minute before".
- **The build** now rejects a sentence about a variable person that guesses a pronoun. It also counts filled-in lines once.

## Verified

- All 12 story packages rebuild byte for byte against `ac7ad6d`.
- All six simulations pass. The finale's covers 533 finales, every panel and 1,316 director lines, plus every council split, the archmagi present and every pronoun.
- 166 injected faults are rejected (22 of them new).
- The C3 patch fails alone and applies after the prologue's.

## Open

- F-1 to F-17 to rule.
- C6 is the convergence spec's I2 to I6.
- W7 (task 13) writes the lore bodies, including the finale's eight.
- One suggested live fix: the placeholder victory text (`docs/story_wiring_v1.md`, found while writing).
