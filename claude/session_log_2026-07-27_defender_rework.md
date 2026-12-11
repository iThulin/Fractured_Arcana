# Session log — 2026-07-27 — `hold_until_near` rework: defenders never engaged

Playtest report: *"defenders almost never engage and instead just stand around and build armor."*
Confirmed, and the unit was structurally incapable of engaging. Uncommitted in the working tree.

## The defect
`PlanDefender` did exactly two things:
1. Player unit **already adjacent at plan time** → telegraph a strike.
2. Anything else → `Guard`.

There was **no "near" check anywhere** despite the behaviour key's name — the threshold was adjacency
(distance 1), and the unit never closed that distance itself. Its only movement lived in
`ExecuteGuardIntent` and went toward its own **allies** ("rejoin allies" / "protect allies"). It would
never walk toward the player under any circumstance. Decline melee and it did nothing all fight.

The armor was not cosmetic. `Unit.MitigateCore` treats armor as a **1:1 consumable pool** (shield
absorbs, then armor, then HP), and `Guard` granted `GuardArmorValue = 2` per turn with no cap, no
decay, no expiry and no visibility condition. Every turn it was ignored it banked 2 permanent
effective HP while contributing zero pressure.

| turn | effective HP, before | after |
|---|---|---|
| 1 | 32 | 30 |
| 3 | 36 | 30 |
| 5 | 40 | 30 |
| 10 | **50** | 30 |

The `bulwark` tag compounded it: `MayMove` returns false while an adjacent ally is below half HP, so
those chassis planted and skipped even the ally-repositioning.

**Owned:** the 2026-07-27 roster pass took bulwark-tagged pool slots from **29 → 64**, roughly doubling
this behaviour's population. Tier-2 movement then made it conspicuous — everything else covers 3–9
tiles a turn while these stood still. Spread at diagnosis: 147/953 slots (15%) `hold_until_near`, of
which 83 are `generic_defender`.

## User rulings
- **Advance always, like a slow armoured soldier** — drop the "hold" identity.
- **Guard armor only while a player can actually see it.**

## Changes (`CombatManager.EnemyIntents.cs`)
1. **`PlanDefender` advances and strikes by default.** Adjacency check still runs *first*, so a
   defender never abandons the foe beside it to chase a nearer one — that is the shred of identity
   kept versus `melee_advance`. Otherwise it takes an Attack intent on `FindNearestPlayerUnit` and
   closes. Because it now plans `Attack`, the player also gets a real strike reticle and threat tile
   instead of the inert `◆` Guard glyph.
2. **`Guard` is now a fallback, not a default** — returned only when `MayMove` is false (a bulwark
   planted in front of a wounded ally, or an immobile chassis) or there is nothing left to hunt.
   This is what preserves `bulwark` as a distinct thing: it is now the *only* reason a
   `hold_until_near` unit ever stops.
3. **`AnyPlayerCanSee` + `ApplyGuardArmor`** — new helpers. Armor ticks only when some living player
   unit has `grid.HasLineOfSight` to the guard; otherwise it logs "holds position, unwatched" and
   gains nothing. Single funnel, so both the planted branch and the (now near-dead) repositioning
   branch obey the gate.
4. **A bulwark planted mid-advance braces instead of wasting the turn.** If an ally drops below half
   HP after the plan locked, `ExecuteMeleeIntent` previously logged "can't reach its mark" and did
   nothing; it now applies the guard tick.

## Consequence to watch
This is a real difficulty increase stacked on the same day's tier-2 movement: **83 slots of
`generic_defender` that used to do literally nothing now close 3 tiles a turn and swing for 4.** With
AP 2 (speed 1 + melee cost 1) a defender gets exactly one 3-tile move plus one strike — the budget is
exact. Combined with the archmage-pool rewrite, expect the overall difficulty needle to have moved
noticeably; if fights now overshoot, this is the first knob to revisit, not the roster.

`hold_until_near` is now close to `melee_advance` with heavy armor and the adjacency-priority tweak.
That was accepted explicitly in the ruling. If the behaviour catalog feels thinner for it, the natural
re-differentiation is a reach/zone-control rule (advance only within `EffectiveMoveRange + 1`), which
was the option not taken.

## Verification
Static only — no .NET SDK on the device.
- Bracket deltas balance pairwise across all five touched `.cs` files; `PlanDefender`,
  `AnyPlayerCanSee`, `ApplyGuardArmor`, `ExecuteGuardIntent` and `ExecuteMeleeIntent` all close at
  brace depth 0.
- Audited every `Stats.Armor +=` in the combat layer: only two remain — `ApplyGuardArmor` (gated) and
  the Tinker `forge` caster rider (+3 ally armor, unrelated).
- Intent dispatch confirmed: `IntentKind.Attack` → `ExecuteMeleeIntent`, so the new plan routes
  through the tier-2 mover and the charge/pack rider recomputation.

**Smoke test.** Field a `generic_defender` and stand 5 tiles away doing nothing. Before: it guards
forever and the log fills with "braces (+2 armor)". After: it should close the gap over two turns and
attack, and you should never see a brace line unless a `bulwark` is shielding a wounded ally. Then
break line of sight to a planted bulwark and confirm the log reads "holds position, unwatched" with no
armor gain.
