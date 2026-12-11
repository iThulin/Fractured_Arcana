# Session log — 2026-07-30 (later still): Negotiation fairness + legibility pass

## Mandate (user)
"Make it more fair, keep it interesting, actually profitable to play — not strict gain, but the player should feel they influenced the minigame." Full analysis behind these choices: `claude/negotiation_npc_ai_explainer_and_balance_analysis.md`.

## Changes (on top of the endgame-receipt pass)

### Balance (NegotiationState.cs, NegotiationTuning.cs)
1. **Patience floor invariant** — at table-open: `NpcPatience = max(BasePatience, Resolve+Guile+PatienceFloorOverPool)` with new tuning const `PatienceFloorOverPool = 3`. Kills the unwinnable-positive low-patience tables (Commander @4, Survivor @3) while preserving relative archetype identity. Applies regardless of what encounter JSONs author, so the un-audited JSONs are safe either way.
2. **Guile retarget** — was min(Position×Weight), which sniped the player's HIGHEST-weight clause first (punishing, invisible). Now `OrderBy(Weight).ThenBy(Position)`: fine print hits the lightest movable clause, grinding chaff first — matches the "small print" barks and is the biggest driver of the "always down on resources" feel being gone.

### Legibility (NegotiationState.cs, NegotiationManager.cs)
3. **Unified prediction** — new file-scope `enum NpcMoveKind {Poise, Pull, Rework, Threat, Gift, Hold}` + `PredictNpcAction()` returning (kind, target). `NpcTurn` now EXECUTES this verdict and `PredictNpcMove` (Embassy line) formats it — the old "MUST mirror" comment-sync hazard is gone; the tell can't lie.
4. **Always-on soft intent** — category-only read for everyone (`SoftIntent()`); Embassy tier 2 upgrades to the precise clause-naming briefing.
5. **Threat marker on cards** — "⌖ IN THEIR SIGHTS" (red, Pull) / "✎ FINE PRINT COMING" (amber, Rework) in the badge row with tooltips (MouseFilter.Pass). Baiting their Resolve is now a visible play.
6. **Pool-empty signals** — Scene log lines on transition to 0, re-armed if an Offering refills Resolve; NPC pool chips at ×0 render at 30% alpha with a "spent" tooltip.

## Monte Carlo validation (sim updated to mirror #1 & #2; 20k runs/row)
| setup | naive | informed | before (informed) |
|---|---|---|---|
| Merchant p8 | +33.7g · 1.6★ | +56.5g · 3.1★ | +38.8g · 2.0★ |
| Merchant p5→7 | +13.8g | +44.2g | −9.4g |
| Commander p8 | +32.9g · 1.7★ | +35.6g · 2.2★ | +24.1g |
| Commander p4→7 | +8.8g | +20.5g | **−13.4g** |
Informed play beats naive everywhere; everything winnable; naive ≈20% of table ceiling, skill ≈ doubles it; Hostile still loses money; walking away still 0. Informed hits the tuning study's 3★ skilled-median target.

## Hotfix (same day): vertical overflow
The pass added ~60px of fixed height (standalone intent row, standalone preview row, taller badge-bearing cards × termsScroll's Disabled vertical scroll — which makes a ScrollContainer's min height track its tallest child) and pushed the Pass/Shake/Walk Away row off shorter screens. Fix (NegotiationManager.cs only, delivered as replacement):
- Intent line moved INTO the conversation header row (replaces the static "THE CONVERSATION" text; tiny font) — zero extra rows.
- Deal preview moved INTO the action row beside the Shake button; text compacted ("Signs now for: +140g · +2 rep · ★★★☆☆ · tuition if Cordial").
- termsScroll: vertical scroll Disabled → Auto (breaks the min-height-tracks-tallest-card growth), min 186→150, Expand/Fill ratio 0.7.
- actionsScroll: min 196→150, Expand/Fill ratio 0.7.
Net ≈ 125px more headroom than the pre-session layout that fit; on genuinely short windows the two strips compress and scroll internally instead of clipping the buttons.

## Verification & delivery
Brace/paren parity clean on all files; no stale Guile targeting; NpcMoveKind consistent; field wiring (_intentLabel/_dealPreviewLabel) verified after the move. No compile (sandbox has no toolchain) — Godot build is the arbiter.
**Bridge**: session is bound to mac-lan; the Windows folder (desktop-2e3anmt, D:\Development\Fractured Arcana) is NOT reachable from this session. Files delivered as attachments (v6 + Manager hotfix v6.1). NEXT SESSION (esp. if started from the Windows desktop app): (1) verify on-disk Negotiation files match v6.1 before further edits, (2) audit `Data/Negotiations/*.json` BasePatience/NpcResolve/Guile/Poise values, (3) commit via bridge with fresh staging.

## Playtest checklist
1. Whole screen fits: Pass / 🤝 Shake Hands / Walk Away visible and clickable; "Signs now for: …" sits beside them.
2. Intent tell now lives above the conversation log; a card shows "✎ FINE PRINT COMING" on the lightest clause at open.
3. Pull a clause to 0 with their Resolve up → "⌖ IN THEIR SIGHTS" appears; their pull lands exactly there.
4. Run their Resolve dry → log line fires, chip greys, intent reads "press your advantage", pulls stick.
5. Commander/Survivor tables last ≥ pool+3 exchanges; average-skill runs sign modestly positive in Strained, clearly positive Cordial with dry pools.
6. On a small window, the clause strip and moves list shrink and scroll internally; buttons never clip.
