# Action reachability audit — 2026-09-29

Source of truth: `main` @ d27c0fa (2026-09-29 00:46). Purpose: confirm every base player verb has a live, non-debug path before campus buildings are redesigned as playstyle levers.

**Status:** defects 1-4 fixed in `action_audit_fixes_2026-09-29.patch` (see `claude/session_log_2026-09-29_action_audit_fixes.md`); build and in-engine confirm owed.

## Headline

Spellglass is already makeable: Armory tab → "Scriptorium: Spellglass" (`CampusArmoryPanel.RefreshSpellglass`, :132-208). Seal any unlocked Common/Uncommon card whose top half is item-aimable (Self/Global/Area/Unit/Tile) for 60g / 110g. No building gate. The verbs that are actually broken are materials income, an unbound-spellglass drop bug, weapon oil/smoke, and Training Grounds maneuver learning.

## Verb table

| Verb | Live? | Entry | Gate | Consumes | Income for input? |
|---|---|---|---|---|---|
| Seal spellglass | Yes | Armory tab | none (gold) | 60/110g | yes |
| Scribe overworld scroll | Yes | Armory tab + Expedition tab (dup) | none (gold) | max(30, 25×essence) g | yes |
| Buy combat scrolls / potions / whetstone | Yes | City market sundry slot, loot | city visit | gold | yes |
| Buy wands / staves / gear | Yes | City market, loot, courtier gifts | city visit | gold | yes |
| Wand recharge | Yes, automatic | `ExpeditionManager.EndSortieSlot` → `Armory.RefillWandCharges` | none | nothing | n/a |
| Rebind staff/wand card | No | JSON only | — | — | — |
| Weapon oil, smoke | **Not in code** | — | — | — | — |
| Enchant item | Yes | Workshop | Workshop T1 (T2 enchants), 60-140g | gold | yes |
| Cleanse blight | Yes | Workshop | Workshop T3, 150g + 25 splinters | gold, splinters | yes |
| Card upgrade | Yes | Scriptorum / Guild button | Scriptorum T1-3 + cast mastery | splinters | yes |
| Disenchant | Yes | Deck editor | Dissolution Chamber T1, not on expedition | card → splinters | n/a |
| Mint known card | Yes | Card Library | mints/cycle = Library tier; tier cap = Scriptorum tier | splinters | yes |
| Commission locked card | Yes | Card Library | Library T3 (`forbidden_archives`), 3 lunations | gold (60/120/250) | yes |
| Train stance | Yes | Training panel | slots = Training Grounds tier | 50g | yes |
| Learn maneuvers (post-launch 4-slot classes) | **Not in code** | — | spec only (§11) | — | — |
| Hire companion | Yes | Hiring hall in non-home cities | city visit | 80-420g | yes |
| Construct / upgrade building | Yes | Campus tab | gold + materials (default 3× gold) | gold, materials | **materials: NO** |
| Raise / temper / deepen waystone | Yes | Expedition | — | 40 / 40 / 60 materials | **NO** |
| Regalia | Yes, granted | ProgressionSweep (fragment, archmage resolve, arc finish) | — | — | n/a |
| Archmage relics | Partial | overthrow / alliance anniversary | Corrupted-archmage relics wait on unbuilt Auction House | — | — |

## Defects found

1. **Materials have no income.** `MaterialEarned` is zeroed and banked, never incremented; `NewGameScreen.cs:903` still sets `BuildMaterials = 10000` with a "remove once earnable" comment. Every building decision is gold-only until fixed. (High confidence.)
2. **Unbound spellglass can drop and be sold.** `spellglass.json` is Rarity Uncommon, goldValue 0. `CombatLootTable.PickByRarity` and `CityMarketService.RollStock` (gear slots) filter only by rarity/Legendary, so a blank glass can drop as loot or shelve at 1g. In combat `ItemBlockReason` refuses it ("Bound spell '' is not in the card database"). The M6 session log's "spellglass never rolls" is wrong. (High confidence.)
3. **Wand refill is global and not campus-bound.** `RefillWandCharges` refills every wand in the armory whenever any sortie slot ends (castle or field dive), including wands on a posted party. Spec says "refill at campus". (High confidence.)
4. **D6 naming conflict.** D6 rules scrolls overworld-only and spellglass the combat form, but `barrier_scroll`, `warding_scroll`, `stoneskin_scroll` are combat consumables with `consumeKind: "scroll"`.
5. **Scroll scribing is duplicated** on the Armory and Expedition tabs (known, logged 2026-08-21). Not fixed.

## Building upgrade paths (checked 2026-09-29)

15 buildings. Four foundational doors are single-tier by design (Armory, Dormitory, Gatehouse Yard, Sanctum). The other 11 have three tiers, all linear (no branching, no exclusions). Tier-by-tier liveness:

| Building | T1 | T2 | T3 |
|---|---|---|---|
| Grand Hall | door | live (+1 party) | live (+1 party, +1 field party) |
| Arcane Library | live | live (+1 Insight parley card) | partial: 2 Insight live + `forbidden_archives` live; "+1 Persuade" not authored (bonusTokenType is a single field) |
| Scriptorum | live | live | live |
| Dissolution Chamber | live | live | live |
| Scrying Chambers | live | live | live |
| Training Grounds | live (stance slot 1 = `MartialStanceSlots`) | live | live |
| Enchanter's Workshop | live | live | live (Cleanse only; no T3 enchants) |
| Courier Station | live (quest board, dossier) | live (+1 Connections parley card) | live (+1 more) |
| Embassy | live (envoys, audiences/petitions) | partial: envoys, opening hand, exposure live; "second Patron" not modelled (one `PatronCourtierId` per court) | partial: envoys live; "Broker the Compact" and "dignitaries visit" not built |
| Undercroft | live | live | live (Assassination gated at `AssassinationMinUndercroft`) |
| Teleport Sigil | placeholder | placeholder | placeholder |

Corrections to `campus_building_audit_2026-09-21`: the negotiation-token tiers are no longer dead (`ParleyDeck.cs:342-352` turns `BonusNegotiationTokens` into parley cards), and Training Grounds T1's stance-slot text is live, not stale.

## Building levers these findings expose (for the playstyle buildings pass)

D7 names the Scribe's Tower as supplier of scrolls, spellglass and wand recharge; today all three are free-standing and ungated. That is the cleanest existing hook for a playstyle building. Weapon oil / smoke need an attack-rider status and an LoS-blocking cloud respectively before any building can supply them.
