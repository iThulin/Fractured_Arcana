# Session log — 2026-07-27 — U3c: defensive-shape ability keys

Implements phase U3c of `claude/enemy_identity_spec_v1.md`. Continues
`claude/session_log_2026-07-27_u3a_intent_cycle_u3b_triggers.md` on the same branch
**`u3-enemy-identity`**. **Uncommitted** — 9 files, +644/−19, plus 11 debug fixtures.

## Verification
- **`dotnet build` → Build succeeded, 0 errors.** The only 2 warnings are pre-existing
  (`PainterlyGrassTuner.cs` CS0108, `FogOfWarManager.cs` CS0162); **zero diagnostics
  from any file this branch touches.**
- Static validator: **1366 checks, 0 failures**, plus a new global duplicate-class scan
  (594 classes, 0 collisions).
- **Nothing has been played.** See the smoke test at the bottom.

### The build caught one thing the validator did not
`CS0101`/`CS0111`: `RetaliateEffect` collided with an existing class in `Effect.cs`.
The validator asserted every effect class was *defined*; it never asked whether a name
was defined **twice**. Mine is now **`ThornsEffect`**, and the validator gained a
whole-tree duplicate-class check. Cheap error, but it is exactly the category the
compiler exists for — worth remembering that the U3a/U3b clean build was luck as much
as care.

---

## FINDING: Riposte's hook was orphaned by the U2 intent-AI migration
> **CORRECTION (2026-07-28).** This section originally claimed
> `CombatManager.ResolveRetaliation` had **zero callers** and that Riposte was dead
> code. **That was wrong**, and it was wrong for an embarrassing reason: the check
> grepped for `ApplyRetaliation|TryRetaliate` — invented names — got no hits, and
> treated that as proof. The actual symbol was never searched. Acting on it would have
> introduced a double-fire. Corrected finding below; fix applied in the U3d log.

`ResolveRetaliation` **is** called, from `PerformAttack` (line ~2350) and
`PerformRangedAttack` (~2405), exactly as its doc comment says. The real problem is one
level up:

| method | callers |
|---|---|
| `PerformAttack` | **none** |
| `PerformRangedAttack` | **one** — Tinker constructs (`CombatManager.Constructs.cs:259`) |

The U2 intent-AI migration routed every enemy attack through
`ExecuteIntent → StrikeTile → ResolveStrike` and left both older methods behind. So the
player's Riposte card fired **only against a Tinker construct's shot**, and never once
against the enemy AI. Not dead code — an **orphaned hook**, which is harder to spot:
the call site is right there in a method that simply stopped being reached.

This still belongs to the family the U3b `wiredTriggers` oracle addresses
(`shield_self`/`apply_bleed`; five of seven triggers unwired), but the mechanism is
different and worth naming separately: **a refactor can silently strand a live call
site by bypassing its container.** A "methods with zero callers in the combat layer"
sweep would find `PerformAttack` today and is worth running.

**Fixed in this branch** — see the U3d log. Riposte now hangs off the single
`Unit.OnStruck` hook, and both legacy call sites were removed to prevent a double-fire.

---

## The damage-source problem (what U3c actually required)
Three of the five keys need to know *who* dealt the damage, and `Unit.ApplyDamage`
did not know. It has ~82 callers, so the signature could not change.

**`ApplyDamage(int amount, Unit source = null)`** — optional, so every pre-U3c caller
is untouched. The two paths that know the attacker now pass it:
- enemy strikes: `ResolveStrike` → `victim.ApplyDamage(damage, attacker)` (×2 branches)
- player cards: `DealDamageEffect` → `ApplyDamage(total, s.ActiveCasterUnit)` (×4 sites)

`null` means *no attributable attacker* (DoT, terrain, self-damage); veil and thorns
both treat null as un-answerable and let the damage through. `Unit.OnStruck` widened to
`Action<Unit, int, Unit>`.

## The five keys

| key | trigger | mechanism |
|---|---|---|
| `chitin` | **aura** | flat reduction per damage *instance*, inside `MitigateCore` |
| `veil` | **aura** | negates damage from a source >1 tile away, before mitigation |
| `retaliate` | onStruck | `ThornsEffect` — damage back to an adjacent striker |
| `regrowth` | onTurnEnd | heals to full unless it took ≥threshold HP **this round** |
| `mode_shift` | onStruck | at cumulative threshold, adopt another definition's profile |

### Auras are states, not events
`chitin` and `veil` never enter the trigger stack (units doc §5). They are cached on
`Unit` by **`RecacheSelfAuras()`** at spawn and read inline in the damage path. Only
SELF auras — radius auras affecting *other* units (`bodyguard`, `tithe_aura`) are U3d
and need a real recompute pass.

### chitin lives INSIDE MitigateCore — and nearly shipped broken
`MitigateCore` gained `int chitin = 0` so the R22 drag preview and the real resolution
share one formula. Because the param is optional, **the preview call site
(`CombatManager.cs` ~5100) still compiled while silently passing 0** — the preview
would have understated reduction on every chitin unit, which is precisely the drift
this design exists to prevent. Caught by re-reading the claim, not by a check. Both
call sites now pass `ChitinAmount`.

### One distance formula
`veil` needs distance from inside `Unit`, which holds no grid reference.
`HexGridManager.Distance` is now a thin wrapper over a new
**`public static AxialDistance`**; a second copy of the hex formula is the same drift
`MitigateCore` exists to prevent.

### Three judgment calls
- **Thorns re-checks adjacency at RESOLUTION, not queue time** — so displacing the
  retaliator in response genuinely dodges the counter. That hands the Enchanter's
  push/pull kit a real answer to a defensive shape. Its damage is dealt with **no
  source**, so two retaliators cannot ping-pong.
- **Mode shift carries HP as a FRACTION, not a reset** — a guardian broken open at 20%
  must not heal by transforming. Applied at the **head of its next activation**
  (`ApplyPendingProfile`), never mid-turn: a unit that transformed between telegraph
  and execution is exactly the lie §7a forbids. Once per combat; cycle index resets.
- **`regrowth`'s round tally** resets at `roundNumber++`, after the enemy phase has read
  it and before the player can add to it.

### Registry: the aura two-way check
New `auraKeys` set. Aura keys are **exempt** from the "must have a dispatcher case"
audit (they never reach it), but an aura key MUST use trigger `"aura"` **and** a
non-aura key must NOT. A `chitin` authored as `onStruck` would otherwise validate clean
and do nothing — the bug class above, pre-empted.

### Deviation from the spec
**No `Shift` IntentKind.** The transformation is a state change with a loud log and a
`SHIFT@n` countdown marker rather than a new intent kind only one ability would emit.
Reversible cheaply now that the cycle machinery exists.

## Marker tokens added
`CHITIN-n` · `VEIL` · `THORNSn` · `REGROW>n/rnd` · `SHIFT@n` (damage remaining) ·
`SHIFTED`. Legend updated. These state *why* damage is not landing, rather than leaving
the player to infer it from a health bar that will not move.

## Fixtures (6 new, 11 total on this branch)
`debug_chitin_wall` (chitin 3) · `debug_veiled` (veil) · `debug_thornback` (retaliate 3) ·
`debug_regrower` (regrowth 20) · `debug_shifter` (mode_shift 20 → `debug_shifter_awake`,
immobile 5-armour → charge 3-speed 10-damage) · `debug_shifter_awake` (profile target).

## Smoke test — required
1. **chitin** — hit `debug_chitin_wall` with a 3-damage card: nothing. One big hit: lands.
   **Check the drag preview matches the actual result** — that is the call site that
   nearly shipped wrong.
2. **veil** — shoot `debug_veiled` from range: "turned aside". Walk adjacent: normal damage.
3. **thorns** — melee `debug_thornback`, take 3 back. Then hit it and *push it away in
   response* — the counter should not land.
4. **regrowth** — chip `debug_regrower` for <20 in a round: full heal at its turn end.
   ≥20: "cut too deep to close".
5. **mode_shift** — `debug_shifter` at 20 cumulative damage logs "something gives way",
   then transforms at the **head of its next activation**, not immediately. Confirm HP
   carried as a fraction (no heal) and the marker flips `SHIFT@n` → `SHIFTED`.
6. **Regression** — one ordinary encounter, no debug units: identical to `HEAD`.

## Still open
- Riposte (above) — decision needed.
- U3d: `bodyguard`, `ritual`, `summon_cadence`, `field_repair` + the radius-aura
  recompute pass. U3e: the six resource-denial keys. U3f: chassis inheritance.
- Removal checklist for scaffolding: 11 debug JSONs, `DebugEchoEffect`, the
  `debug_echo` dispatcher case + its `knownAbilityKeys` entry.
