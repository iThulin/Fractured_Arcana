# Session log, 2026-10-27: apparatus wards and the school checklists

**Asked** (rulings on L1 to L8 from `docs/trial_and_practical_lessons_v1.md`): "L1, dodge. L2, Lets make a ward system that prevents damage until the ward has been removed. This way each goal unlocks more of the machine that can be damaged and it doenst read a s a bug. I would say to divide the healthbar in even secitons based on the number of tasked needed. L3, keep. L4, Keep. L5, Yes give them each a different checklist of goals to unlock the wards on the machine. L6, keep. L7, Default. L8, Keep it out."

**The reading taken.** The session went on without asking; each choice is listed as a ruling (W1 to W7).
- **Wards:** the apparatus starts fully warded, with one even section of its health bar per step.
- **The order:** each finished step breaks the top ward still standing, whatever step it was.
- **The checklists:** each school's are verbs its brief already teaches.

**Built** (as-built record: `docs/apparatus_wards_and_exam_checklists_v1.md`):
- **The wards (L2):**
  - The pass unit of a checklist fight carries `WardSections` and `WardsStanding`.
  - `WardFloor` stops every blow at the top of the highest warded section. Shield and armor still spend first, and the drag preview uses the same floor.
  - The nameplate draws the sections, a veil over the warded ones and the line where the next blow stops, with a WARD chip and tooltip.
  - The log announces the wards, each break and the last one. The Register explains them once.
  - The `held` status and its barks are gone.
- **Moments (L5):**
  - `CombatManager.NoteMoment` counts a step by a key.
  - `RegisterManager.Fire` raises every key it is offered as a moment, so the C4 pass's 16 school keys count with no new hook.
  - Six direct sites raise the rest. Previews never count.
- **A new native step,** `turn_spells`: the most spells cast in one of your turns.
- **The seven checklists:**

| School | Steps |
|---|---|
| Elementalist | Brittle; a brittle hit; a burst |
| Arcanist | Charge; a woven spell; four spells in one turn |
| Chronomancer | a scheduled spell lands; a read; a defer |
| Enchanter | a glyph sprung; a Name; the Name paid; a compelled walk |
| Necromancer | a memorial; a spirit; a spirit's strike |
| Druid | a root; a thorn on growth; a wolf |
| Tinker | a turret; it fires on its own; the frame shoots it; a Conduit Link |

- **Caps and copy:**
  - All seven exams run 6 rounds.
  - Each brief, on the exam page and in the prologue's legacy practical, ends with a wards paragraph that names its steps. The Adept brief ends the same way.
  - Eight intel lines name the wards.

**Written to the Mac:**
- 27 files, none new.
- Before the write, each file matched its starting version byte for byte: 11 from the last pass and 16 from `ea27628`. Each write had a modification-time guard.
- Afterwards, all 27 matched by hash. Neither em dash grep finds anything.

**Checks** (static; no `dotnet` here):
- the lexer
- declarations and the removed members
- JSON round trips, ASCII and bark keys
- step ids against the engine's list, and every moment key raised in code
- every label's card is in its folio
- the em dash greps
- the house-copy words

**Found, not fixed** (the as-built doc, section 10):
- `queue_next_spell_modifier` ignores its cost cut, extra-target and echo fields (high confidence). So Spell Weave never lowers a cost, and Eldritch Catalyst and Arcane Echo only add 3 damage.
- `SpellsCastThisTurn` looks counted twice per cast (moderate confidence).

**Delegated decisions:** D16 to D30, with reasons, in the as-built doc, section 9. Among them:
- The wards are unit fields, not a status, so Dispel Walk and Sap cannot strip them.
- The floor rounds up.
- A step counts the event, not the named card.

**Open:**
- **`dotnet build` and play:** the as-built doc, section 7.
- **Commit from the Mac,** with the two untracked `.uid` files from the E2 to E5 pass (`CombatManager.Exam.cs.uid`, `HallSet.GrandHall.cs.uid`).
- **The empty `.claude_tmp` folder** I left in the repo root earlier this session is still there. Git ignores it, and deleting it needs your hand.
- **Rulings W1 to W7:** the as-built doc, section 11.
- **Carried over:**
  - T3, T4
  - H10, H1
  - the copy pass for `docs/prologue_script_v1.md`
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
