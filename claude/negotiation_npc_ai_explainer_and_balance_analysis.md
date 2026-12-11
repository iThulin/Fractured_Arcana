# Negotiation NPC AI — how it works, why it feels unwinnable, what to fix
2026-07-30 · source: NegotiationState.NpcTurn / ArchetypeBehavior / NegotiationTuning (v2, on-disk) + 20k-run Monte Carlo port (`negotiation_sim.py`, delivered in session)

## 1. The NPC's resources
Three-token pool, shown as mini chips under the portrait. Defaults (Resolve/Guile/Poise): Merchant 2/2/1, Commander 3/1/1, Scholar 1/2/2, Opportunist 2/3/0, Idealist 1/1/2, Survivor 2/1/2. Authorable per encounter (NpcResolve/Guile/Poise, −1 = default). Resolve is renamed per archetype (Greed/Duty/Rigor/Angle/Conviction/Wariness). **Player Offerings add +1 to their Resolve** (except Tinker's armed free Offering) — the "safe" token reloads their counter-pull ammo.

## 2. When and how they choose (strict priority ladder, NpcTurn)
They act after EVERY player action except a paid Patience token (Pass ticks the clock AND lets them act). Ladder:
1. **Poise** — tension ≥ 9 and Poise > 0: tension −1. Board untouched (a "wasted" enemy turn, clause-wise).
2. **Resolve** — any revealed clause at position ≥ 0: drag the max(position × weight) clause back 1 notch; 2 in Hostile; +1 if hardened (Intimidate-into-Guarded last exchange). **Inert while everything is on their side (< 0).**
3. **Guile** — rework the min(position × weight) clause 1 notch their way — with all clauses at −1 that's the HIGHEST-weight clause (your biggest-ticket item). Nothing movable → threat, +1 tension. (Note: Guile/Resolve targeting ignores Hostile seals — their own seal doesn't stop them.)
4. **Gift** — Cordial, once per table: player gets +1 archetype token (M→Offering, K→Demonstration, Sch→Insight, O→Connections, I→Charm, Su→Patience).
5. **Hold** — nothing.
PredictNpcMove (Embassy tier-2 intent line) mirrors this ladder exactly — the tell exists but is building-gated.

## 3. Why it feels impossible (the traps)
- **Everything opens at −1**: sign the opening board and you collect 25% of favorable gold and pay 75% of unfavorable costs. "I pay gold for services" is the arithmetic of signing their opening offer.
- **1:1 exchange treadmill**: your +1 vs their −1 nets zero while Resolve lasts. Wins come from per-exchange efficiency: stance timing (Intimidate on Wavering = 2 pull; Offering on Eager = 2 pull; ANY press into Irritated = 0 pull, +1 tension, token wasted), their wasted turns (Poise/gift/hold), and dry pools (Resolve+Guile is only 3–5 total — after that every pull sticks).
- **Resolve is bait-able**: it always counter-pulls your BEST advanced clause. Lightning-rod line: push a cheap 1-weight clause to 0 first, let it eat their whole Resolve, then advance the real prizes. Real counterplay, invisible in UI.
- **Offering→Resolve loop**: naive sims inflate their Resolve spend from 2.0 to ~4 uses. Preview text mentions it; players don't connect it.
- **Hostile quicksand**: 2-notch counter-pulls, best clause sealed, ×0.8 gold, −1 rep, −3 score, squeeze odds 30%. Cordial: no Irritated in stance bag, gift, ×1.2 gold, +1 rep, +2 score, 75% squeeze. The zone spread IS the game and isn't taught.

## 4. Monte Carlo results (exact port; 4-clause table +90g/w6, +1rep/w1, −60g/w4, +45g/w3, all at −1; 20k runs)
| setup | naive (clock-aware, stance-blind) | informed (stance-timed, rod, Eager-only offers) |
|---|---|---|
| Merchant p8 | +11.6g, 1.0★, 0.6 clauses ≥0 | **+38.8g, 2.0★, 1.6 ≥0** |
| Merchant p5 | −30.6g | −9.4g |
| Commander p8 | +15.3g, 1.3★ | +24.1g, 1.7★ |
| Commander p4 (design-doc patience) | −16.9g | **−13.4g — even informed play loses** |
Caveats: synthetic weights (DeriveWeight on gold makes stars stingy — treat ★ as relative); bot uses no Insight/school moves/Patience tokens, so the human ceiling is higher.

**Verdict**: the system is mostly *illegible*, not rigged — informed play triples naive gold at patience 8. But patience ≤ 5 is close to mathematically unwinnable-positive (3–4 actions can't both drain 3–5 pool points and move clauses). If authored encounter JSONs use design-doc patience (Commander 4, Survivor 3), those tables are the "always down on resources" experience. **Audit Data/Negotiations/*.json patience values** (bridge was down — unverified).

## 5. Fix candidates (not yet implemented)
Legibility (no balance change):
1. "In their sights" marker on the clause Resolve would counter-pull next (same targeting rule, no oracle) + tooltip.
2. Pool-empty signals: grey chip + Scene log line when Resolve/Guile hits 0 ("their Greed is spent — what you pull now, stays") — the "now push!" moment.
3. Ungate a soft version of the intent line (Embassy tier 2 upgrades it to precise).
4. 5-line "how they fight" codex/first-time hint (the ladder, verbatim).
Tuning:
5. Patience invariant: BasePatience ≥ Resolve+Guile+3 (validate at load; warn in console). Commander 4→6, Survivor 3→5.
6. Reconsider Guile targeting (currently snipes your highest-weight clause first — punishing and invisible); lowest-weight targeting is more forgiving.
7. Author starting positions as a mix (some 0) instead of uniform −1.
