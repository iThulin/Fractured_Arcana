# Session log 2026-10-03: Chronomancer slice 7 (lookahead, Overdrawn bank, maturity, round-start snapshot, Adept reveals)

Uncommitted on the Mac checkout on top of 9d6d1ef (stacked on slice 6 + intent-state work). Cumulative patch: `Claude outputs/slice6_7_cumulative_2026-10-03.patch`. Device and cloud mirror verified identical by md5 over all 34 changed files.

## Why
Magos asked why anyone would cast Glimpse when intents are already shown (kind and threat tiles are always visible; a reveal only added the value). Answer: build the doc's §2d lookahead so Glimpse shows something the default view never does, and give the Adept reveal cards permanence. Bundled with the rest of build-order steps 2 and 3 of `docs/class_identity_chronomancer_v1.md`.

## Engine
- **Lookahead (§2d).** `EnemyIntent.NextKind / NextNote / NextRevealed`, filled by `CombatManager.ForecastNextBeat` (new `CombatManager.TimeSight.cs`) in `PlanAllEnemyIntents`. Reads the next IntentCycle key (or the behaviour key); Channel's next beat is Release; ritualists are Unknown. Nameplate shows a "THEN <KIND>" tag with tooltip "Next turn it {note}. Where it strikes is decided when it plans." Hidden until revealed with lookahead, or permanently via `Unit.IntentLookaheadPermanent`.
- **peek_intent** gains `lookahead` and `permanent` params. `IntentTime.Reveal(unit, lookahead, permanent)` routes to `CombatManager.RevealForEffect`; permanent uses the existing `RevealIntent(markPermanent)` hook.
- **Overdrawn Time Bank (§2b).** `FateAttunement.MinCharges = -3`, `IsOverdrawn`, `LoseCharges`. Spending floors at zero (never pushes into debt); SetCharges clamps -3..4; CanPay reads max(0, charges). Start of turn: lose 2 HP per point below zero (HP loss, ignores shield and armor), `KillFromEffect` at 0. Bank UI draws a debt bar in `UITheme.Danger` with "OWE n". New effect `lose_foresight` (TimeBankEffects.cs). `ManaDebtLeafEffect` / `ManaDebtPersistentEffect` and the `mana_debt` key retired.
- **Matured schedules (§2c).** `AlmanacEntry.CasterUnit / TurnsWaited / MaturityPerTurn (2) / MaturityBonus`; `entry.Fire(state)` pins the caster and adds `BonusSpellDamage`. Used by the Almanac tick, Advance, FastForward (Hasten) and EventControl. Almanac list shows ", matured +N damage". Repeating strikes (Foregone Conclusion, Time Walk) do not mature, per doc.
- **Round-start snapshot (§2e).** `Unit.RoundStartTile / RoundStartHp`, recorded at StartPlayerTurn (not on extra turns). New effect `return_to_round_start` {restore_hp, allies_only, all_allies, radius, collision_damage, foresight_cost}. Occupied start tile: the mover stays put; with collision_damage both units take it.
- Barks: `chrono.overdrawn`, `chrono.matured`, `chrono.lookahead`.

## Cards
- **Glimpse** top: "Reveal the next two intents of every enemy within 6." T1 +2 Foresight. T2 Far Sight: every enemy, +2 Foresight, draw 1. T3 Oracle: now targets an enemy, adds Defer (replaces the unimplemented "postpone" text). T4 The All-Seeing Eye: permanent lookahead + Defer + 2 Foresight (the redirect rung was removed: Chronomancer never redirects, §1).
- **Borrowed Mana** top: "Gain 2 mana. Lose 2 Foresight (you may go Overdrawn)." T1 text now matches its numbers on both halves.
- **Rewind** top: "Return target ally or yourself to the tile and HP it had at the start of this round. Spend 1 Foresight." T1 free; T2 Second Chance (+draw 1); T3 Rally Point (every ally, 1 Foresight); T4 Eternal Return (every ally, 1 mana, draw 1).
- **Recoil** top (targeting now plain unit, range 5, enemies): "Return target enemy to the tile it started this round on. If that tile is taken, both units take 4 damage." T1 collision 5; T2 Counterweight adds enemies within 1; T3 Whiplash +3 damage; T4 Kickback radius 2, collision 7, +4 damage.
- **Adept Survey / Flare (Illuminate) / Arcane Sight T2:** every peek_intent is `permanent`; text "Reveal every enemy's intent for the rest of the fight."

## Known gaps (still text-only, out of scope)
- Glimpse bottom "When you would be hit" is a plain shield.
- Rewind bottom "restore HP on break" ladder is text-only.
- Going below -3 is clamped with a log line instead of making the card unplayable (doc says unplayable).
- Doc's "no free Reflex while Overdrawn" holds automatically because free Reflex needs a full bank.

## Next
Remaining §4 rewording (Afterimage, Borrowed Time, Decoy of Hours, Grand Design, Misdirection, Split Second, Temporal Anchor, Time Walk bottom, Undertow) and the 14 new §3 cards. Then the other class engines.
