# U3e Playtest Guide — Axis A, resource denial

*Revised 2026-07-28 after the first pass. Runs 1–3 passed and drove three design changes;
Run 4 exposed a pre-existing deadlock in the R3 priority code. Both are folded in below.*

Branch `u3-enemy-identity`. Covers the six spec §5a keys — `tithe_aura`, `redact`,
`school_grudge`, `action_tax`, `binding_geas`, `overdraw_ward` — plus `hand_cap` (added
after Run 2), the Ritardando fix, and the priority-window deadlock fix.

**Before you start:**
```bash
cd /Users/ianthulin/Development/Fractured_Arcana
./tools/build-check.sh
```

Setup is identical to `claude/u3_playtest_guide.md`: Campus → **Combat Debug** → every
enemy count to 0 except the ones named → **Stop on enemy triggers** ON → sparse map.

**What is different about this phase.** U3c and U3d could be judged by watching health
bars. Axis A cannot: six of the seven keys act on the player's own hand, mana and action
points, and five of them are **auras that never enter the stack** — no priority window, no
stack strip. The instruments are the **card faces**, the **AP pips**, and the action log.

All seven debug fixtures are `role: "elite"` — the registry gate rejects an Axis A key on
a line unit. A validation failure reading *"Axis A key … on a 'line' unit"* is that gate
working.

---

## Run 0 — the deadlock fix  *(do this first; it costs 60 seconds)*

Field **any** debug elite. Let it attack once so a trigger window opens.

- [ ] With the window open, **mash Space**. The window must close and the stack resolve — Space now routes to Pass instead of silently doing nothing.
- [ ] With the window open, **press Enter, then R**. Log: `[Debug] ResolveTop ignored — the trigger stack is being drained.` The phase must continue normally.
- [ ] The enemy phase completes and the player turn begins. **No hang on the enemy banner.**

> Godot's default map puts Space in both `ui_select` and `ui_accept`, so one press fired
> the rules-engine `Pass()` *and* the debug `ResolveTop()`. The window's exit is
> `_priorityPassed`, which `Pass()` never set, and with a stop set the auto-close branch
> is unreachable — so the debug resolver emptied the stack and the loop spun forever.
> Three independent fixes; this run checks all three.

---

## Run 1 — `tithe_aura`  *(any arcane school; bring a 1-cost and a 3-cost half)*

Field **`Tithe Warden (dbg)`** ×1. Marker `*ELITE* TITHE+1`.

**Passed last pass.** Re-check only the new UI work — the tax used to be invisible in the
hand, because `CardUi` printed and compared the *printed* cost.

- [ ] ⚠ **A 1-cost half's pip now reads `2`, in amber.** Not red — amber means "inflated", red means "you cannot afford it", and they are different facts.
- [ ] ⚠ **A 2-cost half greys out as unaffordable when you have exactly 2 mana.** Previously it read as castable and then failed.
- [ ] A 3-cost half's pip still reads `3`, unmodulated — the clamp. The tax deletes your two-spell turn; it does not delete your big spell.
- [ ] Hover a card to open the full-card view — its mana pip shows the taxed number too
- [ ] **Kill the Warden mid-turn.** Every pip snaps back to its printed value on the same frame.

---

## Run 2 — `redact`, now exiling  *(any arcane school, full hand)*

Field **`Censor (dbg)`** ×1. Marker `*ELITE* REDACT1(exile)`.

The discard version was mechanically free: the hand refills to `MaxHandSize` every turn
start and the card returned in two shuffles. It now **exiles**.

- [ ] Log reads `loses <card> — burned out of the deck`, and reports the remaining deck total
- [ ] ⚠ **Deck total drops by one and stays down.** Cycle the deck twice — the exiled card never reappears.
- [ ] The hand still refills to full next turn (that half was never the problem)
- [ ] Hit a companion who is **not** selected, then select them — their deck is one card lighter
- [ ] Shoot a **martial**, or a companion with an empty hand → **no stack object at all**

---

## Run 2b — `hand_cap`  *(NEW key; any arcane school, full hand)*

Field **`Archivist (dbg)`** ×1 (−2 cards). Marker `*ELITE* HANDCAP-2`.

- [ ] On its first aura pass: log `Hand Limit: capped at 3 (base 5)` for each arcane unit
- [ ] The two excess cards **pulse amber** immediately — you get the whole turn to spend them
- [ ] ⚠ At end of turn the excess is discarded **oldest first** — which is the card you have been holding on purpose
- [ ] Next turn you draw back to **3**, not 5
- [ ] ⚠ **Kill the Archivist** → log `Hand Limit: restored to 5`, the amber pulse clears, and the next draw refills to 5
- [ ] Field it alongside the **Censor**: the cap and the exile compound, but neither breaks the other

> The cap needed almost no new machinery — `DiscardOverflowCards` and `DrawToFull` already
> read `MaxHandSize`. It is recomputed from `BaseMaxHandSize` every aura pass rather than
> adjusted in place, which is what makes the restore-on-death free.

---

## Run 3 — `school_grudge`, now dynamic  *(any school — that is the point)*

Field **`Grudge (dbg)`** ×1. Marker `*ELITE* GRUDGE:player+2`.

`school` is now the literal `"player"`: resolved **per cast against the casting unit's own
school**. Explicit schools are still authorable.

- [ ] Run as **Adept** → casting Adept feeds it. Run as **Elementalist** → casting Elementalist feeds it. Same fixture, both runs.
- [ ] ⚠ **A companion of a DIFFERENT school casting their own school also feeds it** — the grudge answers each caster's own school, per cast, not one school for the fight. Field the wizard plus Elara and check both.
- [ ] ⚠ **A splashed off-school half does not feed it.** That is the counterplay: play your splashes this fight.
- [ ] Three casts in one turn → three grudge lines, **no priority window on any of them**
- [ ] Marker climbs `GRUDGE:player+2(x1)` → `(x2)`; roster chip shows `⚡2`; telegraphed damage rises to match

---

## Run 4 — `action_tax`  *(never reached last pass — the hang came first)*

Field **`Warden of Hours (dbg)`** ×1 (immobile). Marker `*ELITE* TAX-1AP/r2`.

- [ ] Start a turn **inside** radius 2 → one fewer AP, log `Toll of Hours: -1 AP to <unit> (2/3)`
- [ ] Start **outside** radius 2 → full AP, no log
- [ ] ⚠ A unit inside the radius always keeps **at least 1 AP** — it must always be able to walk out
- [ ] ⚠ **Freeze or stun a companion, then start a turn inside the radius.** It must stay at **0 AP** — the tax must not hand a disabled unit a point back and quietly cure the status

---

## Run 5 — `binding_geas`  *(bring a 3-AP martial)*

Field **`Harrier (dbg)`** ×1. Marker `*ELITE* GEAS2/move`.

- [ ] One step → 2 damage on arrival, log `Binding Geas: 2 damage → <unit> (moved)`
- [ ] A 3-AP martial crossing the board → **three ticks, 6 damage.** Once per AP spent, not per tile crossed.
- [ ] ⚠ Hover a move without committing → no damage, no log
- [ ] **Push or pull** a companion → **no geas damage.** Geas answers walking, not being moved.
- [ ] A summoned spirit or bonded beast walking **does** take it (they are player-side units)
- [ ] Enemy movement takes nothing
- [ ] A companion killed by a geas tick dies cleanly mid-move — no stuck input, no second tick

> **6 damage per repositioning turn is the number most likely to be wrong.** If it reads as
> punitive rather than as pressure, try `amount: 1` before judging the key.

---

## Run 6 — `overdraw_ward`  *(any arcane school, full hand)*

Field **`Overdraw Ward (dbg)`** ×1 (n = 3). Marker `*ELITE* OVERDRAW@3cards`.

- [ ] Play **2** cards → `the hour holds (2/3 cards)`, nothing else
- [ ] Play **3** → `it acts twice next round`, marker becomes **`OVERDRAWN>ACTS-TWICE`** for your whole next turn
- [ ] Next enemy phase: **two full activations**, with a log line between them
- [ ] ⚠ **`onTurnEnd` fires exactly ONCE across both activations.** Two "hour holds" lines in a round means turn-end has become per-action, which would also double `regrowth`'s heal.
- [ ] The charge does not stack — marker resets afterwards
- [ ] ⚠ **Stun or Counterspell it while armed** → it loses the extra action entirely: `cannot take its second action (disabled)`
- [ ] ⚠ Apply `slowed`, then trigger an overdraw → after the double activation `slowed` has **one turn burned off, not two**

---

## Run 7 — Ritardando  *(CHRONOMANCER — needs `chronomancer_accelerando`)*

A fix to pre-existing content: the "+1 enemy spell cost" clause has never done anything.
Field any `ranged_charge` caster ×1.

- [ ] No Ritardando → channel (`✦`) releases (`✸`) on the next activation, as always
- [ ] Cast **Ritardando before** the channel begins → `channels under drag — +1 activation(s) before release`
- [ ] Marker reads **`DRAGGED@1`**; the glyph stays `✦` on the turn you expected the release
- [ ] It releases the round after, **onto the originally locked tile** — not re-aimed
- [ ] Cast Ritardando **after** a channel began → that channel is not retroactively lengthened
- [ ] A scripted caster under drag keeps `CYC3/3` through the held beat

---

## Run 8 — regression  *(the one that matters most)*

Zero debug units. One ordinary encounter per tier.

- [ ] No `[Tithe]`, `[Grudge]`, `[Redact]`, `[Geas]`, `[Ritardando]`, `Action Tax` or `Hand Limit` lines anywhere
- [ ] ⚠ **Card pips show printed costs, unmodulated**, and the affordability greying is exactly as before
- [ ] Every unit starts its turn with full AP and a full hand of 5
- [ ] Enemy casters channel one round and release the next
- [ ] ⚠ **`ManaCost` is now under every cast in the game.** Play a full fight: the Time Bank / Foresight path, the first-card equipment discount, and the Chronomancer's `self_next` reduction all still have to behave.
- [ ] ⚠ **`CardUi` now asks `DeckUiManager` for every cost it renders.** Open the deck editor and the card-reward screen — no manager is wired there, so costs must fall back to printed rather than reading 0 or crashing.

---

## Priorities if you run short

1. **Run 0** — the deadlock; everything else is unplayable if it recurs
2. **Run 8** — `ManaCost` and `CardUi` are both on universal paths now
3. **Run 4's stun check and Run 6's `slowed` check** — the two "did it quietly cure a status" traps
4. **Run 2b's restore-on-death** — the aura recompute is what makes `hand_cap` survivable
5. **Run 5's numbers** — expect to tune, not to pass

## Known-untuned numbers

In descending order of doubt: `binding_geas` 2/move (6 per repositioning turn),
`hand_cap` −2 (may be brutal on a 5-card hand), `overdraw_ward` n=3 (a burst turn is
normal play), `action_tax` radius 2, `tithe_aura` +1, `school_grudge` +2,
`redact` count 1 — now that it exiles, even 1 is real attrition against a 10-card deck.
