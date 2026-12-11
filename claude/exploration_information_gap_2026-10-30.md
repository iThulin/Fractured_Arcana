# Exploration: the information gap (diagnosis and plan)

**Date:** 2026-10-30. **Source:** `main` at fb7e96e (2026-10-28), read directly. Line references are from that commit; re-verify against the live tree before patching (paste-first rule).

**Status (later the same night):** rulings taken (section at the end). Step 2 is built as slice 1 (`claude/session_log_2026-10-30_exploration_info_slice1.md`). Step 3 is specced as `docs/knowledge_ladder_spec_v1.md`, which supersedes the Step 3 sketch below and adds one finding this report missed (the wild is nearly empty; see "Correction").

**Frame (Magos, 2026-10-30):** exploration falls short of the original vision. "It almost feels like you are sending commands but not actively making choices other than clicking around a map that you don't have any information about." Visuals were deferred on purpose, and Magos suspected they are a big part of it.

## Verdict

The exploration layer shows the player the price of every option and the value of none. Every move carries legible costs (fuel, rations, Hull, days, camp threat odds, Supplies, dive charges). Almost nothing tells the player what is worth going to. When options differ only in cost, a choice collapses into an order, which is the "sending commands" feeling.

This is not mainly a visuals problem, but the missing piece does have to be drawn. The information layer is mechanics that has been filed under art.

Confidence: high on the code facts below; moderate to high on the diagnosis.

## Evidence (read from source)

| Finding | Where | Confidence |
|---|---|---|
| A world POI is either invisible or known. There is no partial state. | `WorldData.cs:121` (`WorldPoi.Discovered` is the only knowledge field) | high |
| The atlas draws nothing for an undiscovered POI. Charted ground is a pale underpainting of the terrain hue. | `WorldAtlas3D.cs:2006`, `:3028` | high |
| A castle march charts radius 2 along its route and never discovers a POI, by design. | `CastleMarch.cs:73` | high |
| A new world starts with 3 POIs discovered. | `WorldGenerator.cs:58` | high |
| The place card gives coordinates, terrain, kingdom, kind, availability, dives left and affixes. Nothing about what lies around the site. | `StrategicView.cs:5930` | high |
| The dispatch rail is "where a force can go from here, and at what cost": anchors with method and cost. | `DispatchTargets.cs:5` | high |
| Sortie vision is one tile. The Arcanist castle and a crewed Lens Room add one each; weather subtracts. | `FogOfWarManager.cs:32`, `CastleTypeDef.cs:131`, `CrewStations.cs:53` | high |
| The July frontier lures are still chosen on every deploy (3 of them, at least 5 tiles out, at least 3 apart). | `FogOfWarManager.cs:146` and `:175`, called from `OverworldPartyToken.cs:87` | high |
| The 3D sortie view ignores the `Landmark` and `Objective` overlay flags. Every revealed POI is the same small dab, and nothing draws at Silhouette. | `ExpeditionWindow3D.cs:3049` (`RebuildMarkers`) | high |
| The lure beacon (glow and ring) exists only on the retired 2D hex. | `OverworldHex.cs:274` | high |
| Signals are hover-only, and only for Narrative POIs. | `PoiSignal.cs`, `ExpeditionManager.cs:2922` and `:3031` | high |
| A stride never halts when something new comes into view, and it routes around known encounters (path weight 6). | `ExpeditionManager.cs:1442`; halt list in `StrideStep` at `:2058` | high |

Consequence: in the only view played since 2026-09-21, the horizon pull built on 2026-07-18 is gone, and the world map has no layer for "something is out there" at all.

## Correction (added later on 2026-10-30)

This report missed a second cause, found while specifying Step 3: **the wild holds very little to know about.** `WorldGenerator` places 5 wild places per kingdom (thinned from 12, per its comment) from `{Combat, Combat, Combat, Outpost, Rest}`. Narrative and Negotiation places are generated only inside settlements; the one wild exception is the companion rescue site. On a typical world that is roughly 48 wild places, about one per 135 wild tiles, 60% of them fights, so a sortie window in open country holds about two (high confidence on the generator facts, low to moderate on the per-tile figure). The information fix and a composition fix (ruling W1 in the spec) are needed together.

## The pattern across three playtests

- 2026-07-18: "moving around a grid trying not to get picked up by patrols", empty, nothing to find in the distance.
- 2026-09-21: too much castle micromanagement at hex scale.
- 2026-10-30: sending commands, not making choices, no information.

These read as one disease: a move with no decision in it is a chore. July treated the information side (signals, lures, intel verbs) and it helped. September treated the number of moves (abstract march, dispatch rail, postings, pass time). That removed the chore and the remaining agency with it. The August, September and October restructures each changed who moves and at what scale; none changed what the player knows before moving. A fourth restructure would repeat the pattern. Confidence: moderate.

The seed is in `run_structure_v2.docx` itself. Section 2a wants a player who "sees almost nothing"; principle 2 makes information the primary resource. The build followed the first half.

Two supporting points from outside the project:

- Curiosity needs a specific gap the player can name (Loewenstein's information-gap account, Psychological Bulletin, 1994). A blank map has no such gap, so it produces no pull.
- Principle 7 ("surprise is sacred") depends on the same thing: surprise needs a prediction to break. A blank map can only fill in.

## Scorecard against run_structure_v2 section 17

| # | Principle | State |
|---|---|---|
| 1 | Exploration is the game | Failing. The home screen is a logistics board; exploring is a sub-mode behind two orders. |
| 2 | Information is the primary resource | Failing. Knowledge is binary; many reveal verbs exist with no partial state to write into. |
| 3 | Every school explores differently | Unverified here. 36 overworld spells exist; the audit should record whether any get cast. |
| 4 | The map tells stories | Failing before discovery. Charted ground offers hue and corruption, nothing to read. |
| 5 | Regions are places | Delivered (persistent single world). |
| 6 | The budget creates tension | Over-delivered: six cost readouts and no value readout. |
| 7 | Surprise is sacred | Failing: no expectation to violate. |
| 8 | 30 to 50 minutes and done | Superseded by the cycle structure. |

## Plan, with gates

### Step 1. Decision audit (one evening, no code)

Play the First Lunation quest and one free lunation. Put every click in one bin:

- **Choice:** two or more options I valued differently, and I hesitated.
- **Command:** one obvious answer, or options I could not tell apart.
- **Bookkeeping:** confirms, pass time, menus.

For each Choice, note what decided it and whether that was value or cost. Then the blank-map test: would the move have been the same with the map blank?

Prediction (moderate): fewer than one click in five is a Choice, and nearly all of those are decided by cost. If the prediction fails, the problem lies elsewhere (payoff quality is the next suspect), and the cost was one evening.

With slice 1 in, run the audit twice in one build: once with Debug, EXPEDITION, "Classic Exploration (A/B baseline)" on, once with it off.

### Step 2. Put the lures back (one session) *[built: slice 1]*

- `RebuildMarkers`: draw `Landmark` tiles as a column of light that reads at any fog state, with a floating label carrying the signal (or the kind, for functional POIs). Draw the `Objective` the same way at Silhouette.
- `StrideStep`: a new halt, "Something sighted", when a tile entering vision holds a POI that was not visible before the step.
- **Gate:** a sortie in which you change course because of something you saw. If that never happens, stop and revisit the diagnosis.

### Step 3. The knowledge ladder (spec first, then build)

Superseded by `docs/knowledge_ladder_spec_v1.md`. The spec keeps `Discovered` as the Sighted stage (no migration) and adds `Known` as a new field; it starts the camp radius at 8 and logs the count. The sketch below is kept as written.

Replace binary discovery with a ladder per place: Unknown → Rumored → Sighted → Known.

- **Rumored:** a fuzzy area (centre plus radius) and a signal line. The place is somewhere inside it.
- **Sighted:** exact tile and kind. Contents unknown.
- **Known:** visited or scried. Today's `Discovered = true`.

Data: one field on `WorldPoi` (`Knowledge`, with `Discovered` kept as a derived read so old saves load) and one new struct, `Lead` (id, POI id, centre, radius, signal, source). That is inside the two-struct rule. Round-trip asserts before any rendering.

Sources, all built on verbs that already exist:

- **Castle camp:** making camp sights POIs in a radius, sized so an average camp sights 2 to 3 places. My rough count of the 158×96 generator puts that near radius 7 (low confidence; measure it). Kind visible, contents hidden, height adds range. This gives parking a purpose without breaking the discovery keystone. Scrying Chambers keeps its value by lifting Sighted to Known, so pressure-test finding 3 still holds.
- **Cities:** each visit yields one or two rumours about places within reach.
- **Companions:** each companion carries one lead tied to their backstory. It becomes a Rumor on recruitment.
- **Negotiation:** the `chartRadius` and `revealPoiKinds` clauses in `negotiation_ledger_spec_v1.md` section 2f write Sighted.
- **Everything else that reveals:** encounter `RevealPois` (carried over in the 2026-10-28 log), the Fog-bound waystone affix, the school overworld spells and the Register all write into the same ladder.

Rendering (greybox): Rumored is a soft ring with a label on the canvas or underpainting. Sighted is a per-kind silhouette marker that ignores the mist. Known is today's marker.

### Step 4. A map of reasons

- The rail lists leads first (what is known, then method and cost), anchors second.
- The place card names what is known within a day's walk.
- Make the generator's rules learnable and consistent (for example: shard zones near corruption blooms, smoke over occupied sites, carrion birds over old battlefields), so reading charted ground becomes a skill.
- **Gate:** if a lunation can be played well from the rail without looking at the map, the map is decoration.

### Step 5. Then the art

Overworld mist step 6 (three reveal states, height-aware mist, teasers that ignore the mist; R5 in `session_log_2026-10-06_camera_lens_far_field.md`) is the visual form of Step 3. It should follow Step 3, not lead it. Height-aware vision belongs here too: climbing a ridge to see farther turns the heightmap into a decision. The "exploration paints the world in" canvas direction is right; it lacks things that poke out of the canvas.

Rule for sorting future visual work: a visual that changes a decision is mechanics, and is built now in greybox. A visual that only changes how a decision feels waits.

## Not now

- A fourth restructure of castle and party.
- More encounter authoring before Step 2's gate. Content the player cannot be lured toward gets found by accident, if at all.
- The painterly mist before the ladder exists. The mist needs something to hide.

## Rulings (taken 2026-10-30, Magos)

1. Ladder: **three stages** (Rumored, Sighted, Known).
2. The castle camp **sights places** (kind visible, contents hidden).
3. The rail becomes **a list of leads**.
4. Sortie vision: **one tile**, plus the high-ground bonus (Hills +1, Mountain +2, starting values). Built in slice 1.
5. A stride **halts on a sighting**. Built in slice 1.

Rulings still open are in `docs/knowledge_ladder_spec_v1.md` section 12 (W1, K1, S1, R1, C1, F1).

## Not verified here

- Whether the school overworld spells get cast in normal play (record it in the audit).
- Payoff quality on arrival. If the audit shows informed Choices followed by disappointment, that is the next problem.
- Whether field-party strides take any path other than the shared `StrideStep`.
