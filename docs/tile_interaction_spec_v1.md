# Tile Interaction Spec — v1

*v1 — 2026-08-06. Drafted from the live working copy (staged from
D:\Development\Fractured Arcana this session). Every engine claim is cited to a
file read today: Unit.cs (Systems/Combat/Core), TileData.cs, TargetSelectors.cs,
Effect.cs / CompositeEffects.cs (synced), README §5, plus prior rulings in
starter_deck_redesign_v1_1 (§10.3–10.4). Card specs in §8 use only verified
registry keys unless explicitly marked NEW.*

---

## 1. Purpose & Diagnosis

The complaint: push/pull spells exist across several schools but "there's no
way to actually do much with them"; AoE shapes are underused; most cards are
single-target and only read their own school's layer; combat wants more motion.

The root cause is one missing wire, not missing content. **`Unit.PlaceOnTile`
(Unit.cs:577) is the single choke point for every push, pull, swap, and
teleport, and it notifies exactly two systems: glyphs, and the
`colossus_absorb` status.** `ElementType`, `IsHazardous`, `GrowthStage`,
`Memorial`, `Height`, and `TerrainModifier` are all invisible to a unit
arriving on a tile. `TileData.CanEnter` checks only walkable/blocked/occupied —
being shoved into lava is mechanically identical to being shoved onto grass.

Meanwhile `PushEffect` and `PullEffect` already move victims **one tile at a
time through `PlaceOnTile` in a loop**. The engine already visits every
intermediate hex of every forced move. Per-tile interaction is therefore nearly
free — the loop exists; it just doesn't look down.

One synergy is already live and unadvertised: **glyphs fire on forced entry
today** (the glyph check inside `PlaceOnTile` doesn't care how the unit
arrived). Push-onto-trap is a working combo with zero engine work; no card text
or tutorial surfaces it.

Design goal: make the board a physical medium that motion travels *through*,
so that every school's tile-writer cards become payoff terrain for every
school's displacement cards.

---

## 2. The Keystone: Tile Entry Event

### 2.1 Contract

```csharp
public enum MovementKind { Walked, Forced, Teleport }

// Fired by PlaceOnTile for every tile a unit ENTERS, including each
// intermediate tile of a push/pull. Teleports fire once, at the destination.
public static event Action<Unit, TileData, MovementKind> OnUnitEnteredTile;

// Already exists (Unit.cs:485) — keep, and give it the same kind parameter.
public event Action<TileData> OnTileLeft;
```

- `PushEffect` / `PullEffect` / `push_damage` / `pull_damage` loops pass
  `Forced` on each step. The walk executor passes `Walked` per step. Blink /
  swap / summon placement pass `Teleport` (destination only — teleports do not
  cross intervening tiles, by fiction and by code path).
- Glyph triggering moves onto this bus (behavior unchanged — glyphs already
  fire on any entry).
- **The Walked/Forced distinction is the whole design.** Walking into fire is
  a cost the player chose. Being *thrown* through it is the payoff. Element
  verbs below specify which kinds they react to.

### 2.2 Loop guards (write these before the first slide ships)

- A single effect resolution may force-move a given unit at most **10 tiles**
  total (slides included). Hard cap, logged when hit.
- A unit triggers a given tile's entry reaction at most **once per
  resolution** (prevents glyph→push→glyph ping-pong).
- Entry reactions resolve in fixed order: **terrain/element verb → glyph →
  statuses** — deterministic, no simultaneity questions.

---

## 3. Element Verbs

Elements stop being paint and become physics. Each element gets exactly one
movement-facing verb. (`TileElementType` today: None, Fire, Water, Earth, Air,
Arcane, Frost, Shadow, Lightning — only Fire/Frost/Lightning/Earth are ever
written by the imbue mapping.)

| Element | Verb | Rule |
|---|---|---|
| **Fire** | **Sears** | Entering a Fire tile deals 2 damage (or +2 Burn stacks if the status-counter system from the status_v2 discussion ships). Triggers on **Forced** entry and on end-of-turn standing (current hazard behavior). Walked entry: no trigger — the player already pays the positioning cost. |
| **Frost** | **Slides** | A unit entering a Frost tile (Walked or Forced) is immediately moved 1 further tile in its direction of travel, repeating while it remains on Frost. Slides are Forced movement for all downstream triggers, obey `CanEnter`, and can collide (normal collision rules, §4). The fluidity engine: a push 2 across an ice sheet is a push 5. |
| **Lightning (Storm)** | **Conducts** | On Forced entry: 2 damage to the enterer **and** to every unit adjacent to that tile. Clumps on storm ground are a detonation waiting for one shove. |
| **Earth (Stone)** | **Anchors** | Forced movement onto a Stone tile ends immediately (the push stops there; no collision damage — stone catches, it doesn't crush). Enemy counterplay tile; also the Elementalist's existing defensive identity. |
| Water / Air / Arcane / Shadow | **OPEN RULING** | Unused today. Either cut from the enum (it's save-serialized — append-only, so *deprecate*, don't reorder) or reserve: Air = entering costs +1 move point; Shadow = unit on Shadow can't be targeted at range >2; Water/Arcane TBD. Recommendation: deprecate now, reserve Air for a future wind school. Don't let card authors see eight elements when four work. |

`ElementStrength` (TileData.cs:105) is written as 1.0 everywhere and read
almost nowhere. Reserve it as **tile intensity** — the tile-side twin of status
stacks (Fire at strength 2 sears for 4, decays 1/turn). Do not build this in
v1; just stop treating the field as dead.

Growth and Memorial get verbs too (they are elements in all but name):

| Layer | Verb | Rule |
|---|---|---|
| Growth ≥2 (Thicket) | **Grasps** | Forced entry: the unit is Rooted for 1 turn (owner's enemies only). Data twin of the existing `entangle` effect, made ambient. |
| Memorial | **Stirs** | Forced entry onto an unconsumed memorial: 3 shadow damage to the enterer if hostile to the memorial's owner; memorial is not consumed. The Necromancer finally cares where enemies get shoved. |

---

## 4. Collision & Elevation Physics

Current state: push stops when no `CanEnter` neighbor increases distance from
caster; `collision_damage` hits the victim only. Pull deliberately deals no
collision damage (being pulled adjacent is positioning, not a hazard) — **keep
that asymmetry**, it's correct.

Changes, in order of value:

1. **Mutual collision.** When a pushed unit collides with a *unit*, both take
   the collision damage. Pushing enemy A into enemy B is now a two-for-one and
   the board reads like billiards.
2. **Chain shove.** A pushed unit that collides with an occupied tile
   transfers 1 tile of remaining push to the occupant (once — no recursive
   chains in v1; the loop guards in §2.2 apply). Pushing one enemy into a line
   moves the line.
3. **Falling.** Being force-moved off a `Height` drop ≥2 deals 3 damage per
   step of drop. Force-moving *uphill* by ≥2 is illegal (the push stops, normal
   collision applies). `raise_terrain` and `BlocksMovementByHeight` already
   exist and are currently mechanically mute — this is their payoff.
4. **Stone catch** (from §3): forced movement ends on Stone, no damage.

Explicitly rejected: collision damage scaling with push distance remaining
(hidden math the player can't read from card text), and pull collision (see
above).

---

## 5. AoE Doctrine

Ruling 10.3 stands: no radius blobs; shaped damage rewards the player's
positioning. Two extensions:

1. **Displacement is the clump-maker.** Pull-then-cone is a two-card plan the
   engine supports *today* (Tectonic Shatter's Grand Confluence tier does it in
   one card at rare). The pattern must exist at common as two cards that find
   each other — see Repulsor Ring / Cinder Cone below.
2. **Tile-counting AoE is never dead.** Some AoE should count *tiles*, not
   units: "damage enemies in the cone; imbue every tile in the cone." Against
   the standard 2–3 unit encounter, the miss is terrain for your next shove
   instead of wasted text. Implementation is the existing two-retarget
   pattern — same shape, same aim point, one pass `enemies_only`, one pass
   `include_tiles` — no engine work.

Targeting layer inventory (verified in TargetSelectors.cs today): `self`,
`unit`, `tile`, `empty_tile`, `aoe` (radius / include_tiles / enemies_only),
`ring` (hollow donut), `line`, `cone` (expanding), `adjacent_to`,
`nearest_to_target` (chain bounce), `by_tag`, `element_tile`,
`nearest_memorial`, `unit_then_tile`, `unit_then_direction` (aimed shove —
**already live** via `push_aimed`), `global`. The shapes were never the gap;
cards using them are.

---

## 6. Writer / Reader Matrix

Every school writes board state; almost nobody reads a foreign layer. The
design law going forward: **each school gets at least one common that reads a
layer it doesn't write.** Drafting mixes schools — cross-layer readers are what
make a drafted deck a combo instead of two half-decks in one sleeve.

| School | Writes | Reads today | Should also read (v1 target) |
|---|---|---|---|
| Elementalist | Elements, rubble, height | Own elements | Glyphs (shove onto), height (fall damage) |
| Tinker | Glyphs, constructs, links | Own constructs | Elements (collision on imbued tile bonus) |
| Druid | Growth, carcass | Own growth | Displacement (pull into Thicket) |
| Necromancer | Memorials, spirits | Own memorials | Displacement (shove across memorials) |
| Enchanter | Glyphs, Named, tithes | Own marks | Elements (Named + tile predicates) |
| Chronomancer | Delays, stack objects | Time state | Displacement (reactive shoves — its aim gap and its reaction identity converge here) |
| Arcanist | (tile-free by identity) | Charge | Shapes — the ring/line/cone school |

---

## 7. Enemy-Side Requirements

Fluidity dies if only the player respects the board. Minimum enemy work,
shipped alongside Phase 2 (not after):

- **One shover per faction tier.** The boar charge exists; add a wind-caster
  elite that pushes the *player* (telegraphed, per the intent system). The
  moment an enemy shoves you onto your own glyph, the system reads as a world.
- **Tile-aware pathing.** Enemy AI treats Fire/hazard tiles as +N pathfinding
  cost (they walk around fire unless the detour exceeds N). Cheap, and it makes
  player-drawn fire lines *herd* enemies — which is the fantasy.
- **Encounter recipes** (from ruling 10.3's action items): pack/formation
  encounters of 5–6 weak bodies on maps pre-seeded with element patches, so
  sweep halves and conduction get their moments.

---

## 8. Card Specs

Feasibility labels: **TODAY** = data-only against the live effect registry
(keys verified this session: `damage`, `shield`, `armor`, `push`,
`push_aimed`, `pull`, `push_damage`, `apply_status`, `imbue_tile`,
`imbue_area`, `entangle`, `retarget`, `sequence`, `conditional`,
`target_on_tile`, `caster_on_terrain`). **H1** = needs §2 entry event.
**H2** = needs Frost slide. **H3** = needs §4 collision physics. NEW = a new
effect/predicate key that ships with its hook.

Speeds use the current Studied/Reflex vocabulary. Rules text follows
card_text_style_guide_v1 (statuses capitalized and stated, "(collision N)"
notation as used by the live pool).

### 8.1 Backdraft — Elementalist, Common — TODAY

The setup/payoff pairing for fire terrain; the common-rarity teach for
"tiles are ammunition."

```json
{
  "id": "elementalist_backdraft",
  "status": "wip",
  "name": "Backdraft",
  "school": "Elementalist",
  "rarity": "Common",
  "top": {
    "name": "Backdraft",
    "mana": 1,
    "speed": "Studied",
    "rules_text": "Deal 3 damage. If the target stands on a Fire tile: deal 6 instead and push it 2 (collision 3).",
    "tags": ["fire"],
    "targeting": { "type": "unit", "range": 5, "los": true, "enemies_only": true },
    "effect": {
      "type": "conditional",
      "if": { "type": "target_on_tile", "tile": "fire" },
      "then": {
        "type": "sequence",
        "steps": [
          { "type": "damage", "amount": 6 },
          { "type": "push", "tiles": 2, "collision_damage": 3 }
        ]
      },
      "else": { "type": "damage", "amount": 3 }
    }
  },
  "bottom": {
    "name": "Kindle",
    "mana": 1,
    "speed": "Reflex",
    "rules_text": "Imbue target tile with Fire. It deals 3 to an enemy standing there.",
    "tags": ["fire"],
    "targeting": { "type": "tile", "range": 4 },
    "effect": { "type": "imbue_tile", "element": "fire", "bonus_damage": 3 }
  }
}
```

### 8.2 Repulsor Ring — Arcanist, Common — TODAY

The ring shape finally used for what it's for: a safe center and a violent
edge. Also the Arcanist's first displacement half.

```json
{
  "id": "arcanist_repulsor_ring",
  "status": "wip",
  "name": "Repulsor Ring",
  "school": "Arcanist",
  "rarity": "Common",
  "top": {
    "name": "Repulsor Ring",
    "mana": 2,
    "speed": "Studied",
    "rules_text": "Enemies at exactly 2 from the aim point are pushed 2 outward (collision 3).",
    "tags": ["arcane"],
    "targeting": { "type": "tile", "range": 5 },
    "effect": {
      "type": "retarget",
      "targeting": { "type": "ring", "radius": 2, "enemies_only": true },
      "do": { "type": "push", "tiles": 2, "collision_damage": 3 }
    }
  },
  "bottom": {
    "name": "Inward Pulse",
    "mana": 1,
    "speed": "Reflex",
    "rules_text": "Gain 3 shield. Pull enemies within 2 toward you by 1.",
    "tags": ["arcane"],
    "targeting": { "type": "self" },
    "effect": {
      "type": "sequence",
      "steps": [
        { "type": "shield", "amount": 3 },
        {
          "type": "retarget",
          "targeting": { "type": "aoe", "radius": 2, "enemies_only": true },
          "do": { "type": "pull", "tiles": 1 }
        }
      ]
    }
  }
}
```

### 8.3 Nettle Bed — Druid, Common — TODAY

Displacement reader for the growth layer: pull them into the brambles you
already grew. `entangle` roots foes standing on growth — the pull supplies
the foes.

```json
{
  "id": "druid_nettle_bed",
  "status": "wip",
  "name": "Nettle Bed",
  "school": "Druid",
  "rarity": "Common",
  "top": {
    "name": "Nettle Bed",
    "mana": 2,
    "speed": "Studied",
    "rules_text": "Pull enemies within 3 toward you by 2. Enemies on your growth are Rooted for 1 turn.",
    "tags": ["growth"],
    "targeting": { "type": "self" },
    "effect": {
      "type": "sequence",
      "steps": [
        {
          "type": "retarget",
          "targeting": { "type": "aoe", "radius": 3, "enemies_only": true },
          "do": { "type": "pull", "tiles": 2 }
        },
        { "type": "entangle", "radius": 3, "duration": 1 }
      ]
    }
  },
  "bottom": {
    "name": "Thorn Verge",
    "mana": 1,
    "speed": "Reflex",
    "rules_text": "Deal 3 damage. If the target is adjacent to you, push it 1 (collision 2).",
    "tags": ["growth"],
    "targeting": { "type": "unit", "range": 3, "los": true, "enemies_only": true },
    "effect": {
      "type": "conditional",
      "if": { "type": "target_adjacent_to_caster" },
      "then": {
        "type": "sequence",
        "steps": [
          { "type": "damage", "amount": 3 },
          { "type": "push", "tiles": 1, "collision_damage": 2 }
        ]
      },
      "else": { "type": "damage", "amount": 3 }
    }
  }
}
```

### 8.4 Cinder Cone — Elementalist, Common — TODAY

The tile-counting AoE teach: never dead against two enemies, because the
empty tiles become fire. Two retargets, same shape, same aim.

```json
{
  "id": "elementalist_cinder_cone",
  "status": "wip",
  "name": "Cinder Cone",
  "school": "Elementalist",
  "rarity": "Common",
  "top": {
    "name": "Cinder Cone",
    "mana": 2,
    "speed": "Studied",
    "rules_text": "Deal 3 damage to enemies in a cone 3. Imbue the cone's tiles with Fire.",
    "tags": ["fire"],
    "targeting": { "type": "tile", "range": 3 },
    "effect": {
      "type": "sequence",
      "steps": [
        {
          "type": "retarget",
          "targeting": { "type": "cone", "range": 3, "enemies_only": true },
          "do": { "type": "damage", "amount": 3 }
        },
        {
          "type": "retarget",
          "targeting": { "type": "cone", "range": 3, "enemies_only": false, "include_tiles": true },
          "do": { "type": "imbue_tile", "element": "fire", "bonus_damage": 0 }
        }
      ]
    }
  },
  "bottom": {
    "name": "Ash Step",
    "mana": 1,
    "speed": "Reflex",
    "rules_text": "Gain 2 armor. Gain 2 movement this turn.",
    "tags": ["fire"],
    "targeting": { "type": "self" },
    "effect": {
      "type": "sequence",
      "steps": [
        { "type": "armor", "amount": 2 },
        { "type": "temp_buff", "stat": "movement", "amount": 2, "turns": 1 }
      ]
    }
  }
}
```

### 8.5 Compact specs — remaining eight

| # | Card | School / Rarity | Feasibility | Top | Bottom |
|---|---|---|---|---|---|
| 8.5a | **Flashover** | Elementalist / Uncommon | **H1** (NEW `push_through`: push that reports each tile crossed to the entry bus — or simply ships free once §2 lands, since plain `push` crosses tiles) | "Push target 3 (collision 3). It takes 2 damage for each Fire tile it is forced through." 2m Studied, `unit_then_direction` r4. | "Fan the Flames: imbue target tile and one adjacent tile with Fire." 1m Studied. |
| 8.5b | **Grasping Loam** | Druid / Uncommon | **H1** (NEW `board_rule` timed passive, or model as 2-turn PersistentEffect) | "For 2 turns, enemies forced onto your growth are Rooted for 1 turn." 1m Studied, self. | "Green Surge: seed growth on target tile." 1m Reflex (`seed_growth` stage 1, existing key). |
| 8.5c | **Disturbed Rest** | Necromancer / Uncommon | **H1** | "Until your next turn, enemies forced across a memorial take 4 damage; the memorial is not consumed." 1m Studied, self. | "Shoulder to Shoulder: push target 2 (collision 3)." 1m Reflex — the Necro finally owns a plain aimed shove to feed the top. |
| 8.5d | **Glare Ice** | Elementalist / Common | **H2** (imbue is TODAY; slide rule ships with hook) | "Imbue a line of 3 tiles with Frost." 1m Studied — retarget `line` length 3 `include_tiles` → `imbue_tile` frost. With §3, this card IS a bowling lane. | "Skate: move 3; tiles you leave become Frost." 1m Reflex (`imbue_path` frost, existing key). |
| 8.5e | **Impact Calculus** | Tinker / Uncommon | **H3** (mutual collision + chain shove make the text true) | "Push target 4 (collision 4). Collisions with units damage both." 2m Studied, `unit_then_direction` r3. | "Kinetic Brace: gain 4 armor. If you control a construct, it gains 4 armor too." 1m Reflex. |
| 8.5f | **Conductor's Baton** | Tinker / Common | **TODAY** (reads foreign layer via existing predicate) | "Deal 4 damage. If the target stands on a Storm tile, deal 4 to each enemy adjacent to it." 1m Studied — conditional `target_on_tile` storm + retarget `adjacent_to`. Tinker reads the Elementalist's layer. | "Shock Coupling: push target 1 (collision 2). Draw-neutral tempo shove." 1m Reflex. |
| 8.5g | **Recoil** | Chronomancer / Common | **TODAY-check** (Reflex legality in strike-response windows exists via the reaction system; verify `push` resolves correctly mid-stack) | "Reflex — response to an enemy strike: push the striker 3 (collision 4)." 1m Reflex. Closes the Chronomancer aim gap *with* its reaction identity instead of against it. | "Undertow Step: move 2 ignoring difficult terrain." 1m Reflex. |
| 8.5h | **Avalanche Verdict** | Elementalist / Rare | **H3** (falling damage) + TODAY parts | "Raise target tile by 2. Enemies adjacent to it are pushed 2 away (collision 3) — off a ledge if you've aimed it well." 3m Studied — `raise_terrain` + retarget `adjacent_to` push; the fall damage is H3's rule, not card text. | "Stone Read: gain 2 armor per Stone tile within 2 (max 6)." 1m Reflex. |

Authoring discipline (per ruling 10.4): every card above pairs its halves as
two expressions of one plan — setup/payoff (Backdraft, Cinder Cone),
commit/escape (Ash Step, Undertow Step), or aim/feed (Disturbed Rest). Bottoms
stay inside the standard verb vocabulary.

---

## 9. Cost-Ordered Roadmap

| Phase | Work | Size | Unlocks |
|---|---|---|---|
| **0 — today** | Author the four TODAY cards (§8.1–8.4) + Conductor's Baton; surface push-onto-glyph in card text or a loading-screen tip | Data only | Aimed shoves onto traps, pull-then-cone at common, tile-counting AoE |
| **1 — entry event** | §2 contract + Fire sears / Storm conducts / Stone anchors / Growth grasps / Memorial stirs; route glyphs through the bus | ~1 engine day + tests | Every existing imbue card becomes a displacement payoff; Flashover, Grasping Loam, Disturbed Rest |
| **2 — slide** | Frost slide (walk executor + forced-move loops; §2.2 guards) | ~1 engine day | Glare Ice; ice maps become the fluidity showcase |
| **3 — physics** | Mutual collision, chain shove (depth 1), falling damage, uphill-illegal | ~1–2 days | Impact Calculus, Avalanche Verdict; billiards |
| **4 — enemies** | One shover elite, hazard-aware pathfinding cost, formation encounter recipes | Content + AI | The board reads as a world, not a player toolkit |

Phases 1–2 are the whole feel change. Phase 0 costs nothing and should ship
with the next playtest so the direction gets field data before the engine work
starts.

---

## 10. Open Rulings for Magos

1. **Unused elements** (Water/Air/Arcane/Shadow in `TileElementType`):
   deprecate or reserve? Recommendation: deprecate, reserve Air. (§3)
2. **Walked entry into Fire** — free (recommendation: yes, only Forced + standing
   triggers) or does walking through fire also sear? Decides how punishing
   player pathing is.
3. **Slide on Walked entry** — recommended yes (ice should be slippery for
   everyone; it's the fun kind of hazard) but it makes player pathing spicier.
4. **Chain shove depth** — v1 caps at 1 transfer. Deeper chains are a
   possible rare/legendary unlock (`"chain": true` on push effects) rather
   than a global rule.
5. **`ElementStrength` as tile intensity** — park until the status-counter
   ruling lands, then decide both with one schema.
