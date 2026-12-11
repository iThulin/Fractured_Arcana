# U3 Playtest Guide — branch `u3-enemy-identity`

Covers U3a (intent cycle), U3b (trigger call sites), U3c (defensive shapes),
U3d (composition keys), and the Riposte re-hook. ~25 minutes if nothing breaks.

**Before you start:** rebuild. The Riposte change landed after the last green build.
```powershell
& "D:\Development\Fractured Arcana\tools\build-check.cmd"
```

---

## Setup — every run

Campus screen → **"Combat Debug"** button → the launcher opens.

| Setting | Value | Why |
|---|---|---|
| Enemy counts | **set every unit to 0 except the ones named in the run** | the action log is the instrument; a mixed fight is unreadable |
| Skip deployment | **on** — except Run 1 | saves time; Run 1 tests `onSpawn`, and deployment *is* the moment |
| Stop on enemy triggers | **on** | opens the stack window on every enemy trigger even with no Reaction cards |
| Map | Sparse / open | keeps line-of-sight and adjacency unambiguous |

Two places to watch: the **action log** (right panel) and Godot's **Output** panel,
which carries the same lines plus `GD.Print` detail. The second line under each enemy's
intent glyph is the debug marker (`CHITIN-3`, `CYC2/3>KIT`, `SUMMON1@1`, …).

**If a run fails, copy the surrounding log lines.** The branch is uncommitted; anything
wrong is cheap to change.

---

## Run 1 — triggers fire once, at the right moment  *(any school)*

Field `Probe Alpha`, `Probe Beta`, `Probe Gamma` — 1 each. **Deployment ON.**

Every line is `[Echo] … fired`. You are checking count and timing, nothing else.

- [ ] **Alpha** — one echo at deployment (`onSpawn`), then one after **each** of its attacks (`onAttack`)
- [ ] **Beta** — one echo when it loses HP (`onStruck`), one at the end of **each** of its actions (`onTurnEnd`)
- [ ] **Beta, armour test** — hit it for less than its armour: `onStruck` must **not** fire. (Absorbed ≠ wounded.)
- [ ] **Gamma** — echo on rounds **2, 4, 6** only (`everyNRounds` n=2), and exactly one on death (`onDeath`)

> Two echoes for one event = the trigger is wired at two call sites. Zero = the call
> site isn't reached. Either is a U3b bug, and everything downstream inherits it.

---

## Run 2 — intent scripts  *(any school; bring Chronomancer or Adept for the stun test)*

Field `Slumbering Thing` ×1, then separately `Master of Three` ×1.

**Slumbering Thing** — non-looping opening `[hold_ground, hold_ground]` → `melee_advance`:

- [ ] Round 1: braces (`◆`), marker `CYC1/2>GRD`
- [ ] Round 2: braces, marker `CYC2/2>ADV`
- [ ] Round 3+: advances and attacks, marker `CYC-/2`
- [ ] It never braces again

> Braces forever = the non-looping fallthrough is broken.

**Master of Three** — looping `[melee_advance, ranged_kite, ranged_charge]`, range 3:

- [ ] Beat 1 melee, beat 2 ranged shot, beat 3 channel (`✦`) → release (`✸`)
- [ ] **`CYC3/3` persists across BOTH the channel and the release** — the half-beat rule
- [ ] After the release it wraps to `CYC1/3>KIT`

> If the index advances on the channel, the release gets planned by the wrong beat and
> the two-turn telegraph is severed mid-cast.

**Stun test** — stun either unit mid-script (Adept `mind` caster or Chronomancer):

- [ ] The fizzled beat is **repeated** next round, not skipped

---

## Run 3 — chitin, regrowth, mode shift  *(Elementalist — needs chip AND burst)*

**`Chitin Wall`** (reduces every hit by 3):

- [ ] A 3-damage card does **nothing**
- [ ] A big hit lands, minus 3
- [ ] ⚠ **Hold a card over it and compare the drag-preview number to the damage that actually lands.** They must match.

> This is the call site that nearly shipped wrong. A mismatch means the preview isn't
> passing `ChitinAmount` into `MitigateCore`.

**`Regrower`** (heals full unless it takes 20 in one round):

- [ ] Chip it for <20 in a round → heals to full at its turn end, log `knits shut`
- [ ] Land 20+ in one round → log `cut too deep to close`, damage sticks

**`Slumbering Guardian`** (immobile, 5 armour → charge, 3 speed, 10 damage at 20 damage):

- [ ] Marker counts down `SHIFT@n` as you damage it
- [ ] At 20 cumulative: log `something gives way` — and it does **not** transform that instant
- [ ] It transforms at the **head of its next activation**; colour grey → red, marker `SHIFTED`
- [ ] **HP carried as a fraction — it must not heal by transforming**
- [ ] It only ever shifts once

---

## Run 4 — thorns, veil, and Riposte  *(Enchanter, + one martial companion)*

**`Thornback`** (3 back to adjacent strikers):

- [ ] Melee it → you take 3, log `[Retaliate]`
- [ ] Hit it, then **push it away in response** → the counter must **not** land

> Adjacency is re-checked at resolution, so displacement genuinely dodges it. If it
> still hits, that re-check isn't working.

**`Veiled Thing`**:

- [ ] Shoot from range → `is Veiled`, zero damage
- [ ] Walk the martial companion adjacent → normal damage

**Riposte — NEW, this fires against the enemy AI for the first time:**

- [ ] Cast Riposte on a companion, let any enemy attack it → `[Riposte] … strikes back`
- [ ] Damage the attacker takes appears **exactly once** (not twice)
- [ ] Riposte damage that kills the attacker does **not** trigger a further riposte chain
- [ ] Riposte expires at the start of your next turn

> Double damage = a legacy call site survived removal. This is the highest-risk item on
> the branch, because it changes a player-facing card.

---

## Run 5 — composition  *(any school)*

**`Interposer` + `Ritualist` together** (place them adjacent):

- [ ] Shots aimed at the Ritualist land on the **Interposer** — log `steps in front of`
- [ ] ⚠ **The drag preview names the Interposer, not the Ritualist**
- [ ] Interposer takes the damage through **its own** 4 armour
- [ ] Kill the Interposer → redirect stops **that same round**
- [ ] Ritualist marker climbs `RITUAL+1(1/3)` → `(2/3)` → `(3/3)` and **stops at 3**
- [ ] Every enemy's telegraphed damage rises as the ritual stacks

> The preview check is the same bug class as chitin — found by review, never played.

**`Assembler`** (1 Bench Turret every 2 rounds) and **`Field Medic`** (+3 armour every 2 rounds):

- [ ] Countdown markers `SUMMON1@r` / `REPAIR@r` show immediately and tick down
- [ ] Both fire on the round the countdown says, not one off
- [ ] Assembler with no free adjacent tile logs `no room to deploy`

---

## Run 6 — regression  *(the one that matters most)*

Zero debug units. One ordinary encounter per tier — skirmish and battle is enough.

- [ ] Enemies behave exactly as before the branch
- [ ] No `[Echo]`, `[Ritual]`, `[Mode Shift]` lines anywhere
- [ ] No marker tokens beyond the pre-existing `MOV/AP/PACK/FLANK/BLWK/SPELL/REQ/ONDEATH`
- [ ] Damage numbers and the drag preview unchanged

> Every pre-U3 unit has an empty `intentCycle` and no abilities, so all of this should
> be inert. Anything that leaks here is a default-value bug affecting all 62 shipped units.

---

## Priorities if you run short on time

1. **Run 6** (regression) — protects everything that already worked
2. **Run 4's Riposte block** — the only player-facing behaviour change
3. **Run 3's chitin preview + Run 5's Interposer preview** — the two review-caught bugs, never played
4. **Run 2's channel/release half-beat** — subtle, and U3e will build on it

## Afterwards

Commit before starting U3e. Even one `wip: U3a–U3d + Riposte` on the feature branch
makes the next phase revertable — four phases in one uncommitted lump is painful to
bisect.
