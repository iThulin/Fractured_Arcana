# Session log, 2026-10-27: what the trial and the common practical teach

**Asked:** "First the "step off her marked square" portion of the tutorial doesnt seem to work particularly well, and the ability to cast a reflex spell is limited because the proctor's spells dont hit every turn end. Instead of channeling can we make her attacks automatically hit at the end of her turn. Then for the adept tutorial the quest is to just break the arm, but there is nothign being learned about the class mechanics or the game flow."

**The reading taken.** The session went on without asking; each choice is listed as a ruling.
- **"Automatically hit":** her spell lands wherever you stand, every turn. A Reflex teleport in her window still dodges it.
- **"Class mechanics":** the fundamentals' four answers, as checklist steps.
- **"Game flow":** two parts: the practical's mark-and-answer rhythm, and the deployment and opening-hand choices that the prologue had switched off.

**Built** (as-built record: `docs/trial_and_practical_lessons_v1.md`):
- **The trial:**
  - A new `unerring` behavior tag: no marked square, it re-aims at the mark when it fires, and it is never refused.
  - The Examiner loses her brace-then-channel opening and is tagged `unerring`, so her spell lands every turn and opens a Reflex window each time.
  - "Step off her marked square" became "Block her spell (shield or armor)".
  - Her rules speech, her intel line and both part-one verdicts were reworded.
- **The common practical:**
  - The Caster Arm marks your square every turn: 4 damage, 36 HP, range 12, 6 rounds.
  - A checklist of four answers: step off its marked square, cancel it (Counterspell), make it pay (Riposte), mark it then hit it (Chalk Mark).
  - It holds at 1 HP, with a new `held` status, until all four are done. Then breaking it is the pass.
  - You deploy and are offered the opening hand, each explained once by the Examiner.
  - The brief is rewritten around the four answers.
- **T2:** the Register explains deployment and the opening hand once each after the prologue, unless the practical already did.
- **Riposte, a rules fix:** it now answers every enemy hit, including one the shield or armor took whole, as its card reads. Before, its own 3 shield stopped it answering a blow of 3 or less, which is every blow the Examiner throws.
- **Found:** `skirmisher` and `pinner` were missing from the registry's known tags, which made Assert Units report 21 units. Both are added.

**Written to the Mac:**
- 17 files, none new.
- Before the write, each file matched `ea27628` byte for byte. Each write had a modification-time guard.
- Afterwards, all 17 matched by hash. Neither em dash grep finds anything.

**Checks** (static; no `dotnet` here):
- the lexer
- declarations and member names
- partial-class clashes
- JSON round trips, ASCII and bark keys
- the prologue assert's trial-minute rules
- the em dash greps
- the house-copy words

**Delegated decisions:** D1 to D15, with reasons, in the as-built doc, section 9. Among them:
- `block` replaces `dodge`.
- The hold is a new `held` status rather than `immortal`.
- The hold is implied by the pass unit.
- Riposte no longer answers a friendly blow.

**A mistake of mine, still on the Mac.** Earlier this session I ran a `mkdir` that left an empty `.claude_tmp` folder in the repo root. It is empty, git ignores it, and deleting it needs your hand.

**Open:**
- **`dotnet build` and play:** the as-built doc, section 8.
- **Commit from the Mac,** with the two untracked `.uid` files from the E2 to E5 pass (`CombatManager.Exam.cs.uid`, `HallSet.GrandHall.cs.uid`).
- **Rulings L1 to L8:** the as-built doc, section 10.
- **Carried over:**
  - T3, T4
  - H10, H1
  - the copy pass for `docs/prologue_script_v1.md`
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
