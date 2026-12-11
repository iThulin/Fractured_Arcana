# Progression & Card Acquisition — v1.1 amendments (CANONICAL)

**Status:** Canonical as of 2026-08-04, user-ruled. Amends
`docs/progression_card_acquisition_v1.md`. Where the two conflict, **this document
wins** for §4 and §7; v1 stands unchanged everywhere else.

These are the deltas that emerged from *building* §5–§7. Recorded separately rather
than by rewriting v1, so the reasoning in v1 stays legible and only the rulings move.

---

## A1 — The Adept start is RULED HARD, and my §7b argument for it was wrong

**Ruling (user, overruling my recommendation):** every guild begins undeclared, as an
Adept. `NewGameScreen` is no longer a picker — the confirm always creates the guild as
Adept.

**Amended twice on 2026-08-04 (post-playtest), final form: the browser with a
lockout.** The first "reader" form (schools shown, selection meaningless) failed in
playtest — it kept picker affordances, so selecting a school and receiving an Adept
read as a bug. A minimal founding screen (no browser) shipped briefly and was ruled
back the same day: *"I liked the last class select better — just add a lockout."*
Final: the 8-school browser stays for reading, non-Adept schools render `🔒` and
dimmed at the list level, the locked detail line names the Grand Hall path, Adept is
gold-marked "you begin here", and the confirm button reads **"Found the Guild — as
Adept"**. The lore paragraphs stay in `NewGameScreen` — **do not quote them next to
DeclarationService output without a lore pass; several identities contradict roster
canon** (e.g. "Ondria Vell" vs Maren Gravesong / The Conductor).
See `claude/session_log_2026-08-04_class_select_cleanup.md` — which also records the
real playtest bug: `CampusGuildPanel.Refresh()` had zero call sites, so the entire
Disciplines section had never rendered in any build.

**Retract the §7b reasoning.** v1 §7b claimed *"you are canonically undeclared, so
Adept-as-start IS the story."* That contradicts `narrative_frame_intro_finale_v1` §3
Beat 1 — *"School choice = your graduating discipline."* I read the fiction to fit the
mechanic I wanted, and cited a doc that says the opposite.

**The reconciliation that actually works** (and which the ruling rests on): Beat 1's
trial is an examination in the **fundamentals**, not in a discipline. The conferral in
Beat 2 is the moment a discipline would have been named, and that is precisely what the
Sundering interrupted. The Adept flavor already authored in `NewGameScreen` carries this
without a word changed — *"An Adept knows a little of everything and is constantly in
the process of learning that 'a little of everything' is what people say when they mean
'not enough of anything yet.' They will become something, probably."*

**Reconciliation DONE (2026-08-04).** `narrative_frame_intro_finale_v1` is amended:
the ruling is now **R6** in that doc's canon-rulings section, Beat 1 is a general
examination in the common curriculum, §4's mechanic→fiction table gained rows for the
Adept start, declaration, and Regalia, §6 notes that the finale's conferral is a
reprise rather than a first, and §8 gained a naming vocabulary (*conferred / named /
declared* — never *chosen* or *picked*). That doc's §9 checklist item 7 records the
closure.

---

## A2 — The faculty gate is TWO legs and a place, not three legs

v1 §7c specified three legs. The third — *"that school's signature building restored"* —
was already cut in v1 §7d because no school-specific buildings exist. v1.1 makes the
final shape explicit:

1. **A faculty source** — a recruited, living companion of that school at
   `ArcStage >= 2`, **or** an archmage of that school at disposition **Allied**.
2. **SchoolMastery ≥ `DeclarableThreshold`.**
3. **The Grand Hall standing** — not a third requirement so much as a *place*. It is
   where declaration happens, checked with `IsFunctional` (Tier > 0 **and** IsPlaced),
   per the codebase's own building-effects rule.

### A2a — Only an ALLIED archmage teaches (RULED, confirmed 2026-08-04)

`ProgressionSweep` credits SchoolMastery for **any** archmage resolution — Allied,
Coerced, or Overthrown. The faculty leg accepts **Allied only**.

*You can compel someone to fight beside you; you cannot compel them to make you their
student.* This is deliberate, and it gives Allied a mechanical value that Coerced and
Overthrown do not have. To keep it a signpost rather than a dead end,
`DeclarationService.Evaluate` detects a Coerced/Overthrown archmage of the target school
and says so directly instead of repeating "bring them to your side."

---

## A3 — SchoolMastery accrues per companion arc STAGE, not only at the capstone

v1 §4's table awarded mastery at arc stage 4 only. That made v1 §7e's stated pacing —
*"first declaration available within cycle one, ~30–60 minutes in, probably off the
first companion recruit"* — unreachable: arc 4 is a completed story, not a recruit.

**Amended award:** `PointsCompanionArcStage = 4`, granted at **every** stage reached
(1–4), one paid-flag per stage. Arc 2 therefore yields 8 points.

**`DeclarableThreshold` lowered from 12 to 8** — exactly two arc stages. Since arc
stage 2 is *also* the faculty threshold, one arcane companion reaching it satisfies
**both legs simultaneously**. That is v1 §7e's pacing, verbatim, rather than aspirationally.

The stage-4 capstone still grants the companion's signature card as Regalia (v1 §6d,
unchanged).

---

## A4 — The cycle-completion award now credits Adept, and that is accepted

`PointsCycleCompleted = 25` is credited to the school the ending cycle was played in.
Under a hard Adept start that is **Adept** for the first cycle or more, so the largest
number in the award table does not contribute to escaping Adept.

**Accepted, not fixed.** It is thematically correct — you spent a year as a generalist
and got better at being one — and A3 makes the first declaration reachable without it.
Revisit only if playtest shows the first declaration landing late.

---

## A5 — Existing saves are grandfathered permanently

A guild created before the gate keeps the school it was running, written as a real
`declared_<school>` flag on load (`DeclarationService.GrandfatherCurrentSchool`), not
merely inferred from `SelectedSchool`. Inferring it would have stripped the school the
moment the player took one Adept cycle.

**Amendment (2026-08-04, class-select round 2):** the grandfather clause plus
`CycleState.SelectedSchool`'s `"Elementalist"` field initializer made every
between-cycles load report Elementalist as declared — `LoadFromSlot`'s fresh
CycleState now sets `SelectedSchool = DeclarationService.StartingSchool` explicitly.

---

## A6 — Debug bypasses (user-requested)

Three buttons in the Guild tab's debug panel. All write to the EternalLedger and save
immediately, so they are **permanent for that guild** — use a scratch slot.

| Button | Effect | Scope |
| --- | --- | --- |
| **Declare All Schools** | Writes every `declared_<school>` flag | Permanent |
| **Unlock All Cards** | Fills `UnlockedCardBlueprintIds` with every blueprint | Permanent |
| **Learn All Spells** | Fills `Grimoire.KnownSpellIds` from `OverworldSpellRegistry` | **Cycle only** — the Grimoire dies with the timeline |

Legendaries are included in the card unlock deliberately: `DraftablePool` drops them
from the draft regardless, so it only makes the card library honest.

---

## A7 — The fragment → school map is RULED (settled 2026-08-04)

All six pairings are user-confirmed. **Do not re-derive these from zone names in a
future session.** Two were already doc-backed; the other four were proposed from the
zone names and ruled correct as proposed.

| Fragment key | Zone name | School | Basis |
| --- | --- | --- | --- |
| `primal` | The Primal Heart | Elementalist | `shard_acquisition_spec_v1` §9 |
| `moment` | The Stilled Hour | Chronomancer | `narrative_frame_intro_finale_v1` R3 — the Moment Eternal |
| `deathless` | The Deathless Reliquary | Necromancer | ruled 2026-08-04 |
| `binding` | The Bound Vault | Enchanter | ruled 2026-08-04 |
| `axiom` | The Infinite Athenaeum | Arcanist | ruled 2026-08-04 |
| `schema` | The Pattern Sanctum | Tinker | ruled 2026-08-04 |

**Druid has no fragment**, and that is intended: seven non-Adept schools, six
fragments. A Druid-main reaches Communion only through Fluency
(`shard_acquisition_spec_v1` §4), which converts a known dead spot into a
build-around incentive.

Consequence now that this is settled: each of the six shard milestones grants a
Legendary of a *known* school, so the §6d supply table is firm. Elementalist,
Necromancer and Tinker keep one spare Legendary each; Arcanist, Chronomancer and
Enchanter sit at exactly zero slack — **authoring a new Legendary for those three is
now a decision with a downstream consequence, not a free addition.**

---

## A8 — Still open

- **The stated intention** (proposed in `narrative_frame_intro_finale_v1` §10, not
  canon). At Beat 1 the examiner asks which discipline you *intend* to take; the
  answer is recorded, never binding, and the conferral that would have made it real
  never comes. **PASSED OVER 2026-08-04** when the founding screen was redesigned.
  Remains unbuilt — do not build without a fresh ruling. (Note: the final
  browser-with-lockout form WOULD give it a natural surface again, if ever revisited.)
- ~~**The Declare screen is a section, not a screen.**~~ Settled in practice
  2026-08-04: the section stays in the Guild panel, got a clarity pass (three-state
  rows with a fixed Teacher/Mastery/Grand-Hall checklist, an Adept row, a declared
  tally, payoff copy) — and, critically, got **wired**: `CampusGuildPanel.Refresh()`
  had zero call sites, so the section had never rendered before 2026-08-04.
- **Per-school campus buildings** remain a later tranche that can deepen the gate
  without ever being required for it (v1 §7d).
