# Battlefield Systems — Test Procedure

Everything below was built this session and **verified statically only (brace/symbol
checks); none of it has been compiled or run.** Work top to bottom — each phase gates
the next. Keep the **Godot Output panel visible the whole time**: most systems print a
tagged line when their logic fires, so you can confirm *correctness* separately from
*visual clarity* (your main worry). Correct-but-invisible is a polish bug; wrong-in-the-log
is a real bug — the console lets you tell them apart.

## Console log cheat-sheet (what prints when it works)

| Tag | Fires when |
|---|---|
| `[MapRecipe] '<id>': hazard cap cleared N tile(s)` | guarantee pass trimmed hazards at gen |
| `[MapObject] <Label> at <axial>` | a map object spawned |
| `[MapObject] <Label> destroyed` | a map object died (on-death effect ran) |
| `[MapEvent] <msg>` | a map event fired this round |
| `[MapEvent] telegraph — <msg> (round N)` | an event is one window out (telegraph) |
| `[CombatMap] terrain=... → recipe='<id>'` | which battlefield recipe was chosen |
| `[Push] <name> is immovable` | a non-pushable object resisted a shove |

If a mechanic's log line appears but you can't see it on the board, that's a **clarity**
finding, not a logic failure — note it in the clarity column, keep going.

---

## Phase 0 — Compile gate (do this first, fix before anything else)

Build the project in Godot. If it fails, the errors will be in the files this session
touched — check these first:

- **E3 objects:** `Unit.cs`, `MapObjectCatalog.cs`, `CombatManager.MapObjects.cs`,
  `Effect.cs` (PushEffect), `HexGridManager.Recipes.cs`, `CombatManager.cs`
- **E4 events:** `CombatManager.MapEvents.cs`, `HexGridManager.cs`,
  `HexGridManager.Pathfinding.cs`, `HexGridManager.Generation.cs`, `MapRecipe.cs`
- **Visual:** `HexTile.cs`, `UITheme.cs`
- **AI:** `CombatManager.EnemyIntents.cs`
- **E5 pairing:** `EncounterDefinition.cs`, `EncounterPoolLoader.cs`
- **Debug launcher:** `CombatDebugLauncher.cs`, `CombatDebugLauncher.Patterns.cs`
- **Data:** `Data/Maps/bf_*.json`, `terrain_map.json`

Most likely failure classes to expect, given the workflow: a Godot API signature I
couldn't check (e.g. `OptionButton.GetItemText`, `HexTile.SetProcess`, tuple
deconstruction), or a member name that differs from what I assumed. These surface as
clean compiler errors on a specific line — not silent.

**PASS:** project builds, main menu loads, you can reach the combat debug launcher.

---

## Phase 1 — Launcher smoke test (the harness itself)

Open the combat debug launcher. Confirm the new controls render and populate:

- [ ] **Force battlefield** dropdown lists 10 bf_ archetypes + "(from terrain)"
- [ ] **Map event** dropdown lists advance_hazard_ring, spread_element, imbue_patch,
  collapse_tiles, raise_tiles, lower_tiles, spawn_object, weather_tick
- [ ] **event element** dropdown (fire/frost/lightning/earth/arcane)
- [ ] **Disable hazard cap** checkbox
- [ ] **Map objects** section: a 0–4 spinbox per object with name + HP
- [ ] **Enemies** list is grouped under archetype headers (MELEE - ADVANCERS, etc.),
  gold headers, alphabetical within each
- [ ] **Pattern region** + **Pattern** dropdowns; picking a region repopulates patterns;
  "Apply pattern → roster" fills the enemy spinboxes (watch the status line)

**PASS:** every control is present and the pattern picker + roster grouping work. A
missing/empty dropdown here means a launcher wiring bug — fix before testing content.

---

## Phase 2 — Battlefields (10 archetypes, generation + legibility)

For each, set **Force battlefield** to it, add ~2 enemies, launch. Check three things:
it **generates** (no error, `[CombatMap]` log shows the right recipe), it's **playable**
(you can path from your spawn to the enemies — the guarantee pass promises this), and its
**thesis reads** (a new player could infer the map's point from looking).

| Archetype | Thesis to look for | Watch for |
|---|---|---|
| bf_causeway | one narrow span over water, side island with a ward stone | span width; is the water obviously impassable? collapse at round 5 |
| bf_cauldron | safe bowl, burning fire rim | is the fire ring readable as lethal? does it close inward each 3 rounds? |
| bf_terraces | stepped high ground, ranged uphill | can you see over single steps but not the top? (LoS height rule) |
| bf_warren | rock maze, no clean shots | LoS actually blocked by rock bands; lanes navigable |
| bf_courtyard | walled room, 2 doors, cracked pillars | room dark from outside once walls block LoS; pillars demolishable |
| bf_spine | central ridge, crest sees all | ridge continuous; crest lane + end lanes exist |
| bf_ford | river, 2 crossings | both fords passable; rain widens it (round 3+) |
| bf_kiln | fire corridor, no flanks | single lane; fire patches inside; brazier present |
| bf_grove | scattered cover + demolishable crystals | copses block LoS; central clearing is the only long sightline |
| bf_amphitheater | raised central stage in a basin | stage clearly elevated; lanes climb to it |

**Clarity red flags:** obstacles that don't read as cover; hazard tiles indistinguishable
from safe ground; height differences you can't perceive; a map that looks like an open
field despite the recipe. **Playability red flag:** no path to the enemy (should be
impossible — if it happens, the guarantee pass has a hole, log it).

---

## Phase 3 — Map objects (E3) — your clarity concern lives here

**Objects currently render as tinted placeholder unit bodies (no bespoke art).** So the
first and most important clarity question is: *can you tell a map object from an enemy?*
Spawn each via the Map-objects spinboxes (they appear near centre). For each, verify
mechanics via the log + board:

| Object | Test | Expect |
|---|---|---|
| Cracked Pillar (8 HP, blocks LoS) | shoot it; try to see through it | blocks line of sight; on death → rubble (difficult terrain), grey-brown tint |
| Resonant Crystal (6, blocks LoS) | kill it next to a unit | 4 dmg to all within 1 on death |
| Ember Brazier (5, pushable) | shove it toward an enemy | fire spills on its landing tile + one tile further; also on death |
| Boulder (12, pushable, blocks LoS) | shove it into a lane | becomes a mobile wall; blocks movement + LoS |
| Ward Stone (10) | stand a unit within 2, end round | that unit gains +1 armor at round start (both teams) |
| Powder Cask (3, pushable) | shoot it | 6 dmg within 1 + rubble |

Also verify the neutral-team contract:
- [ ] Objects are **not** in the enemy unit bar / roster
- [ ] Killing all enemies wins **even with objects still alive** (they don't block victory)
- [ ] Enemies **don't** attack objects (they target you)
- [ ] Non-pushable objects (pillar, crystal, ward stone) **resist** a shove
  (`[Push] ... is immovable`)

**Clarity verdict to record:** are objects distinguishable from combatants at a glance?
If not, that's the top art priority — note whether tint alone is enough or they need
distinct silhouettes.

---

## Phase 4 — Map events (E4) — telegraph legibility is the crux

Use the **Map event** dropdown (fires round 2, telegraphs round 1, repeats every 2).
The whole point is the player must *see it coming and see what changed*.

| Kind | Watch the telegraph (round 1) | Watch the fire (round 2) |
|---|---|---|
| collapse_tiles | doomed tiles **pulse amber**; log telegraph line | tiles convert to rubble; occupant shoved 1 + takes 3; grey-brown scar |
| raise_tiles | amber pulse on footprint | ground rises, **cliffs form cleanly (no seam — the fix)** |
| lower_tiles | amber pulse | ground sinks into a basin, edges stitch |
| weather_tick (storm) | one tile pulses amber | lightning: 3 dmg to that tile's occupant + lightning imbue |
| advance_hazard_ring | (non-destructive, no pulse) | fire ring closes inward one step |
| spread_element | none | element grows by adjacent tiles |
| imbue_patch | none | a patch gets imbued |

On an **authored** map: launch **bf_causeway** and play to round 5 — the centre span
should telegraph at round 4 (amber pulse + "The old span gives way" one round early),
then drop to water at round 5. Launch **bf_ford** and play past round 3 — rain should
widen the river.

**The three telegraph clarity questions (answer each):**
1. Can you tell *which* tiles are about to be hit? (amber pulse visible enough?)
2. Do you get the warning *a full round* before, with time to move off?
3. After it fires, can you tell *what the tile became*? (rubble/water/cliff legible?)

**Known caveats — do NOT log these as bugs:**
- Mid-fight **water** shows a lowered, blue-tinted bed but **no animated water surface**
  (the water plane doesn't extend dynamically yet).
- The telegraph pulse is a **color pulse**, not a fancy VFX.
- Units standing on a **raised/lowered** tile don't re-seat their own height — the tile
  mesh moves, the unit sprite may float/sink until it acts.

---

## Phase 5 — Enemy AI (§6)

| Behavior | How to test | Expect |
|---|---|---|
| LoS parity | put a ranged enemy behind cover from you on bf_warren | it repositions for a shot instead of firing through walls |
| Hazard avoidance | cautious enemy near fire (bf_cauldron) | it paths *around* the fire; a "reckless"-tagged one walks through |
| Telegraph avoidance | inject collapse_tiles, watch enemy pathing round 1 | cautious enemies avoid the pulsing tiles |
| High-ground preference | ranged enemy on bf_terraces/bf_spine | it climbs to out-elevate you rather than fighting from below |
| Shover | field the gale_caller elite | it shoves you into hazards/off ledges |

Use the **enemy roster groups** to find these fast: Ranged · Kiters/Artillery for LoS +
high-ground, Shovers for the gust elite. The Enchanter check still matters: confirm
*some* enemies do walk onto hazards (reckless), or the trap class has nothing to catch.

---

## Phase 6 — Integration fight

One combat that stacks everything: Force **bf_cauldron**, Apply an expedition **pattern**
(pack of weak bodies), spawn **2 ember braziers + 1 boulder** near centre, set map event
to **collapse_tiles**, bring the **Enchanter** deck. Play 6+ rounds. You're checking that
the systems compose without the board becoming unreadable — overlapping fire ring +
telegraph pulses + hazard tiles + object bodies is the worst-case clarity stress test.
If *this* fight is legible, you're in good shape.

---

## Visual-clarity rubric (apply to every element above)

Score each on a quick 1–3 and note anything ≤2:
1. **Identity** — can I tell what this is without clicking it? (object vs enemy, hazard vs
   safe, cover vs decoration)
2. **Intent** — can I tell what it's about to do? (telegraph, enemy aim, ring closing)
3. **Aftermath** — can I tell what changed after it resolved? (collapsed tile, imbued
   tile, demolished cover)

The recurring risk with everything added this session is **layer overload**: threat
tint, telegraph amber pulse, element imbues, terrain scars, move highlights, and object
bodies can all stack on the same tiles. If two signals fight, that's the finding to
capture — which pairs are ambiguous, and which should win.

---

## Bug log template (per finding)

```
[area] phase / archetype / event
what I did:
what happened (+ console line if any):
what I expected:
severity: crash | wrong-logic | clarity | polish
```

Separate **wrong-logic** (console line missing or says the wrong thing) from **clarity**
(logic fired, I just couldn't see it) — they route to different fixes: logic bugs to code,
clarity to art/VFX/color.
