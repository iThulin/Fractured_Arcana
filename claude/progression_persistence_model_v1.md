# Fractured Arcana — Progression & Persistence Model (v1, CANONICAL)

**Status:** Canonical as of 2026-07-20, user-authorized (full authority granted to
formalize and to supersede contradicting prior material). Where any earlier doc or
code comment conflicts with this document, **this document wins** and the other
should be reconciled to it. This is a settled design pillar, not a proposal — do not
re-litigate it in future sessions.

---

## 1. Genre & core fantasy

Fractured Arcana is a **roguelite**. Permanent, incremental power growth across
attempts is the **spine of the game**, not a compromise of a "pure" roguelike. The
player is meant to get permanently stronger over many runs until they can finally
defeat a foe that is deliberately **impossible at the start** — the Convergence.

**Theme:** *"Perfecting the timelines you have lost."* Every attempt — won or lost —
leaves the guild permanently stronger. A lost timeline is not wasted; it feeds the
permanent layer, so the next timeline can be perfected further. This is the narrative
skin on standard roguelite meta-progression (cf. Hades, Rogue Legacy, Dead Cells: the
persistent meta-progression *is* the "-lite").

The "loop is the fiction, everything resets" framing from earlier world-refactor docs
is **narrowed**: the *world/timeline* resets, but the *guild's accumulated power*
perfects across timelines. Reconcile older "everything resets each cycle" language to
this.

---

## 2. The two-layer persistence model

Everything is one of two layers. Keeping them distinct is the whole design.

**Permanent layer — survives EVERYTHING, including defeat. The spine.**
Campus buildings & tiers and all their power effects; unlocked card blueprints
(draft-pool breadth); school mastery; **collected shards** (`fragment_<key>_collected`
+ `<key>_trial_passed`, already on `EternalLedger.MetaNarrativeFlags`); lore;
completed quests; renown anchors; loop history; honored dead; deal records.
Grows monotonically. This is what eventually cracks the Convergence.
(Tier 3 — `EternalLedger`.)

**Timeline layer — wiped to a fresh gen-1 world on defeat.**
The current world (terrain, corruption, discovery, staging network); the run deck
(owned/upgraded cards — reseeds to the 10-card starter on reset); items / `Armory`;
companions; gold; kingdom / court / campaign state; the calendar.
(Tier 2 — `CycleState`.)

---

## 3. Amendment to the EternalLedger tier-law

**OLD (now superseded):** `EternalLedger.cs` header — *"Nothing in this file may
grant raw combat power — breadth and knowledge only."*

**NEW (canonical):** The permanent layer **MAY grant permanent, raw combat power.**
The campus is an **intentional, over-time-unbounded power-expansion engine** — the
central meta-progression system. This is already true in code (Training Grounds grants
permanent martial +AP and stance slots; campus effects include `FireSpellBonusDamage`
and `BonusDamageAboveHalfHP`); the old rule was aspirational text the code already
ignored. This document formalizes and embraces it.

Implementers: the `EternalLedger.cs` header tier-rule comment is amended to point here
(done 2026-07-20). The per-field note on `DealRecords` ("Record only — grants no
power") stays — it is accurate for that specific field.

---

## 4. Cycle-end transitions

Three outcomes at a timeline's end:

1. **Victory** (that timeline's Convergence cleared, or the year's win condition met) →
   the player is offered a **press-your-luck** choice:
   - **Continue** — keep the current timeline and push into a harder next "year":
     suppress the world regen, keep `CycleState`, reset only the calendar (lunation 1 /
     phase 0), increment a `CampaignYear`, and run one **escalation pass** (corruption
     floor up, enemy tier/density up). **Do NOT reseed the starter deck on Continue** —
     you keep your built deck, items, world, staging.
   - **Bank / Reset** — start a fresh gen-1 timeline. Permanent layer kept. This is
     exactly today's `SaveManager.BeginNewCycle`.

2. **Defeat** (`CorruptionLoss` / `ConvergenceDefeat`) → **forced reset to a fresh
   gen-1 timeline.** Permanent layer kept. Routes through the existing
   `BeginNewCycle`. This is the press-your-luck downside: pushing a chain and losing
   collapses the *timeline* back to origin (but never the permanent layer).

3. **Abandoned** → treat as Bank/Reset (soft). (Confirm later; not blocking.)

**Architectural consequence:** defeat already does what we want (fresh gen-1 world is
today's reset). The only genuinely new code is (a) the victory-time **Continue** path
that suppresses regen + escalates, and (b) the escalation module. Concentrated in
`SaveManager`, the Conjunction screen, and a new escalation pass.

---

## 5. The defeat boundary (canonical — the line that makes the theme work)

On any reset-to-gen-1 (whether a **Defeat** or a chosen **Bank**), the split is
identical — the two differ only in how they were reached, not in what they keep:

**SURVIVES (permanent layer):** campus buildings & tiers, unlocked blueprints
(breadth), school mastery, **collected shards + fragment flags**, lore, completed
quests, renown anchors, loop history, honored dead, deal records.

**WIPED (timeline → regenerated gen-1):** world map + corruption + discovery + staging
network, run deck (→ starter), items/`Armory`, companions, gold, kingdom/court/campaign
state, calendar.

**Continue is the ONLY path that preserves the timeline.** Bank and Defeat produce the
same reset.

Because collected shards live in the permanent layer, the **sixfold seal accumulates
permanently across all attempts** — you chip shards away over many timelines and never
lose them. The Convergence is the capstone wall.

---

## 6. Press-your-luck chain (the "second year" mechanic)

A **chain** = a sequence of Continues within one persistent world across escalating
years. Corruption is the **forcing clock**: it is near-monotonic (the spread "only
raises"; the sole reducer is a weak council-cleanse echo), so it eventually forces a
loss and caps chain length — for experts too. That is a **feature**: it makes each
Continue a genuine gamble even in an incremental game, and guarantees the chain
terminates.

- **Reward for pushing:** more accumulated timeline power, more campus resources
  banked, more progress toward that world's shards/Convergence.
- **Risk:** a defeat collapses the timeline to gen-1 (permanent layer still kept).

---

## 7. The end goal

**Collect all six shards (permanent) and defeat the Convergence.** Shards bank
permanently across every attempt; the Convergence is the capstone that the permanent
campus power plus a strong timeline eventually clears — the "infallible foe" made
beatable by accumulated growth.

---

## 8. What this supersedes / touches

- **`EternalLedger.cs`** tier-rule comment — amended (2026-07-20) to point here.
- **`SaveManager.BeginNewCycle`** — add the Continue path (keep `CycleState`, reset
  calendar, increment `CampaignYear`, escalate); ensure defeat routes to reset.
- **Conjunction screen** (`StrategicView.ShowConjunction`) — on victory, offer
  Continue vs Bank.
- **New escalation module** — per-year corruption/enemy bump; one legible curve.
- **Prior "everything resets / loop is the fiction" docs** — reconcile to §1 (the
  world resets; the guild's power perfects across timelines).

---

## 9. Open tuning questions (downstream, NOT blocking the model)

These are tuning/detail calls, not challenges to the model:
- **Escalation curve steepness** — the one knob that sets chain length and whether
  Continue stays a live choice. Playtest where power growth and the corruption ramp
  cross.
- **Convergence scaling** — fixed wall (pure power check) vs partial scaling (skill
  still matters at the capstone)?
- **Per-year Continue condition** — survive-to-Conjunction, or win a Convergence each
  year?
- **Abandoned-outcome** handling.
