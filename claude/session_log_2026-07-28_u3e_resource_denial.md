# Session log — 2026-07-28 · U3e, Axis A resource denial

Branch `u3-enemy-identity`, on top of `dfd80c1`. **Written, not yet compiled** — the
cloud container has no .NET and the device bridge's Linux VM has no `dotnet` either, so
`./tools/build-check.sh` has to run on the Mac. Nothing below is verified past a manual
review and a brace/paren balance check.

---

## Rulings taken (spec §9 and §10)

| decision | ruling | why |
|---|---|---|
| `tithe_aura` targeting | **Per-cast, on the casting unit's pool, CLAMPED to MaxMana** | Spec §9's "entity-level" recommendation was based on a wrong model of the code — see finding 1 below |
| `redact` | **Ships, `count: 1`, elite-gated** | You cannot rule on how hand denial feels without playing it; cutting pre-emptively guarantees never finding out |
| `overdraw_ward` shape | **True double activation** | Faithful to the Time Eater; interacts correctly with U3a cycles (burns two beats, which is legible escalation) |
| `EnemySpellCostIncrease` | **Fixed in this phase**, not deferred | |
| `action_tax` floor | **Never below 1 AP, and never raises AP** | Movement costs AP; taxing to 0 traps the unit inside the radius, and "stand elsewhere" is the entire counterplay |
| `binding_geas` cadence | **Per committed move (per AP spent)**, not per turn | Literal reading of "damage on arrival", and what makes "stand and fight" real. Most likely number in the phase to need tuning |

---

## Three findings that changed the plan

### 1. `GameState.EnemySpellCostIncrease` was a dead field

The handoff and spec §2 both assert "the mirror already exists — a player-side tax is a
sibling field, not a new system." **It does not exist in the sense that matters.**
Exhaustive grep returns four hits: the declaration, a doc comment, one write in
`CostModifyEffect`, and the reset. **Zero read sites.** Ritardando's rules text —
*"All enemies are Slowed and their spells cost +1 this round"* — has done nothing since
it shipped.

Worse, the reset sat at the **head of `StartEnemyTurn`**. Ritardando is a Studied half,
so it can only be cast during the player's turn; the reset therefore wiped the value one
frame after the player paid 3 mana for it, before any enemy acted. Two independent
reasons the clause could never have worked.

Both fixed. Enemies pay no mana — their only "spell" is the `ranged_charge`
Channel→Release — so the tax is charged in the currency a caster actually spends: the
channel is **held for N extra activations** before the blast lands (`Unit.ChannelDelayRemaining`,
set at `ExecuteChannelStart`, decremented there, read-only in `PlanWizard`). The reset
moved to `StartPlayerTurn` so the tax spans exactly the enemy phase it was bought for.

**Consequence for §2's seam inventory:** the table's `EnemySpellCostIncrease` row should
be struck. There was no proven cost-modification seam on the enemy side to mirror;
`NextSpellCostReduction` is the only real one, and its shape (pay full, refund after)
cannot carry a tax — see below.

### 2. A tax cannot use the discount's shape

`RulesManager.TryCastWithTargets` implements the Chronomancer discount by **paying full
price and refunding afterwards**. That is safe for a discount, because a discount can
never make an unaffordable spell castable. It is unsafe for a tax: applied at payment
but not at affordability, the player casts a spell they cannot afford.

So the tithe lives in `ManaCost` itself — one static `EffectiveAmount(GameState, int)`
called from **both** `CanPay` and `Pay`. That also means `ManaCost` is now on the hot
path under every cast in the game, which makes the regression run the highest-stakes
item in the playtest guide.

Also corrected: spec §9 recommends taxing entity-level `GameState.Mana`. That dictionary
is a **mirror**, not the live pool — `ManaCost.Pay` writes `s.Mana[caster] = u.Stats.Mana`
after every payment "for any legacy reads". An entity-level tax would be overwritten on
the next cast and ship as a near no-op.

### 3. Spec §7a contradicts spec §8's U3e exit criterion

§8 requires: *"Validator rejects an Axis A key on a `line` unit."* §7a's line roster
authors three Axis A keys onto line units — `censor`/`redact`, `tithe_warden`/`tithe_aura`,
`harrier`/`binding_geas`.

The gate is implemented as §8 specifies (elite/boss only), with the contradiction noted
in a comment at the gate. **Those three §7a entries need promoting to elite, or §8 needs
a documented carve-out, before they can be authored.** Unresolved; it is a content
decision, not a code one.

---

## Also found — pre-existing, NOT fixed

`RegisterSummonHandler` — the legacy summon path for spirits, Tinker constructs and
bonded wildlife — wires **neither `OnDied` nor `OnStruck`**, unlike all three other spawn
sites. Live consequences on the current branch:

- those units never run `HandleUnitDeath`: no death triggers, no memorial creation, no `EnemiesKilledThisTurn`
- they never fire `onStruck`, so **Riposte is silent on them** — which partially undercuts the U3c re-hook verified in last session's Run 4

`OnMoved` **was** wired there (a new event, so no existing behaviour changes, and a geas
that taxes your companion but not your bonded boar reads as a bug). `OnDied`/`OnStruck`
deliberately were not: wiring them would newly route summons through memorials and kill
counters mid-fight, too large a behaviour change for a resource-denial phase. Commented
at the site; wants its own pass.

This is the sweep lesson 5 asked for. It found one.

---

## What was built

**Six keys.** Two are stack effects, four are auras — and the aura/event split is the
load-bearing decision of the phase. `school_grudge` fires on **every card the player
casts** and `binding_geas` on **every step they take**; under R3 a queued trigger opens a
priority window, so routing either through the stack would have been the worst
click-fatigue regression available in this codebase.

| key | trigger | where it lives |
|---|---|---|
| `tithe_aura` | aura (global) | `ApplyEnemyAuras` → `GameState.PlayerSpellCostIncrease` → `ManaCost.EffectiveAmount` |
| `school_grudge` | aura (`AbilityCast` bus event) | `CombatManager.OnGameEvent` → `ApplySchoolGrudge` |
| `action_tax` | aura (radius) | `ApplyEnemyActionTax`, called last in `StartPlayerTurn` |
| `binding_geas` | aura (radius, default board-wide) | `Unit.OnMoved` → `HandleUnitMoved` |
| `redact` | onAttack | `RedactEffect`, with a queue-time viability gate |
| `overdraw_ward` | onTurnEnd | `OverdrawWardEffect` → `Unit.ExtraActivationPending` → `RunEnemyTurn` |

**Ordering decisions worth remembering:**

- `ApplyEnemyActionTax` runs **after** `StartTurn`, `ProcessStatusEffects` and
  `ApplyHazardDamage` — everything with a legitimate claim on this turn's AP has spoken,
  so the tax can only subtract. The floor is computed from what the unit *has*, not from
  its maximum, so a stunned unit at 0 AP is not handed a point back (which would quietly
  cure the status).
- `overdraw_ward`'s second activation refreshes AP **by hand rather than calling
  `StartTurn`** — `StartTurn` runs `TickStatuses`, so a double activation would burn an
  extra turn off every status on the unit. The punish would have come with a free
  cleanse attached.
- The extra activation lands **after** beat 1 is closed out and **before** `onTurnEnd` is
  queued: the unit spends two beats of its cycle rather than one beat twice, and
  `onTurnEnd` stays once per round (otherwise `regrowth` would heal twice on any unit
  carrying both).
- The overdraw charge is **spent, not banked**, at the head of the activation — before
  the negate/postpone/stun branches. A Counterspell answers the overdraw rather than
  deferring it to a round the player has stopped expecting it.
- `HandleUnitDeath` now calls `ApplyEnemyAuras()` for enemy deaths, so killing a tithe
  warden lifts the tax on the same frame. That also fixes bodyguard's stale-guard case at
  the source instead of relying on the null-out fallback in `ApplyDamage`.
- `PlanWizard` only **reads** `ChannelDelayRemaining`; the decrement is in
  `ExecuteChannelStart`. `PlanAllEnemyIntents` is documented safe to call redundantly, so
  a decrement at plan time would burn the delay without an activation being spent — the
  same plan-time/execution-time distinction U3a's `IntentCycleIndex` is built on.

**Legibility (§5d).** U3c and U3d had shipped with **no `AbilityIcons` entries at all** —
every one of their keys rendered as the `●` fallback on the roster row. All sixteen U3
keys now have an icon, drawn only from glyphs already proven to render somewhere in this
UI. Added an `AbilityLines` table as the floor for the inspect panel (the unit's authored
`intelDescription` still wins) and routed `CombatUI` through
`UIContent.DescribeAbility`, so an authored key can no longer render blank. Six new
debug-marker tokens plus `DRAGGED@n`, and the marker legend updated.

**Validator.** Six keys added to `knownAbilityKeys`; four to `auraKeys`; the Axis A
elite/boss gate; and a check that `school_grudge`'s `school` param names a real
`CardSchool` (otherwise the ability is a silent no-op for the whole fight).

**Six debug fixtures**, all `role: "elite"` because the gate requires it:
`debug_tithe`, `debug_censor`, `debug_grudge`, `debug_actiontax`, `debug_geas`,
`debug_overdraw`. They appear in the Combat Debug Launcher automatically —
it iterates `UnitRegistry.AllIds`.

---

## Files touched

`GameStateManager.cs` · `RuntimeInterfaces.cs` · `Unit.cs` · `CombatManager.cs` ·
`CombatManager.Triggers.cs` · `CombatManager.EnemyIntents.cs` · `UnitRegistry.cs` ·
`UIContent.cs` · `CombatUI.cs` · 6 new `Data/Units/debug_*.json`

---

## Next

1. **Build**, then work `claude/u3e_playtest_guide.md`. Run 8 (regression) first — `ManaCost` is under every cast in the game now.
2. **Expect to tune, not to pass.** In descending order of doubt: `binding_geas` 2/move (6 damage for one repositioning turn), `overdraw_ward` n=3 (a burst turn is normal play), `action_tax` radius 2.
3. **Rule the §7a contradiction** — promote the three line units, or carve out the gate.
4. **U3f** — chassis inheritance (spec §6).
5. Scaffolding removal checklist grows to **22** `debug_*.json`.
