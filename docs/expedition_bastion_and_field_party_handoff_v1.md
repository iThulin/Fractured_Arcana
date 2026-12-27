# Expedition v2 — Mobile Bastion, Field Party, and the Administrator Wizard

**Handoff, 2026-09-21.** Written for the next build session (Opus). Status: **design brief with rulings, not a spec.** Sections marked *[Magos]* are his stated intent. Sections marked *[proposed]* are Claude's translation into systems; the numbers in them are placeholders. **§6 holds the rulings Magos made on 2026-09-21 — those are decided; build to them.**

Read first: `single_world_refactor_v2.docx` (world data layer, staging points, envelope), `claude/expedition_window_sliding_v1.md` (current sliding-window expedition), `docs/archive/campus_building_audit_2026-09-21.md` (campus state on `main`), `guild_campus_v2.docx` (campus design reference), `docs/archive/phase2_campus_world_merge_spec_v1.md`.

---

## 1. Why this change *[Magos]*

Playtesting shows the moving castle generates too much micromanagement as it crawls the map and interacts at hex scale. The castle should instead be a **mobile bastion of power**: long-range, all-terrain, coarse-grained. Fine-grained exploration moves to a **second party of companions** who actually walk into POIs. The whole expedition loop should feel more turn-based and synchronized between the two.

## 2. The new expedition model *[Magos]*

Two actors on the world map, one clock.

**The Castle (bastion).** Moves long distances over any terrain. Scouts and reveals large areas. Does *not* interact at the small scale. When it discovers a POI it can drop a **temporary waypoint** at/near it. The castle **can be attacked**; its existing crew is its defense, and the wizard can support that defense more cheaply than a field summon (they are at home).

**The Field Party.** A group of companions. Travels to a waypoint and explores the POI on the ground — the existing hex-scale run mechanics (fog, patrols, encounters, extraction) belong to *this* party now, not to the castle. **Additional field parties are a campus upgrade path**, not the baseline.

**Waypoints (Path of Exile "maps" analogy).** A waypoint is a bounded, consumable access to a POI area: a limited number of attempts to extract resources from it, after which it closes. The castle creates them; the field party spends them. **Charge count is driven by castle upgrades.**

**Turn-based sync.** Castle and field party act in an alternating/shared turn structure rather than the castle free-roaming while nothing else exists.

## 3. Companion and wizard changes *[Magos]*

- **The player's wizard is the Administrator.** Stays at the guild campus unless directly summoned by an expedition group. Too valuable for average missions. Has campus work that competes for their time: studying recovered shard fragments to unlock power, crafting magic items for the parties, researching the library to discover new spells, etc.
- **Scripted sorties.** The wizard is sent out personally in scripted events — chiefly to hunt shard fragments once a zone is located.
- **Scrying + remote casting.** Reinforce that the player is scrying from the campus and can intervene at range by casting. Remote spells are **never direct damage**: they shape the battlefield, alter battle conditions, or aid exploration/movement.
- **Player deck → Faction Signature Spells.** The player's deck becomes the set of signature spells the player's faction uses. Upgrades to a signature spell propagate to every wizard in the guild.
- **When the player's wizard is in combat, they play the full signature deck as their own.** Flavour: the player is tinkering with magic to make it their own, and the other wizards of the kingdom benefit from that study. The signature pool is simultaneously the player's personal combat deck (when summoned/scripted/defending the castle) and the faction's shared spell library.
- **Signature slots on allies.** The player can grant a limited number of signature-spell slots to allied wizards to help build their decks, limited by a **rarity point budget** so a companion cannot be built as five legendaries.
- **Every wizard's deck = some signature spells + their own unique flair cards.**
- **Equipment loadouts per expedition party** — need a build-out UI/flow for outfitting the castle crew and the field party separately.

---

## 4. Translation into systems *[proposed — numbers are placeholders]*

### 4.1 Castle as bastion
- Castle movement becomes **strategic-view movement**: it moves between world tiles on the whole-world data array (`WorldTile` grid, `single_world_refactor_v2` §3), ignoring terrain passability, with a per-turn range (start **8 world tiles**).
- Castle **reveal**: on arrival, writes `Charted` in radius **10** and `Explored` in a core of radius **2**. Discovers POIs in the Charted radius (POI `discovered` flag). This replaces the castle ever spawning the node-rendered expedition window for itself.
- Castle **cannot** enter POIs or trigger hex-scale exploration. It **can be attacked** at the strategic scale (patrol/kingdom hostility, corruption events, scripted sieges). A castle attack resolves as a combat with the **castle crew** as the defending party — the crew already exists; they are the defense. The wizard may join castle defense at a reduced summon cost (see §4.4). Siege content beyond that (Gatehouse/Teleport Sigil hooks) stays a later phase.
- Reuse: the strategic renderer (`single_world_refactor_v2` §4.2) is the castle's primary view. The sliding-window expedition view (`expedition_window_sliding_v1`) becomes the **field party's** view.

### 4.2 Waypoint
Data object, serialized in `CycleState`:

| Field | Meaning |
|---|---|
| `PoiId` | POI it grants access to |
| `WorldCoord` | Anchor tile (the POI tile or adjacent) |
| `Charges` | Remaining attempts. **Base from castle upgrade tier** (start 1 at base castle; +1 per relevant castle upgrade), optionally modified by POI tier. |
| `ExpiresAtPhase` / `ExpiresAtLunation` | Temporary — closes on the calendar |
| `Modifiers` | Optional affixes the castle/wizard can apply before opening (PoE-style: risk up / reward up). Stub now, fill later. |
| `CreatedBy` | castle / scripted |

- Creating a waypoint costs the castle something (a phase, a reagent, or a scrying charge) so waypoints are a choice, not free.
- Opening a waypoint launches a **field-party expedition**: the existing sliding-window run centered on `WorldCoord`, with a radius sized to the POI area (e.g. 5–8, smaller than today's 12) and the existing step budget. Extraction returns the party to the castle instantly (the castle is the staging point).
- Each expedition consumes one `Charge`. At zero charges the POI is **exhausted for the cycle**, **except harvestable resource POIs**, which regenerate and can be revisited later (new flag on the POI table: `Harvestable` + `RegenLunations`).
- Staging-point list (`IsStagingPoint`) collapses to: **the castle's current position** plus any permanent outposts.

### 4.3 Turn structure and party count
- One **expedition turn** = castle action (move / scout / create waypoint / hold) → each field party acts (travel to waypoint + run, or rest/return) → calendar advance (`CalendarManager.AdvanceOnePhase`).
- Field party travel to a waypoint is abstracted: cost in phases proportional to distance from the castle (e.g. 1 phase per N world tiles), no hex-walking overland. Only the POI area itself is walked.
- **Field party count starts at 1. Additional parties are unlocked by a campus building/upgrade** (candidate: Dormitory or Grand Hall tier, or a new "Expedition Office"; do not decide the building now — model `MaxFieldParties` in `RunBonuses` and wire one building to it). Code the turn loop over a list of parties from day one so the upgrade is data, not a refactor.
- Keep the world frozen outside the active shard exactly as today (simulation LOD tiers in `expedition_window_sliding_v1` §3.3); macro tick at lunation boundaries unchanged.

### 4.4 Administrator wizard
- Roster split: **Campus** (wizard + faculty), **Castle crew** (existing; the castle's defense), **Field party/parties** (companions, `MaxPartySize` from Grand Hall).
- Wizard is not in the field party by default. `SummonWizard` pulls them into an active field run for **a full phase plus a reagent**; scripted fragment sorties force-include them at no cost. **Joining a castle defense costs less** (e.g. the reagent only, no phase) — they are already home. Expected cadence: roughly one wizard fight per lunation.
- When present, the wizard fights with the full signature deck. The existing player-deck combat path is unchanged; what changes is how often it runs.
- **Campus action economy.** The wizard has N actions per lunation (start N=2) spent on: study fragments (progress toward unlocking signature spells/power tiers), craft items (Workshop/Armory), research (Library → new spells into the signature pool), or scry/remote-cast support for the expedition turn. This is the per-run choice surface the campus audit (§5D) says is missing — it absorbs the "edict" recommendation.
- Existing hooks to reuse: `card_library`, `card_upgrade_stage_*`, `CardCommissionService`, `CampusWorkshopPanel`, `scryingPortent` / `revealPoiCount` (Scrying Chambers), `RunBonuses`.

### 4.5 Remote casting (scrying spells)
- **Ruled:** remote spells are a **flag on signature spells** (`CastableRemotely = true`), not a separate pool. Damage spells lack the flag. Same deck object serves personal combat and scrying; upgrades propagate to both.
- Castable from the campus into an active field-party run, a castle defense, or the strategic layer. Hard rule: **no damage**. Allowed effect classes: terrain/hazard placement, weather/battle-condition changes, fog reveal, movement (teleport a unit within N hexes, open a path, bridge water), buff/debuff conditions, waypoint affix manipulation.
- Cast budget per expedition turn gated by Scrying Chambers tier and wizard campus actions.
- Respect card-face rulings in `session_log_2026-09-14_card_text_rulings_and_sigils.md` when authoring text.

### 4.6 Faction signature spells and slot-sharing
- `SignaturePool`: the player's deck definition becomes a faction-level list of `SignatureSpell` entries, each with a rarity/power tier and an upgrade level. Upgrading (Scriptorum path) modifies the pool entry, so every wizard deck referencing it updates automatically. Decks reference by id, not by copy.
- **The player's combat deck *is* the pool.** Existing deck-building (`DeckEditorUi`, `MinDeckSize`, Sanctum/Scriptorum/Dissolution paths) keeps working on it unchanged; it gains a second consumer (allied wizard slots). Alias the player deck as the pool rather than creating a new object and syncing two.
- **Ruled: point budget.** Each allied wizard has `SignatureSlots` (start 3–5 slots) with a rarity point budget — starting values common 1 / uncommon 2 / rare 3 / legendary 5, budget 8. Both slot count and budget are upgradeable (campus or companion progression).
- Wizard deck = `SignatureSlots` (player-assigned, referencing pool entries) + `FlairCards` (fixed per companion, their identity) + neutral filler if needed to reach `MinDeckSize`.
- Deck editor: extend `DeckEditorUi` with a target-wizard selector and a slot/budget readout. Do not build a second editor.

### 4.7 Equipment per party
- Loadout objects: `PartyLoadout` for castle crew and each field party. Armory is the existing host; add a party tab. Equipment consumed/worn out per waypoint expedition is a natural material sink — ties into audit §5A (economy currently does not bind).

---

## 5. Suggested build order *[proposed]*

1. **Data + save/load:** `Waypoint`, `SignaturePool`/`SignatureSlots`, `PartyLoadout`, roster split, `List<FieldParty>`, POI `Harvestable`/`RegenLunations`. Round-trip through `CycleState` before any UI.
2. **Castle strategic movement + big reveal + waypoint creation.** Strip the castle out of the node-rendered window entirely. Testable in one session.
3. **Field party run via waypoint** (reuse sliding window with smaller radius; abstract travel cost; charge consumption; harvestable regen).
4. **Turn structure + calendar** wiring (loop over parties even while `MaxFieldParties == 1`).
5. **Castle attack → crew defense combat**, with cheap wizard join.
6. **Administrator actions** (campus action economy; summon costs; scripted fragment sortie stub).
7. **Signature pool + point-budget slot sharing** in the deck editor.
8. **Remote spells** (flag + cast budget + 4–6 example cards).
9. **Party equipment UI.**
10. Campus upgrade for `MaxFieldParties`; castle upgrades for `Charges`; waypoint affixes; fuller siege — later.

Steps 2–3 are the playtest gate: if castle-scout + party-dive isn't fun before companions/decks change, stop and rethink the loop rather than pushing on.

## 6. Rulings — 2026-09-21 *[Magos]*

| # | Question | Ruling |
|---|---|---|
| 1 | How often does the wizard fight? | Rare. Field summon costs a full phase + reagent; scripted fragment hunts are the main wizard fights. ~1 per lunation. |
| 2 | Remote spells: separate pool or flag? | Flag on signature spells (`CastableRemotely`). |
| 3 | Shared-slot limit | Rarity **point budget**, not per-rarity caps. |
| 4 | Can the castle be attacked? | **Yes.** The existing castle crew is the defense. The wizard can join castle defense for less than a field summon. |
| 5 | Multiple field parties? | Start at 1; **additional parties are a campus upgrade path.** |
| 6 | Waypoint charges | Driven by **castle upgrades** (POI tier as a secondary modifier at most). |
| 7 | Exhausted POIs | Gone for the cycle, **except harvestable resource POIs**, which regenerate for later visits. |
| 8 | Castle range / reveal radius | Start with range 8, Charted radius 10, Explored core 2. Tune in playtest. |

Still open (decide when reached, not before): which building grants extra field parties; exact castle-upgrade ladder for charges; reagent identity for summoning; whether castle attacks are pulled from patrols, corruption, or scripted only at first (recommend scripted + kingdom hostility, no patrol AI at strategic scale in v1).

## 7. Risks and counterarguments (confidence: moderate)

- **Losing the castle's tactile presence.** The castle moving hex-by-hex was the thing that made it *yours*. Going fully strategic risks making it a cursor. Mitigation: castle attacks and crew defense (now ruled in) give parking decisions weight; add a visible arrival ritual (big reveal animation, waypoint conjuring).
- **Abstracting overland travel removes overland encounters.** Patrols, weather, and map events between POIs currently produce texture; abstracted travel deletes that. Mitigation: a small "travel event" roll on the way to a waypoint, or none at all if playtesting says the micromanagement was the problem rather than the encounters.
- **Player-rarely-in-combat.** The player keeps their full deck but uses it roughly once a lunation; most fights are piloted through companion wizards carrying a subset of that deck plus flair cards. Identity shifts partway from spellcaster to manager (closer to Darkest Dungeon / XCOM than Slay the Spire). Remote casting, allied slots, and castle defense are the compensating design — the player must feel their tinkering in every fight even when absent. Budget real authoring time for remote spells and make summoned fights feel like events.
- **Multiple parties as an upgrade.** Cheap to model, expensive in UI once unlocked (party switcher, per-party loadouts, simultaneous runs). Keep it data-only until the single-party loop is proven fun.
- **Scope.** This touches expedition, roster, deck editor, campus, and card data at once. The build order front-loads the loop change (steps 1–4) so the rest can be cut without stranding the game.

## 8. Related rulings to respect
- Card text conventions and sigils: `claude/session_log_2026-09-14_card_text_rulings_and_sigils.md`.
- Class unlocks gated by faculty; stances innate (2026-07-29) — see `design-decisions` memory.
- Discovery is persistent world state (keystone, `single_world_refactor_v2` §5) — the castle's big reveal writes into it; do not reintroduce per-expedition fog.
- Campus economy must bind before any new building ladders (`campus_building_audit_2026-09-21` §5A). Waypoint costs and equipment wear are the natural sinks.
