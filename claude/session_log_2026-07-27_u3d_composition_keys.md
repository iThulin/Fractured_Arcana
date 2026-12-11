# Session log — 2026-07-27 — U3d: composition keys + the radius-aura pass

Phase U3d of `claude/enemy_identity_spec_v1.md`. Same branch **`u3-enemy-identity`**,
still **uncommitted**. Cumulative for the branch: 9 files, +913/−19, 15 debug fixtures.

## Verification state — COMPILES CLEAN
**`dotnet build` → Build succeeded, 0 errors** (2026-07-28 05:37, confirmed newer than
every edit on the branch, so it covers the bodyguard fix below). The only 2 warnings are
the pre-existing `PainterlyGrassTuner` / `FogOfWarManager` ones; **zero diagnostics from
any file this branch touches.** Static validator: **1428 checks, 0 failures**, including
the whole-tree duplicate-class scan added after the `RetaliateEffect` collision.

**All four phases U3a–U3d now compile clean. None of them have been played.**

U3e was deliberately NOT started. It is the riskiest group in the spec — the six
resource-denial keys are the ones most likely to read as unfair — and it should follow a
playtest of U3c/U3d rather than precede one.

---

## Keys shipped

| key | trigger | mechanism |
|---|---|---|
| `bodyguard` | **aura (radius)** | damage aimed at an ally within R is intercepted by the carrier |
| `ritual` | onTurnEnd | +N attack damage to every living ally, cumulative, **capped** |
| `summon_cadence` | everyNRounds | spawns `count` × `unit` on a clock |
| `field_repair` | everyNRounds | +N armour to the most-wounded living ally |

### The radius-aura pass — `ApplyEnemyAuras()`
U3c's auras (`chitin`, `veil`) are SELF auras, cached on the unit at spawn. `bodyguard`
is the first aura affecting OTHER units, so it forced the recompute pass:

- **Full clear-then-reassign**, not incremental. A guard dying, moving or being displaced
  needs no teardown bookkeeping.
- Called from `StartPlayerTurn` (beside `ApplyItemAuras`) and again at the head of
  `RunEnemyTurn`. Idempotent and O(enemies²) over a handful of units, so extra calls are free.
- **One hop, structurally.** A unit that itself carries `bodyguard` is never assigned a
  guard (`CarriesBodyguard`), so chains cannot form and `ApplyDamage` cannot recurse.
  The invariant holds by construction, not by a guard clause at damage time.
- First guard wins deterministically when two cover the same ward.

### Ritual is capped (spec §9 open decision 2, now ruled)
Default cap **+3**, param `cap`. Uncapped it compounds with `requiem` — which already
stacks — and a six-round siege becomes arithmetic. The marker shows `RITUAL+1(2/3)` so
the ceiling is visible rather than inferred after losing.

### Why `summon_cadence` matters more than it looks
`deathburst` only fires once the unit is dead, so the player never sees pressure
building and cannot choose to race it. A telegraphed cadence (`SUMMON1@1`) is a
decision; a posthumous surprise is not.

### Markers added
`GUARDS-rN` · `GUARDED` · `RITUAL+n(x/cap)` · `SUMMONn@r` · `REPAIR@r`. The `@r`
countdowns are exact, not estimates — `RoundsUntilCadence` reads the same
`roundNumber % n` the trigger uses, so the marker cannot promise something the engine
will not do.

---

## BUG FOUND AND FIXED IN REVIEW (no compiler involved)

Because U3d could not be built, the diff got an adversarial read of the damage path
instead. That surfaced a real defect in the code written minutes earlier:

**`bodyguard` was ordered AFTER the `CombatSim.Active` gate in `Unit.ApplyDamage`.**

Consequence: in a real fight the redirect worked correctly, but the **R22 drag preview
attributed the damage to the ward the player was pointing at**, not to the guard who
would actually absorb it. It compiled, it validated, it ran — and it lied to the player
at exactly the moment they were making the decision.

This is the **second instance of this exact trap in two phases**. Chitin fell into it
via an optional parameter defaulting to 0 at the preview call site. Both share a shape:
*a defensive mechanic that changes the real outcome but is invisible to the simulation
path.* Anything added to `ApplyDamage` from here on should be checked against
`CombatSim.Active` before anything else.

Fixed: the block now sits **before** the sim gate, so `guard.ApplyDamage(...)` recurses
into the gate and records against the guard in both modes. Its `GD.Print` is suppressed
under `CombatSim.Active` so preview runs do not spam the log.

Final order in `ApplyDamage`: **veil → bodyguard → sim gate → redirect/links →
mitigation → tallies → onStruck → onDeath.** Veil sits ahead of the sim gate on purpose
— a veiled unit should preview as taking nothing.

---

## Interactions noted, not changed
- **`mode_shift` overwrites `AttackDamage` from the profile**, so a unit that has been
  ritual-buffed or has requiem stacks loses them on transformation. Arguably correct
  (it is a different unit now), but it is an accident of implementation order rather
  than a decision. Flag for playtest.
- **Bodyguard suppresses the ward's `onStruck`** — the ward takes no damage, so its
  `retaliate` / `mode_shift` never fire while it is covered. This is correct and
  probably desirable (guarding genuinely protects), but it means a guarded thornback
  is inert.
- Auras recompute per phase, so a guard that **moves during the enemy phase** leaves
  stale assignments until the next recompute. Harmless at current radii; would matter
  if a mobile guard with radius >1 is ever authored.

## Fixtures (4 new, 15 on the branch)
`debug_bodyguard` "Interposer" (bulwark, 4 armour, radius 1) ·
`debug_ritualist` (+1/turn, cap 3) · `debug_assembler` (1 Bench Turret / 2 rounds) ·
`debug_fieldmedic` (+3 armour / 2 rounds).

## Smoke-test additions
Put **Interposer next to Ritualist**: shots aimed at the Ritualist must land on the
Interposer. **Check the drag preview names the Interposer** — that is the bug above.
Kill the Interposer and confirm the redirect stops the same round. `Assembler` and
`Field Medic` both show their countdown immediately.

## Riposte re-hooked (2026-07-28, folded in at the user's request)
See the corrected finding in the U3c log. Summary: `ResolveRetaliation` was **not**
uncalled — it was called from `PerformAttack` and `PerformRangedAttack`, both of which
the U2 intent-AI migration stopped reaching. `PerformAttack` now has zero callers;
`PerformRangedAttack` has one (Tinker constructs). So Riposte fired only against a
construct's shot, never against the enemy AI.

**Change:** `ResolveRetaliation` moved onto the single `Unit.OnStruck` hook in
`HandleUnitStruck`, and **both legacy call sites removed** — leaving them would have
double-fired for the one live construct path. `PerformAttack`'s `ApplyDamage` also now
passes its attacker as the damage source, which it needed anyway for U3c.

**Behaviour change to watch in playtest:** Riposte now answers melee, ranged, spells and
constructs alike, and fires against the enemy AI for the first time. Termination is by
the same rule as thorns — `ResolveRetaliation` deals damage with no source, so the
victim's `OnStruck` sees `source == null` and returns.

**`PerformAttack` is now unreachable dead code.** Not removed this session; flagged.

## Still open
- **Rebuild** (the Riposte change landed after the 05:37 build) and run the full
  U3a–U3d smoke test.
- Remove `PerformAttack`, or re-point it, once someone confirms nothing else wants it.
- U3e (six resource-denial keys) and U3f (chassis inheritance) not started.
