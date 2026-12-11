# Session Log — Steps 7 & 8: Companion Arc Tracker + Archmage Sentiment Pipeline

**Date:** 2026-07-22
**Spec:** `docs/quest_hooks_compendium_v1.md` §7, Steps 7–8

---

## Step 7 — Companion Arc Tracker (flag-driven live projection)

### Design Decisions
- **JSON-driven arc definitions** — each companion has `Data/Companions/Arcs/<companionId>.json` defining stages, encounter IDs, flags, remembrance branches
- **Stateless tracker** — `CompanionArcTracker` derives arc status from save flags (the live-projection pattern used throughout the quest system). No separate arc-state store.
- **Party gating** — expedition encounters require the companion in the active party; quest log shows ALL recruited companions' available missions regardless of party membership (per user directive)
- **Remembrance branches** — each stage can define a `RemembranceFlag` + `RemembranceEncounterId` for cross-cycle variant encounters
- **Hall anchoring** — arc definitions include `HallEligible`, `HallBlockedText`, `HallAnchorFlag` for the Hall of Records integration
- **CompleteStage** — sets CompletionFlag on WorldFlags, RemembranceFlag on MetaNarrativeFlags, applies LoyaltyDelta to companion, syncs Companion.ArcStage, stamps RenownAnchor on arc completion

### Files Created
| File | Device Path | Purpose |
|------|------------|---------|
| `CompanionArcData.cs` | `Scripts/Data/FeatureBuilders/CompanionArcData.cs` | JSON schema: CompanionArcStage + CompanionArcData |
| `CompanionArcLoader.cs` | `Scripts/Data/FeatureBuilders/CompanionArcLoader.cs` | Loads/caches arc definitions from `res://Data/Companions/Arcs/` |
| `CompanionArcTracker.cs` | `Scripts/Data/FeatureBuilders/CompanionArcTracker.cs` | Stateless tracker: StatusOf, AllRecruitedArcs, AvailableMissions, GetStageEncounterId, CompleteStage |

### Key Types
- **CompanionArcStage** — Stage, Title, Summary, EncounterId, RequiresParty, Location (campus/expedition/any), CompletionFlag, RemembranceFlag, RemembranceEncounterId, RequiredFlag, SetMetaFlags, LoyaltyDelta
- **CompanionArcData** — CompanionId, ArcName, ArcSummary, RecruitEncounterId/Flag/Location/RequiredFlag, Stages list, Hall fields, ArcCompleteFlag/MetaFlag
- **CompanionArcStatus** — Derived status: CurrentStage, TotalStages, IsComplete, NextStage, HasRemembranceBranch, IsInParty, IsAnchored

---

## Step 8 — Archmage Sentiment Pipeline + Council Overview UI

### Design Decisions
- **Continuous sentiment scale** — `Dictionary<string, int> Sentiments` (−100 to +100) alongside the discrete `ArchmageDisposition` enum. Sentiment accumulates from player actions; the final resolution happens when the player triggers a resolution encounter.
- **Sway resistance** — per-archmage `SwayResistance` (float 0–1) dampens sentiment shifts. 0 = easily swayed, 1 = immovable. Applied as `delta * (1 - resistance)` with floor to ±1.
- **Resolution gating** — `ResolutionOptions(archmageid)` returns `(canUnite, canCoerce, canOverthrow)` based on sentiment thresholds and corruption levels:
  - Unite: sentiment ≥ 40 AND corruption ≤ MaxCorruptionForUnite
  - Coerce: sentiment ≥ −20 AND < 40 AND corruption ≤ MaxCorruptionForCoerce
  - Overthrow: always available
- **Auto-transition** — ShiftSentiment auto-transitions Unknown → Neutral when sentiment moves off zero
- **No-op on resolved** — ShiftSentiment is a no-op on already-resolved archmages (Allied/Coerced/Overthrown/Corrupted)
- **Council UI** — `CouncilOverviewPanel` (VBoxContainer) with one `ArchmageRow` per placed archmage showing: faction-colored name, school, sentiment bar (ProgressBar −100 to +100), signed numeric label, disposition badge (color-coded by enum), corruption indicator (Clean/Tainted/Spreading/Consumed)

### Files Modified
| File | Device Path | Changes |
|------|------------|---------|
| `CampaignState.cs` | `Scripts/Systems/Campaign/CampaignState.cs` | Added Sentiments dict, GetSentiment, ShiftSentiment (with SwayResistance), ResolutionOptions |
| `ArchmageDefinition.cs` | `Scripts/Systems/Campaign/ArchmageDefinition.cs` | Added SwayResistance field (float, default 0.3), MaxCorruptionForUnite/Coerce fields |

### Files Created
| File | Device Path | Purpose |
|------|------------|---------|
| `CouncilOverviewPanel.cs` | `Scripts/UI/CouncilOverviewPanel.cs` | Council overview UI — Build/Refresh, one ArchmageRow per placed archmage |

---

## Sentiment Wiring (call sites)

ShiftSentiment wired into 8 game events across 3 files:

### ExpeditionManager.cs
| Call Site | Event | Delta | Rationale |
|-----------|-------|-------|-----------|
| `RestoreFromCombat` (after EmitCombatDeed) | Combat won in region | +5 | Player clearing threats helps the archmage |
| `EmitCombatDeed` — patrol slain branch | Killed archmage's patrol | −10 | Direct affront to their forces |
| `EmitCombatDeed` — corruption cleansed branch | Combat on corrupted tile | +4/+8 | Fighting corruption directly aids the archmage |
| `OnNegotiationReturned` — deal accepted | Kingdom-aligned deal | ±5 | Fair deal = favor, exploitative = disfavor |

### CorruptionSpread.cs
| Call Site | Event | Delta | Rationale |
|-----------|-------|-------|-----------|
| `SpreadTerritoryPressure` (before AdvanceCorruption) | Corruption advances | −8 | Chronomancer's influence poisons attitude; placed BEFORE AdvanceCorruption so it fires before the level-3 auto-Corrupted flip |

### KingdomTickSimulation.cs
| Call Site | Event | Delta | Rationale |
|-----------|-------|-------|-----------|
| `ApplyIntervention` | Warfront intervention | +12 (defend success), −8 (seize success), −10 (aid success) | Defending = favor, seizing/aiding attacker = hostile |
| `FallToAggressor` | Kingdom falls | −15 | Major blow — archmage blames player |
| `ResolveWarfront` — repelled branch | Siege repelled | +8 | Kingdom survived |
| `SeizeForGuild` | Guild seizes kingdom | −12 | Taking their kingdom |

---

## Remaining Work

- **Quest log integration** — `CompanionArcTracker.AvailableMissions()` needs rendering in QuestLogView
- **Council tab hosting** — CouncilOverviewPanel needs embedding in CampusScreen or strategic map sidebar
- **JSON data files** — companion arc JSONs, per-archmage SwayResistance values
- **Step 9** — Campus → combat round trip (integration/wiring layer)
