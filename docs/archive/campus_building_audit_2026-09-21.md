# Campus building audit — 2026-09-21

Source of truth: `main` @ 88ab403 (`Data/Buildings/*.json`, `BuildingDefinition.cs`, `BuildingEffectApplier.cs`, `CampusConstruction.cs`, and every consumer found by grep). Design reference: `guild_campus_v2.docx`.

## 1. Headline

The campus does not lack *coverage* of systems — 10 of the 11 purchasable buildings are wired to a real system. It lacks *choice*. Every building is a linear 3-tier unlock ladder, no building excludes or requires another (the `RequiredBuildings` field exists and is unused except a self-reference on Scriptorum), nothing conditions on the player's school (`SchoolAffinity` is a display label only), and the economy does not bind (materials start at a placeholder 10,000 and `MaterialEarned` is never incremented anywhere in play; gold is the only real constraint and total max-out cost is 8,820g). The result is a to-do list, not a build. A player cannot tailor anything because there is nothing to trade off.

## 2. Inventory (what is actually live)

| Building | Cat. | Tiers / gold | Hosts | Live effects | Dead / unmodelled text |
|---|---|---|---|---|---|
| Grand Hall | Core (foundational) | 3 / 0-300-700 | guild | T2/T3 `partySizeBonus` → `MaxPartySize` (ApplyCampusEffects) | — |
| Gatehouse Yard, Dormitory, Armory, Sanctum | Core (foundational) | 1 / free | expedition, companions, armory, deck | doors only, by design (foundational_buildings_v1) | — |
| Arcane Library | Magic | 3 / 100-200-400 | card_library | `card_library` feature; T3 `forbidden_archives` → CardCommissionService; id read by CardMintService, ShadowTick ripen rider | T2 "+1 Insight token", T3 "+2 Insight +1 Persuade": `NegotiationTokenCount/Type` is aggregated in RunBonuses but **no consumer** (v3 parley deck has no token pool); Persuade not modelled at all |
| Scriptorum | Magic | 3 / 80-175-350 | card_upgrade | `card_upgrade_stage_1..3` → CardUpgradeScreen, CardMintService; id read by ShadowTick (records→renown) | zeroed `bonusStartingHP/Steps/Gold` fields are noise |
| Dissolution Chamber | School (Arcanist label) | 3 / 150-250-400 | — | `card_disenchant` → DeckEditorUi; `slotCostReduction`, `disenchantSplinterBonus`, `deck_floor_reduced` → MinDeckSize | not school-gated despite the label |
| Scrying Chambers | Magic | 3 / 150-275-450 | — | `revealPoiCount` (2/3/4), `chartObjectiveRadius` 2, `scryingPortent` — all consumed in ExpeditionManager | — |
| Training Grounds | Core (no maxTier → default 3) | 3 / 80-150-280 | training | `TrainingGroundsTier` → FighterBaseAP/RangerBaseAP, +1 dmg (T2), +4 HP (T3) for martial companions; training panel | T1 "first stance slot" is stale — stances ruled innate 2026-07-29 |
| Enchanter's Workshop | Core (Enchanter label) | 3 / 100-220-400 | workshop | tier gates enchant script tiers in CampusWorkshopPanel | not school-gated |
| Courier Station | Reputation | 3 / 120-240-450 | quests | T≥1 `ApplyCourierDossier(tier)` in NegotiationManager; CouncilEcho delay | T2/T3 "+Connections token" dead (same reason as Library) |
| Embassy | Reputation | 3 / 150-300-500 | council | `EnvoyCap = 1 + tier`; `RequiredEmbassyTier` on court actions; T2 `EmbassyOpeningHand`; ShadowTick exposure | T1 says "two envoys" but EnvoyCap(1)=2 ✓; T2 "second Patron" — verify |
| Undercroft | Reputation | 3 / 150-300-500 | — | informant / contract caps in ShadowMarket, ShadowTick | — |
| Teleport Sigil | Portal | 3 / 0-300-600 | — | id read as portal entry by HomeCityCombatSource | T1-T3 all literally "Placeholder" |

Also: `NegotiationManager` reads a `war_room` id that has no JSON. `RunBonuses.NegotiationTokenType` is overwritten by the last building iterated (Library vs Courier collide) — moot while unconsumed, but strip or fix before any token consumer returns.

## 3. Coverage matrix

| System | Buildings touching it | Verdict |
|---|---|---|
| Deck / cards | Sanctum, Scriptorum, Dissolution, Library | strongest axis; 4 buildings, all live |
| Expedition / exploration | Scrying only | thin; `bonusStartingHP/Steps/Gold` exist in schema and **no building uses them** |
| Wizard combat | none | **zero** campus lever on the player character's own combat |
| Martial companions | Training Grounds | fine, but wizard companions get nothing |
| Party | Grand Hall | fine |
| Negotiation | Embassy T2, Courier T1 | thin, and half the advertised text is dead |
| Court / council | Embassy | fine |
| Espionage | Undercroft, (Library, Scriptorum riders) | fine |
| Quests | Courier T1 | door only |
| Items | Armory, Workshop | fine |
| Siege / defence | Teleport Sigil (placeholder), Gatehouse (door) | unbuilt |
| Economy / income | **none** | Economy category has zero buildings; v2 doc lists 8 |
| Companion recovery / risk | none | no Infirmary equivalent |
| Run modifiers / difficulty | none | no Council Spire / edict equivalent |

Planned in `guild_campus_v2`: 8 core + 10 magic + 8 economy + 8 reputation + 24 school-specific = 58 buildings plus 6 prestige transformations. Implemented: 15 (5 foundational + 10 purchasable). That gap is not the problem; the shape of the 15 is.

## 4. Why the player can't tailor anything

1. **Monotone ladder.** Each tier strictly dominates the last and nothing is mutually exclusive. The only decision is *order*, and order is dictated by what the player happens to be doing next.
2. **No opportunity cost.** Materials never bind; 8,820g buys everything. There is no reason not to build everything eventually, so the "build" converges to the same campus for every player.
3. **No conditional value.** `SchoolAffinity`, `Category`, `IsUnlocked`, `UnlockRequirement` are all inert. A Necromancer and an Enchanter have identical option sets.
4. **No per-run expression.** Buildings act at run start via `RunBonuses` once; there is no loadout, edict, or ritual a player selects before an expedition. The campus never asks "what kind of run is this?"

## 5. Recommendation (ordered by cost; do not start with new buildings)

**A. Make the economy bind (prereq for everything else).** Give `MaterialEarned` an income source (terrain drip per run_structure_v2 §12b, or a flat per-POI material reward) and delete the 10,000 placeholder. Until this is done, no branching decision has weight.

**B. Branch tier 3 on four existing buildings (data + one schema field, ~1 session).** Add `List<string> ExcludesBuildings` / or a `branchOf` id to `BuildingTier`; `CannotBuildReason` already walks `RequiredBuildings`, so exclusion is a mirror of that loop. Candidate splits mapping to four play axes:
- Scrying Chambers T3 → *Third Eye* (ambush portent, stealth/patrol play) **or** *Far Reach* (`bonusStartingSteps` → fuel, deep-map play).
- Training Grounds T3 → *Proving Grounds* (martial stats) **or** *Warding Circle* (wizard combat: e.g. +HP or an opening-turn shield — the first campus lever on the player's own combat).
- Courier Station T3 → *Spy Network* (feeds Undercroft: +informant cap) **or** *Trade Routes* (Economy: +gold per run via `bonusStartingGold`, which is already consumed).
- Arcane Library T3 → *Forbidden Archives* (commission/blueprints, scholar) **or** *Chancery* (negotiation: rewrite the dead token text as parley-deck cards, e.g. a guaranteed Insight card in the opening hand via `AddCardToHand`).

**C. School gate the two labelled buildings.** Dissolution Chamber and Enchanter's Workshop should require faculty of that school (same faculty rule already ruled for class unlocks) — this is the cheapest "your school shapes your campus" signal and uses `UnlockRequirement`.

**D. One per-run choice surface.** A Council Spire / edict slot: pick 1 edict before each expedition from those your buildings unlock (Scrying → "Chart the objective", Undercroft → "Send a shadow ahead", Training → "Forced march: +fuel, −HP"). This is the single mechanism that turns permanent buildings into a per-run playstyle statement.

**E. Only then** add the Economy category (Merchant Quarter, Vault, Reagent Garden) and siege content for the Teleport Sigil.

## 6. Cleanup list (independent of design)

- Strip dead negotiation-token text from Library T2/T3 and Courier T2/T3, or implement as parley-deck cards.
- Remove the `war_room` read or author the building.
- Training Grounds T1 text references stance slots (stances are innate since 2026-07-29).
- Remove zeroed bonus fields from Scriptorum JSON; remove Scriptorum's self-reference in `requiredBuildings`.
- Decide Teleport Sigil: hide from the build list until designed, or ship it as free T1 only.
- Fix `NegotiationTokenType` last-writer-wins in `CalculateRunBonuses` if the token pool ever returns.
