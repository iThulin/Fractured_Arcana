# Session log — 2026-07-29 — Arcanist QueuedSpellModifier damage drain

Same session as RunEventLog + glyph-grid fixes. Diagnosed from a pasted console log (fresh Arcanist guild "Test 02", dustreach, caravan_reavers fight, solo Salordell wipe). **Written to disk uncommitted — user to compile, verify, commit.**

## Symptom
"My spells stopped doing damage." Spell damage decayed monotonically across the fight: Spell Weave 5 → 0 → −5 → −7; Arcane Missile 1 → −11; Cascade Bolt −3/−7; Arcane Lash −3. Negative deals no-op (no HP change), so the Arcanist's whole kit went inert by round 2 and the run died to chip damage (25g forfeited on the wipe — the exact economy failure mode logged in run_event_log's design notes).

## Root cause (fully reconciled against the log — every damage number fits)
`CombatManager.OnCardDroppedOnTile` fires `OnSpellCast` hooks BEFORE the stack drain and `OnSpellResolved` hooks AFTER it. `QueuedSpellModifier` (the "+N damage on your next spell" rider from Spell Weave `+2` / Eldritch Catalyst `+3`) is added to `State.ActiveEffects` DURING the drain, when the queueing spell resolves. Consequence per queueing cast: it misses its own cast's OnSpellCast (never adds the bonus — `[QueuedModifier] Applied` never appears in any log), then its own cast's OnSpellResolved loop catches it: subtracts the never-added bonus from `Unit.BonusSpellDamage`, decrements `AppliesTo` 1→0, expires. Net: each queue-card cast permanently lowered BonusSpellDamage (−2/−3, cumulative −14 by round 4). Verified arithmetic with true bases (Missile 3, Weave 5, Lash 4, Cascade 7 + 3 chain): running totals 0/−2/−5/−7/−10/−12/−14 reproduce every printed damage value exactly. Corollary: **the buff itself had never worked, ever** — this class was subtract-only in practice.

## Fix
`ArcanistEffects.cs` — `QueuedSpellModifier` gains `_armedThisCast`: set true in OnSpellCast when the bonus is actually applied; OnSpellResolved returns early unless armed. Self-consume path dies (modifier survives its creating cast, buffs the genuinely-next spell, then unwinds symmetrically). No CombatManager ordering change needed.

## Adjacent code inspected, left alone
- `OmniscienceAura.OnSpellResolved` (mana refund) and `ChargeCostModifierAura` share the created-mid-drain timing, so each self-fires once on its own cast (e.g. Omniscience refunds its own cost). Plausibly intended ("spells are free"); flagged to user, not changed.
- `TinkerPipelineEffects` OnSpellResolved — same pattern family, unexamined in depth.

## Verification
All hook call sites located (CombatManager.cs ~5400/~5472 — the only OnSpellCast/OnSpellResolved loop). Brace/paren balance checked. Not compiled (no Godot in sandbox) — user compile is the gate. Retest recipe: cast Spell Weave then any damage spell — expect `[QueuedModifier] Applied +2 dmg` on the follow-up and its damage up by 2, with third spell back at base.
