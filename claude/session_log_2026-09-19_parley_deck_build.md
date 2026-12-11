# Session log — 2026-09-19 — Negotiation v3.1 "The Parley Deck" built

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Tree already carried the uncommitted v3 batch (09-16 → 09-18). This session adds v3.1 on top. **UNCOMMITTED, UNBUILT — no C# toolchain reachable; static checks only (bracket parity on every touched file, symbol cross-reference manager↔state↔deck, validator 0 errors). Godot is the gate.** Spec: `docs/negotiation_parley_deck_spec_v1.md` (status + as-built deltas at its top).

## Mandate
Magos: "This is starting to feel a lot like every other trade or diplomacy system in a 4X game." → ruled **both, deck first** → "ok lets try to build this" (the six §10 defaults accepted: hand 4 / draw 1 / no reshuffle; cards free, one per turn; exact numbers only from school-move reveals; draw even on a Hold turn; deck panel deferred; Embassy II = 5-card opening hand, Courier/War Room feed reads).

## Files

**New**
- `Scripts/Systems/Negotiation/ParleyDeck.cs` — `ParleyEffect` (14 effects), `ParleyTone`, `ParleyTarget`, `Posture`, `ParleyCard` (+`CloneInstance`, `AsToken` legacy bridge, `RulesText`), `NpcCardKind`/`NpcCard`, `ParleyCardLibrary` (loads `res://Data/Negotiations/parley_cards.json`; `Get`, `BySource`, `CompanionCardId`, `TokenCardId`, `NpcCardName`, `InstallForTests`), `ParleyDeckBuilder.Build(school, party, patronToken, patronCount, out provenance)` + `Shuffle`, `ParleyTells` (`Band`, `PostureFor`, `PostureWord`, `TellFor`).
- `Data/Negotiations/parley_cards.json` — 39 cards (7 universal + 8 schools × 4), `companionCards` (trait → card id), `tokenCards` (LeverageToken → card id: the bridge for building rows, patrons, debug), `npcCards` (per-archetype mid/final names + squeeze).

**Drop-ins (Claude-authored, replaced whole)**
- `NegotiationState.cs` — `TokenPool` gone; `Deck / Hand / Discard / CardPlayedThisTurn / LastPlayed / NpcCards / Posture / ForceArmed / BundleArmed`; `BuildDeck`, `BuildNpcCards`, `RefreshNpcCards`, `PredictNpcCardTarget`, `DrawCards`, `AddCardToHand`; `CanPlay`, `CanTargetWith`, `PlayCard(card, target)` dispatching to `Effect*` bodies (the v3 Probe/Argue/Charm/Press/Offer/Demonstrate/CallIn/Wait bodies survive inside them); `ApplyTone` (warm bonus once on a Warm table; 2nd hard card → Grievance; 1st hard card vs Idealist → walkout); `Ask(c, second)` with Force (agree regardless, press costs, grievance) and Bundle (sum of two, one reaction; `CounterProposal.Second/Rider2`); `SpendTurn` draws 1 and resets the card flag, marks NPC cards played at beats; `BeginShake` marks the squeeze card; Warm reveal / courier / War Room / Argue / Read set `BandKnown` not `Revealed`; Adept Improvise = draw 2 (overfill allowed); `CanUseSchoolMove` Adept needs a deck; Courier III / dossier seam add cards to hand; rewind snapshot carries deck, hand, discard, flags, NPC card rows, `BandKnown`. `ReactionKind` + `Card, Flip, Bluff, Draw`. `PlayedCounts` still keyed by `LeverageToken` via `AsToken` (telemetry unchanged).
- `NegotiationManager.cs` — token rack → **hand row** (`BuildCardView`: parchment tile, tone-coloured edge, rules tooltip, click to play / arm targeting, dim when unplayable, "one card per turn" note); **NPC card row** inserted under the THEY HOLD header (face-down backs `· · ·`, face-up names, played = dimmed, tooltips say what a face-up card names); credit label → **posture line** ("Corvo is leaning in / sitting level / arms folded"); `_creditLabel`, `CreditTooltip`, `ForecastText`, the taken−given tally, the exact `◉ N` pip and `StarsForSurplus` removed; band pip (`cheap / fair / dear`, `◉ N` only when `Revealed` exact); `TellText` beside the one button ("they'd nod / hesitate / bristle", "you can't read them on this one"); Bundle flow (`_bundleFirstId`: first Ask marks, second slip click asks both); `_pendingCard` targeting replaces `_mode`; Adept picker removed; squeeze modal no longer shows surplus/stars (odds stay); FX for Card/Flip/Bluff/Draw; `NextStepHint` extended; Embassy tier read before `Initialize` so it can set the opening hand; debug `ExtraTokens` → cards via `TokenCardId`.
- `NegotiationPortrait.cs` — `SetPosture(Posture, animate)`: rig leans up/larger (Eager), down/smaller (Guarded), ring brightness follows.
- `NpcArchetype.cs` — `Clause.BandKnown`, `Clause.AnyKnown` (surgical).
- `NegotiationTuning.cs` — `HandSize 4, DrawPerTurn 1, EmbassyOpeningHand 5, PostureGuardedCredit 1, PostureEagerCredit 5, BluffThreshold 4, BluffFailGoodwillCost 1, HardCardGrievanceCount 2, WarmToneBonusGoodwill 1, SweetenNpcValueMax 5`; the three legacy token constants kept for `BuildingDefinition`.
- `tools/verify_negotiations.py` — validates `parley_cards.json` (ids unique, enums against `ParleyDeck.cs`/`CardData.cs`, targets for Read/Argue/Sweeten, 7 universal, 4 per school, companion/token/npc tables complete); the card file is excluded from the table loop; enum parsing strips comments before splitting (a comma inside an enum comment was eating `Hold`). **0 errors, 2 warnings** (Elementalist/Tinker have no own Hold/Draw — covered by universal; spec §3c corrected).

**Untouched but affected:** `NegotiationDragDrop.cs` (chip class now unreferenced; compiles), `NegotiationDebugLauncher.cs` ("Extra tokens" spins now add the mapped cards to the opening hand; label text is stale), `NegotiationTelemetry.cs` (unchanged API).

## Risks for the build (in order of likelihood)
1. `JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)` + `IncludeFields` on the nested `FileShape` — if STJ refuses the nested type, move `FileShape` top-level.
2. `Hand[^1]` on `List<ParleyCard>` (C# 8 implicit index) — fine on .NET 6+; if the project targets older, use `Hand[Hand.Count - 1]`.
3. 8-element `ClauseRows` tuple in the rewind snapshot — legal, but `System.ValueTuple` nesting; if it complains, split.
4. `theirsBox.MoveChild(_npcCardRow, 1)` assumes MakeColumn's box children are [header, scroll].
5. Portrait `SetPosture` tweens `position:y` on an anchor-driven control; if the rig snaps back on resize, tween `offset_top/offset_bottom` instead.

## Next
1. Godot build → fix findings → Diplomacy Debug Launcher pass over six archetypes × a few schools; judge: does drawing a hand change the feel, and is the table legible with no numbers.
2. Debug launcher: rename "Extra tokens" → "Extra cards", add a card picker (any id → opening hand) and a "flip all" toggle.
3. Deck panel in the guild (ruling 5, deferred).
4. Tune from telemetry; tone budget per school after play.
5. Commit the whole negotiation batch once it builds; `_to_delete*` folders still need a hand on the keyboard.
