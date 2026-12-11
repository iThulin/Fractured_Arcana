# Session Log — 2026-07-22: Cycle Sweep + Log Regroup (Step 3)

## What shipped
Step 3 of the 9-step quest architecture: cycle sweep + log regroup.

### Files modified (4)

1. **QuestData.cs** — Added `Layer` field (string, "Eternal" or "Timeline") and `EffectiveLayer` computed property that falls back to `Permanent` → "Eternal", else "Timeline" for backwards compat with existing quest JSON that doesn't set Layer explicitly.

2. **EternalLedger.cs** — Added `UnfinishedQuestRecord` class (QuestId, Title, Summary, ObjectivesDone, ObjectivesTotal, CycleNumber, CampaignYear, School) and `List<UnfinishedQuestRecord> UnfinishedBusiness` field on EternalLedger. Append-only archive of timeline quests abandoned at unmake.

3. **SaveManager.cs** — Added `ArchiveUnfinishedQuests(CycleState endingCycle)` private method, called from `BeginNewCycle` between LoopRecord archival and CycleState replacement. Iterates all loaded quests, filters to Timeline-layer + Active status, snapshots objective progress, and appends to `Ledger.UnfinishedBusiness`. NOT called from `ContinueCampaign` (holding the timeline doesn't abandon quests).

4. **QuestLogView.cs** — Rewrote `BuildInto` to group by persistence layer instead of category (quest spec §7):
   - **ETERNAL** section — sub-grouped by Category (Story, Fragments, Dossiers, Expansion) for visual structure
   - **THIS TIMELINE** section — header shows "Year N, Lunation M" from `save.Cycle`; sub-grouped by Category
   - **UNFINISHED BUSINESS** section — renders `UnfinishedQuestRecord` entries with abandon glyph (✕), epitaph line ("abandoned at stage 2 of 4, Timeline VI (Elementalist)"), roman numeral cycle numbers
   - Added `AddSectionHeader`, `AddUnfinishedCard`, `ToRoman` helpers
   - `AddCard` and `BuildLoreInto` unchanged

## Design decisions
- Unfinished Business uses roman numerals for cycle numbers ("Timeline VI") matching the game's aesthetic
- Section headers use `UITheme.POINarrative` color, category sub-labels use `UITheme.NegotiationHiddenTerm` (dimmer, subordinate)
- Spacer controls (12px) between sections for visual breathing room
- Epitaph includes school name in parens for multi-school context

## Verification
- All 4 files pass brace-balance check
- API surface verified: all field references in QuestLogView match EternalLedger/QuestData definitions
- Committed to device at correct paths

## Next
Step 4 of the 9-step plan.
