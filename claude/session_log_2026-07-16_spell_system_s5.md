# Session Log — 2026-07-16 (2) — Overworld spell system S5 (built; delivered direct to disk)

Spec: §6a/§7f/§10/§14-S5, R15. Same session as the S4 log (see `claude/session_log_2026-07-16_spell_system_s4.md` for S4/S4.1/S4.2 and the bridge incidents). Bridge file tools recovered again after the user re-added the folder; all 7 files committed with mtime guards, zero rejections. **The overworld spell system is now feature-complete per v1.1** (S1–S5 shipped; S6 Grand Rituals deferred by R14).

## What shipped (6 modified + docs/s5_verification.md)

- **CouncilEcho.cs**: three new deed tags — `spellcraft_aid` (+, routes CourtVocab.OfficeCourtWizard ∨ Archetype Idealist), `spellcraft_transgression` (−, same route), `patrol_compelled` (−, OfficeChancellor ∨ Commander); DeedDescriptions; new `CancelDeed(council, kingdomId, tag)` — buries the most recent matching in-flight echo (the §7f Cordial hook). Landing/toast/Political-cancel all ride the existing generic pipeline untouched (CouncilTick.LandEchoes needed zero changes).
- **OverworldSpellManager.ResolveCast**: the S2 witness stub is GONE. After a successful charge: (1) `SpellTier3Exposure()` — bail if it fails the expedition; (2) Overt/Grand in kingdom territory → `SpellEmitWitnessEcho`; exposure note + deed toast appended to the cast's info line (single beat). New `ExposureWarning()` for the pre-cast card.
- **ExpeditionManager**: `SpellEmitWitnessEcho(def, kid)` — Necromancer-school Overt/Grand ⇒ Transgression; Warding Overt/Grand within 2 hexes of the kingdom's OWN Settlement/Seat (`CivicPoiNear`) ⇒ Aid; Grand ⇒ isMajor; everything else silent (§6a table exhaustive in v1). `[Export] Tier3CastExposureHP = 4` + `SpellTier3Exposure()` (deterministic, GodMode-respecting, can FailExpedition "Consumed by corruption mid-casting"). Compulsion conversion in OnPatrolCapturedPlayer emits `patrol_compelled` AT COMPULSION TIME (kingdom of the patrol's tile) with toast. OnNegotiationReturned buries it via CancelDeed when FromCompulsion ∧ DealAccepted ∧ ResolvedCordial ("The patrol parts on good terms — that story dies here."). **True Names pre-read**: `_pinnedNegotiations` static dict (world "col,row" → encounter id, cleared with the Identify pins at all 4 sites); `PinnedNegotiationFor` + `NegotiationPreread` — hover on a revealed Negotiation POI with the true_names attunement shows "a ‹Merchant› holds this table" (both hover sites); `TriggerNegotiationEncounter` now consumes the pin so the read is honest (G5). Non-Enchanters: pin created at engagement, behavior unchanged.
- **NegotiationContext**: `FromCompulsion` (input, set only by TriggerPatrolNegotiation), `ResolvedCordial` (output), SetResult param, both cleared.
- **NegotiationManager**: SetResult passes `Zone == Cordial`.
- **GrimoirePanel** detail card: tier-3 exposure warning line (warning color) on every castable row when standing on tier-3 ground.

## Rulings (mine, announced to user in-chat, unobjected)

1. Aid requires a civic POI of the WITNESSING kingdom within radius 2 (spec's "near a settlement" — radius unstated; constant in CivicPoiNear call).
2. Transgression = school-based (any Overt/Grand Necromancer cast), not per-spell flags.
3. Non-§6a Overt casts stay echo-silent in v1.
4. Compulsion burial gate = DealAccepted ∧ Cordial (mirrors S4 tuition); walking away at Cordial does NOT bury — you compelled them and gave nothing. Re-rule if playtests object (verification P3).
5. Tier-3 exposure = flat 4 HP export, applies to scroll casts (exposure ≠ Essence cost), warned pre-cast.
6. True Names pre-read via per-POI pinning (determinism over the loader's random pick), same static lifecycle + app-restart limit as Identify pins.

## Verification — ALL 18 CHECKS PASS (user, same day)

Every check confirmed including both exit criteria (necromantic echo traceable in the Herald's Report; compulsion chain with Cordial burial and non-Cordial landing). No cloud build (network still dark); balance parse passed on all 6 .cs files; CourtVocab office constants verified against source.

## S5.1 — grouped, collapsible Grimoire (user request, ruled via Q&A)

GrimoirePanel rebuilt around sections: the LOADOUT (own-school innates + prepared spells) always visible at top; everything else (companion-granted, debug extras) grouped by **§6 Category** in fixed problem-solving order (Traversal → Divination → Warding → Evasion → Conjuration → Communion), each under a collapsible "▸ Divination (4)" header; Scrolls are their own section. Sections **start collapsed** and remember open/closed state in a static map — survives rebuilds, combat round-trips, and expeditions within the session. New **text detection tag** per row: `· OVERT` / `· GRAND` appended after cost (user: magnitude color alone wasn't glanceable); Subtle rows are unmarked — absence = quiet is the glance rule (announced, unobjected). Row construction consolidated into `MakeSpellRow` (spells + scrolls share it). User chose Category over Magnitude/School grouping and the hybrid collapse rule via AskUserQuestion.

## S5.2 — Grimoire hide/reopen (user request)

"Hide" button in the panel's header row hides the whole panel; a compact gold "Grimoire" tab (sibling on the HUD canvas, bottom-left, same footprint corner) reopens it. `_panelHidden` is STATIC — leaving the expedition (combat/negotiation) and returning restores the exact hidden/shown state, per the user's ask. Hiding also closes the detail card; both satellites freed in _ExitTree.

## Next

- User: git-commit — S4 + S4.1 + S4.2 + S5 + S5.1 + S5.2 all sit uncommitted on the working tree alongside their own edits.
- Tuning: Tier3CastExposureHP, aid radius, echo majors; SpellAcquisition knobs from S4; road-leash generosity.
- Later: pin serialization if the restart limit bites, settlement arrival hooks (campus rework), §15 #10 enemy counter-casting (unruled), S6 Grand Rituals when un-deferred. The S2 "collapse polish" item is now superseded by S5.1/S5.2.
