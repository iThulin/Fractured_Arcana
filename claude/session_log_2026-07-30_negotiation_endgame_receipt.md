# Session log — 2026-07-30 (later): Negotiation endgame clarity (receipt + squeeze + live preview)

## Problem (user report)
The resolution popup was word-heavy and confusing — couldn't tell what you'd gain vs what things cost. (Prior readability pass — move markers + dialogue-first log — was confirmed good.)

## Design
One projection source of truth in state; three surfaces read from it, so the numbers always agree:
1. **Live preview line** (above Pass/Shake/Walk Away): "A handshake now signs for: +140 gold · +2 rep · ★★★☆☆", plus tuition status when a spell term is on the table. Answers "what will I get" BEFORE the popup.
2. **Squeeze modal**: replaced the paragraph with a two-line comparison — "Concede & sign: totals" vs "Sign as written: totals" — plus the blink odds and the bristle consequence (collapse warning kept when tension ≥8).
3. **Result panel → receipt**: title "Deal Struck ★★★☆☆" + zone line, then a 4-column ledger (clause | gold | rep | note) with per-clause payouts colored green/red at final PlayerFraction, zone adjustment as its own row (×mult gold, ±rep), HSeparator, then "You walk away with: +X gold · +Y rep [· spell learned]". Notes column: "never read — binds anyway" (hidden), "learned ✓"/"lost — needed a Cordial close" (spell terms), "defanged ✓" (unfavorable at fraction 0), "lost — fully theirs" (favorable at 0), else position label. No-deal outcomes: short title + "nothing gained, nothing lost".

## Changes
### NegotiationState.cs
- `GetGoldOutcome/GetReputationOutcome/GetDealScore/GetStars` refactored to gated wrappers over new ungated `ProjectGold/ProjectReputation/ProjectDealScore/ProjectStars` (identical math/behavior; StarsFor extracted).
- New: `ZoneGoldMult(zone)`, `ZoneRepBonus(zone)` (public static), `TermPayout(term)` (per-clause pre-zone contribution), `ProjectIfConceded(target)` (nudge position −1, project, restore).
### NegotiationManager.cs
- `_dealPreviewLabel` + `RefreshDealPreview()` wired into RefreshAll; hidden at resolution.
- `OnShakePressed` squeeze text rework; squeeze modal 640×370.
- `_resultLabel` (single Label) replaced by `_resultContent` VBox rebuilt at resolution; result modal 660×500. `BuildDealReceipt`/`BuildNoDealResult` + helpers (Signed, StarLine, ZoneColor, GainLossColor, ReceiptCell, AddResultLine, AddReceiptRow).
- StepsDelta/LoreUnlock intentionally excluded from receipt — they pay nothing at resolution (only feed weight derivation).

## Verification
Diff review, helper-collision grep, brace/paren parity vs originals — clean. No compile (no toolchain in sandbox). Numbers consistency: preview = squeeze "as written" = receipt totals by construction.

## Delivery
Bridge offline again at commit time — files delivered as conversation attachments (user applied the previous pass manually the same way). NOTE for next session: on-disk State/Manager were never committed via bridge; before any future bridge commit, RE-STAGE and diff — do not trust old staged mtimes (Manager 1784357876803 / State 1784357876804 are stale).

## Playtest checklist
1. Preview line updates after every exchange; matches receipt totals if you shake immediately.
2. Squeeze modal: concede column = receipt totals after conceding; as-written = preview.
3. Receipt: hidden never-read clause shows its actual cost (red) — the "ouch" is now legible.
4. Cordial close with tuition: spell row "learned ✓" and totals append "· <spell> learned".
5. Hostile close: zone rate row shows gold multiplier and −rep in red.
