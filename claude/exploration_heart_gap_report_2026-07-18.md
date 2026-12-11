# Exploration Heart — Ground-Truth Gap Report

**Date:** 2026-07-18 · **Source:** direct read of `D:\Development\Fractured Arcana` working tree (not the session logs) · **Frame:** Magos ruled the game's heart is *Exploration & the unknown*. Playtest verdict: "moving around a grid trying not to get picked up by patrols — empty, no narrative, no lasting connections, nothing to find in the distance." This report maps each felt complaint to the exact code/content gap that causes it.

## Verdict in one line
The exploration **skeleton and the world's lore-on-paper are genuinely built** — more than the phase-language in the logs implies. What is missing is the **flesh**: authored, consequential, context-aware discovery; distant lures; and a map that lives. The player is walking a correct but empty stage.

## What is actually built (credit where due — high confidence, read from source)
- **Procedural world tech:** `Overworld/WorldGen/` — ContinentShaper, Climate, Hydrology, MountainShaper, Roads, Settlements, Bathymetry. A real world generator, not a hardcoded grid.
- **Expedition loop:** fog-of-war (`FogOfWarManager`), step budget + terrain cost, supply/leash/extraction, sliding-window streaming, patrols, corruption spread, EncounterRouter, run results.
- **Strategic layer:** `Strategic/` — kingdoms, factions, archmage seats, StrategicView. 8 archmagi, a Convergence seat, prisons defined in `PoiKind`.
- **School-differentiated exploration DOES exist** (this corrects an earlier under-estimate): ~36 **overworld spells** in `Data/OverworldSpells/`, school-tagged and exploration-flavored — Elemental Sense / Tremorsense / Force Path (Elementalist), Scrying Lens / Ley Tap / Identify (Arcanist), Foreboding / Retrace / Auspice (Chronomancer), Wildsense / Verdant Passage / Beast Envoy (Druid), Deathsight / Bone Scout / Speak with the Fallen (Necromancer), Surveyor's Eye / Deploy Waystation / Clockwork Skimmer (Tinker), True Names / Veil / Beguile (Enchanter). run_structure principle #3 ("every school explores differently") is served at the mechanic level.
- **15 regions** (`Data/Regions/`) with evocative prose descriptions, tuned grid/step/POI/terrain params, and per-region combat encounter pools.
- **164 card JSONs, 8 starter decks** — the combat "engine" is deep.
- **16 companions** authored with genuinely good backstory prose (e.g. Bram Thistlewade).

## Each felt complaint → the exact gap

### 1. "The world feels empty / no narrative"
**Root:** the entire game contains **8 narrative encounters** — 4 in `generic_encounters.json`, 4 in `frontier_wilds_encounters.json`. That is the discovery/story content for a **15-region** world. By contrast: 164 cards. The generic encounters set `terrainTags: []` and `regionTags: []` — they are **context-free**, so the same "Wandering Merchant" / "Abandoned Campsite" appears identically in golden baronies, glacial thresholds, and blighted mires. The beautifully written regions are **populated generically**. Only Frontier Wilds has any bespoke encounters; the other 14 regions draw from the 4 generic ones.

### 2. "No lasting connections"
**Root (mechanical ceiling):** `NarrativeEncounterPanel.cs` supports exactly three outcome types — `GoldDelta`, `HPDelta`, `StepDelta`. There is **no** payoff path for granting an item, recruiting/altering a companion, changing reputation, unlocking lore, revealing map, spawning a follow-up, or setting any persistent flag. The encounter system is a **vending machine, not a story engine** — even a well-written encounter cannot leave a mark that echoes forward. Nothing you do on the map persists.
**Secondary:** companions carry `unlockCondition: "Rescue: found at a companion POI in the wilds"`, but `PoiKind` has no `Companion` kind (Combat/Rest/Narrative/Negotiation/Outpost/Seat/Settlement/Convergence/Prison). The connections exist as *content* with no in-world means to *discover* them. (Moderate confidence — recruitment may route through campus; needs a wiring check.)

### 3. "Nothing to go find in the distance"
**Root:** `FogOfWarManager` force-reveals **only the single objective** through fog (`MakeObjectiveVisible`). Its own header says: *"Phase 1 implementation is a simple radius reveal… Phase 2+ will add intel-based long-range reveals and per-school abilities."* The run_structure design called for "the objective **plus 2–3 secondary landmarks** always visible through fog." Those secondary lures were never built. Exactly one thing is visible on the horizon — the exit — so there is no pull toward the unknown, only a waypoint to walk to.

### 4. "Just moving around a grid avoiding patrols"
**Root:** `PatrolToken` is the **only dynamic agent on the map**. A grep for RoamingNpc / SpreadingHazard / ThreatCreep / DynamicEvent / WeatherSystem returns **nothing**. run_structure §7 ("Dynamic Map Events — the map is not static… events occur and conditions change") is entirely unbuilt. The map never changes, never reacts, never surprises. With patrols the sole moving thing, patrol-avoidance is necessarily the whole felt verb.

## The honest reframe
The order of remaining work is inverted from where effort went, but the news is better than the mood suggests: the **expensive, uncertain engineering** (procedural world, fog, streaming, supply, per-school overworld toolkits, strategic map) is **done and real**. The missing layer is **mostly authorable content plus three well-scoped systems**, and it is the creatively fun part:

1. **Encounter outcome expansion** (small code): extend the choice schema/panel beyond ±gold/hp/steps to grant items, companions, reputation, lore, map reveals, and set persistent flags. Without this, no amount of writing creates "lasting connections."
2. **Context-aware discovery content** (authoring): encounters tagged by terrain/region so the world's prose and its events agree; enough volume that regions stop repeating. Add a **Companion POI kind** so the 16 companions are *found*, not menu-bought.
3. **Secondary landmark reveal** (small system): show 2–3 differentiated, enticing landmarks through fog per run — restore the horizon pull.
4. **A minimal living-map layer** (scoped system): even one or two dynamic event types (threat creep + roaming merchant/refugee) so something other than patrols moves and the map tells emergent stories.

The heart isn't undefined and isn't unbuilt-mechanically. It was left one layer short of soul. That layer is additive, not a rewrite.
