# Tile Interaction — §10 Maps & Packs Pass (2026-08-06)

*Supplements the v1.1 addendum + §9. The "full pass" Magos authorized after the
imbue fixes verified in-game. All applied to `D:\Development\Fractured Arcana`
(patch `_maps_packs.patch`). NOT compiled here — braces/JSON verified statically;
rebuild in Godot.*

## A. Baseline tuning
- **Footprint shrunk.** `PlanImbue` was center + all 6 neighbours = 7 tiles/cast
  (13 live fire by round 6 in playtest). Now center + the imbuable neighbours
  NEAREST the caster, capped at **4** (`maxTiles`) — a coherent chokepoint patch,
  and the primary balance knob.
- **Identity split.** `caster_ember_adept` / `caster_forge_warden` reverted to
  plain `ranged_charge` (their `intentCycle` removed) — they lay fire purely via
  the on-hit rider now (1 tile/strike). The telegraphed ◈ intent moved off the
  blasters onto dedicated hazard-layers (below). No enemy double-dips.

## B. New enemies (3)
- **`caster_pyre_tender`** (fire) & **`caster_rimecaller`** (frost) — line
  hazard-layers: fragile (14 HP), `ranged_kite`, `cautious`, `intentCycle:
  ["ranged_kite","imbue"]`, `imbueOnHit` fire/frost. Their weak poke ignites 1
  tile; their identity is the telegraphed 4-tile patch. Carriers for the ◈ intent.
- **`gale_caller`** (elite, 26 HP, `behaviorKey: "shove"`) — the deferred shover
  elite. Deals no direct damage; its threat is displacement.

## C. Shover elite — new `IntentKind.Shove`
Telegraphed like the imbue intent, contained in `EnemyIntents.cs` +
`UnitRegistry.cs` (no UI touch):
- `PlanShove` locks the victim's tile (dodge by stepping off it before the enemy
  turn) and telegraphs the predicted push path via `ThreatTiles`.
- `ResolveShovePath(apply)` predicts (telegraph) or performs the push: forces the
  victim one tile at a time to the enterable neighbour FARTHEST from the shover
  (same rule as the PushEffect card), up to `ShoveDistance` (3). When applying,
  each step is a **Forced `PlaceOnTile` through a `MoveContext`**, so the entire
  tile-interaction stack fires for free — fire sears, ice slides, mutual/chain
  collisions, falls. A Frost slide or Stone anchor legitimately alters the real
  path vs the telegraph.
- `shove` is a full BehaviorKey (added to `UnitRegistry` `knownKeys`). No damage,
  telegraphed, dodgeable — the payoff is being thrown onto hazards.

## D. Validator gap closed
`reckless` / `cautious` (the §7 hazard tags, also used by the new casters) were
never added to `UnitRegistry`'s `knownTags`. They worked at runtime but the card
verifier would flag them. Now registered.

## E. Element-aware packs (14 compositions, 7 regions)
Maps are chosen by overworld terrain → recipe, so element packs go in regions
whose `baseTerrain` includes the matching element (Volcanic→volcanic_scar[fire],
Snow/Tundra→frost, Mountain→highland_crags[earth+lightning], Desert→fire). Added
via text insertion (tabs preserved, minimal diff), never replacing existing pools:
- **Fire** (Volcanic/Desert): obsidian_waste, the_crags, dustreach,
  frontier_wilds, the_convergence — ember/forge blasters + cinder_charger
  (reckless, charges through its own fire) + pyre_tender; siege packs add
  `gale_caller` to shove the player onto the fire.
- **Frost**: boreal_march — rimecaller + frost_tusk/frost_stalker; glacier_hunt
  siege adds `gale_caller` (shove across ice = slide chain).
- **Earth/lightning**: the_crags (`stoneward_line`), cogwork_reach
  (`forge_sentinels`, `arc_battery`) — basalt + bolt_sentry + arclance.

## Balance watch (next playtest)
- 4-tile imbue patches from a pyre_tender still accumulate over a long fight —
  watch total live hazard vs the O-track guarantee cap on dense maps.
- `gale_caller` shoves every turn (telegraphed/dodgeable). If oppressive, give it
  a cooldown cycle (`intentCycle: ["shove","hold_ground"]`) rather than nerfing
  the push.
- `ShoveDistance` (3), `maxTiles` (4), and pack composition are the knobs.

## Remaining (not in this pass)
Battlefield-tactics E-track (LoS-shaped arenas, map objects, map events) is a
separate spec/track. Within tile_interaction, the shover + hazard pathing +
imbue generation are all now live; the system is feature-complete pending
compile + balance.
