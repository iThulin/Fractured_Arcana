# Session log — 2026-08-05 — Turn-flag audit (follow-up to the turn-order ruling)

Sibling of `claude/session_log_2026-08-05_turn_order_ruling_and_patches.md`, which shipped the
four combat patches and flagged two of these. A third turned up while wiring the second.

**The common defect: per-turn boolean flags on `Stats` whose two halves (set / reset) were
never both wired.** This is the same class as `HasSwitchedStanceThisTurn`, fixed 07-29, where
a flag was set in `TrySwitchStance` and never cleared so a martial could switch once per
COMBAT. That fix treated one instance; nobody swept for the rest. There were three.

| field | had a reset? | had a setter? | consequence |
|---|---|---|---|
| `Stats.HasMoved` | no | **no** | Aimed's "requires no movement" gate never fired, ever |
| `Stats.HasActed` | yes | one narrow effect only | flag lied; unusable by name |
| `Stats.HasPlayedCardThisTurn` | **no** | yes | FirstCardCostReduction worked once per combat |

---

## 1. `Stats.HasMoved` — DELETED, Aimed retargeted

Declared at `Unit.cs:37`, read at exactly two sites (both the Aimed stance), assigned true by
nothing in the repository. Verified against the LIVE working copy via a device-side grep, not
just the GitHub mirror, so uncommitted files were covered.

Consequence: `StanceSpecialTag.AimedRequiresNoMove` has never once blocked an attack, and the
matching damage-bonus clause has never once removed the bonus. **Aimed has been strictly
better than designed for its entire life.** Every stance playtest to date was run against a
version with no drawback.

Both readers now test `attacker.TilesMovedThisTurn > 0`, which is genuinely maintained —
reset in `StartTurn`, accumulated in `TryMoveTo` — and is already the Charge rider's source
of truth, so movement now has one owner rather than two.

**Balance warning:** this is the first build where Aimed's restriction exists. Its
`AttackDamageBonus` was tuned against a stance with no cost. Expect it to need a number.

**Also newly live:** the AP-refund path at the gate (`attacker.CurrentActionPoints += apCost`
after the block) has never executed before. Worth watching that a blocked Aimed shot leaves
AP exactly as it started.

**Note for later:** `CombatManager.EnemyIntents.cs:1226` zeroes `TilesMovedThisTurn` mid-turn
so the Charge rider measures a single action. Enemies do not use martial stances, so it
cannot corrupt the Aimed gate today. If enemy stances ever ship, these two readings of the
same field will collide.

## 2. `Stats.HasActed` — now a real flag

Was reset in `StartTurn` for both teams but set true by exactly one effect
(`Effect.cs:852`, `MoveToTileEffect` with `EndsTurn`). Anything trusting the name got a
value that was almost always false.

Now written at every action seam:

| seam | file | notes |
|---|---|---|
| movement | `Unit.TryMoveTo` | one seam covers both teams |
| martial attack | `CombatManager.ResolveMartialAttack` | beside `HasAttackedThisTurn` |
| stance switch | `CombatManager.TrySwitchStance` | it costs AP, it counts |
| card cast | `CombatManager`, on `ok` from `Rules.TryCastWithTargets` | **the one that mattered** |

The cast seam is the point of the exercise: **casts cost mana, not AP** — `TrySpendAP` has
only three call sites and none is a cast — so before this a wizard could empty its hand and
still read as having done nothing.

Deliberately NOT set by `PlaceOnTile`: being shoved or teleported is something done *to* a
unit, not *by* it. `ComputePreviewDamage` is untouched — it runs the real resolver under
`CombatSim` no-mutation and must not acquire a write.

## 3. `Stats.HasPlayedCardThisTurn` — reset added

Set on every successful cast, cleared nowhere. Read at `RulesManager.cs:301` to gate the
`FirstCardCostReduction` equipment passive, so that item discounted the first card of the
**combat** and then never again. One line in `StartTurn`.

Anyone holding that item has been playing with a strictly worse version of it. If it was
balanced by feel rather than by the tooltip, it is now stronger than it tested.

## 4. End Turn gate switched to the exact test

`IdlePlayerUnits` shipped hours earlier with an AP/mana/tiles heuristic and two documented
gaps. Now `!Stats.HasActed && IsReadyToAct(unit)`:

- `!HasActed` is exact — the free-cast gap and the `action_tax` false-negative are gone.
- `IsReadyToAct` still suppresses the prompt for a unit that *cannot* act (frozen, stunned,
  bound, or simply out of AP with no cards). Nagging about a unit the player is powerless to
  use is how a confirm gate teaches people to click through it.

Still a warning, never a block — Bulwark's brace has to stay playable.

---

## Verification

**Still no compile.** No .NET SDK reachable: the egress proxy 403s the Ubuntu archive, the
Microsoft build feed, npm, and PyPI. `build_order_v4` principle 6 is NOT satisfied. **Open
Godot and build before trusting any of this.**

What was checked:

- C#-aware brace/paren/bracket scanner (comments, char literals, verbatim and interpolated
  strings) — `CombatManager.cs`, `Unit.cs`, `CombatManager.EnemyIntents.cs` all balanced.
- Brace-depth at every touched site: `HasActed` field at class scope in `Stats`; the two
  `StartTurn` resets and the `TryMoveTo` set inside their method bodies; the cast-seam write
  correctly nested at depth 4 inside `if (ok) { if (selectedUnit != null) { … } }`.
- **Device-side grep of the live working copy** after the write-back: zero remaining
  `HasMoved` references outside the tombstone comment; both Aimed sites reading
  `TilesMovedThisTurn`; six `Stats.HasActed` sites (one reset, four sets, one read);
  `HasPlayedCardThisTurn` set/reset now paired.

## Smoke test

1. **Aimed** — enter Aimed, move one tile, attack: must be refused with *"Aimed requires no
   movement this turn"* and AP must be unchanged afterward. Attack without moving: allowed,
   with the bonus. Before this build the first case silently succeeded, at full bonus.
2. **First-card discount** — equip a FirstCardCostReduction item, cast two cards a turn for
   three turns. The first card of *each* turn is discounted, not just the first of the fight.
3. **End Turn gate** — a wizard that casts but never moves must NOT be warned about. A
   frozen companion must NOT be warned about. An untouched companion must be.
4. **Regression** — Charge still reads `TilesMovedThisTurn >= 2` and still fires; the two
   consumers of that field must not have started fighting.

## Standing recommendation

Every per-turn flag on `Stats` and `Unit` needs both halves wired and a smoke test that
crosses a turn boundary. Three of four were broken. The remaining ones —
`HasAttackedThisTurn`, `HasAttackedThisCombat`, `HasSwitchedStanceThisTurn`,
`TilesMovedThisTurn`, `BonusMoveRange` — were spot-checked and look correctly paired, but
that was a read, not a test.
