# Session log: Elementalist slice 15a (Weaver, Geomancer, rewordings), 2026-11-09

First Elementalist slice of `docs/class_identity_elementalist_v1.md`. Doc §2 (the reactions engine) and §4 (determinism) already shipped in slices 2 and 3. This slice covers:
- the Weaver cards (§3A);
- the Geomancer cards and the fall-on-lower rule (§3C);
- the Threefold Argument rewording and the Quench starter swap (§4).

Applied on the Windows checkout. Appliers are in `Claude outputs/slice15a/`; `files.txt` lists the 19 changed files (md5 6c2a0980…). Pool: 28 → 36 cards. Nothing was committed.

## Engine
- **New file `ElementalistWeaverEffects.cs`:**
  - `ElementTags` helpers.
  - Effects: `gain_attunement`, `imbue_highest`, `adjust_height` (amount or lower; blocks_los; max), `imbue_reacting`, `draw_per_reaction`, `alchemy_of_ruin`, `clear_reactions`, `long_argument` (with the `LongArgument` listener), `imbue_opposed_near_enemies`.
  - Predicate: `target_frozen_or_brittle`.
- **Fall-on-lower (ruled):** `adjust_height` lowering a tile by 2 or more deals 3 per level to its occupant, and the preview prices it. Raising or lowering never imbues (unlike `raise_terrain`). The tile mesh is rebuilt and the occupant's body is moved to the new height. Heights are clamped to -3..6; cards cap their raises at 3.
- **`ElementReactions` additions:**
  - `FormedCount`, counting both runtime reactions and predictions.
  - `event OnFormed(tile, reaction, source)`, raised for every runtime reaction, including Glacier's no-room freeze.
  - `ElementsOf(reaction)`.
  - `Dispel(tile, grid)`, which reuses Expire: Magma cools, Glacier melts, Fulgurite's rubble stays.
  - `Reset` clears all of these, plus LongArgument holders.
- **Anchored status:** `ForcedMove.IsAnchored`. It is checked in Push, Predict, PullEffect, PullDamageEffect and the Frost slide. Added to the StatusCatalog and the schema status enum.
- **Schema:** 9 effect types; properties `reaction_damage`, `blocks_los`, `attunement_per`, `lower`; status `anchored`.

## Cards (full T1 to T4 ladders)
- **Quench (C):**
  - Top: 3 damage and Frost on the target's tile.
  - Bottom (Kindle): Fire on a tile within 3.
  - Tiers add damage, imbue damage, range, and Slowed at T4.
- **Shatterpoint (C):**
  - Top: 3 damage, or 12 if the target is Frozen or on Brittle ground; it thaws.
  - Bottom: Storm on a tile within 4.
- **Thunderhead (U):**
  - Top: imbue_reacting Storm, radius 1, 3 damage per reacting tile to its occupant (any team, as the doc says).
  - Bottom (Hoarfrost): Frost on your tile plus `attunement_per_nearby_element` radius 1.
- **Catalyst Spark (U):**
  - Top: Fire then Storm on a tile (Wildfire).
  - Bottom: draw 1 per reaction on the board, max 3.
- **Alchemy of Ruin (R, tagged all four elements):**
  - Top: imbued tiles within 3 take your highest element.
  - Bottom (Solve et Coagula): clear reactions within 3 for attunement.
- **The Long Argument (L, once per fight):**
  - Top: listener, radius 4, 3 damage to the enemy nearest the reaction.
  - Bottom (Rebuttal): the opposed element on open tiles next to enemies.
- **Sinkhole (C):**
  - Top: lower a tile by 2 (6 fall damage) and Slow.
  - Bottom (Upheave): raise your tile by 1 and gain armor.
- **Ridge Line (U):**
  - Top: Glare Ice-style line of 3, raised by 1.
  - Bottom (Standing Stone): an empty adjacent tile raised by 2 that blocks line of sight.
- **Threefold Argument (§4):**
  - Each mode grants 1 attunement in its element via `gain_attunement`.
  - Earth mode: the tile becomes Earth and the target is Anchored 1. No Root.
  - Bottom: shield + `imbue_highest`. No thorns.
  - A full ladder replaces the T1-only ladder.
- **Starter:** Frost Lance 2 → 1, plus Quench 1.

## Deviations
- **Threefold Argument:** the per-mode attunement is a direct gain (`GainCharge`). It doesn't count as a cast, so there is no opposition drain, burst or Confluence.
- **Thunderhead bottom:** counts distinct elements within radius 1, including your own tile, which it just made Frost.
- **Alchemy of Ruin:** a tile already holding your highest element doesn't react.
- **Ridge Line bottom:** targets an empty adjacent tile, so it never raises under a unit. The LOS block is permanent, like a wall.
- **Anchored:** lasts 1 status tick.

## Checks
- Schema: all Elementalist cards are valid. The 14 failures are pre-existing (Adept/Chronomancer).
- Both em-dash greps are empty.
- Brace and paren balance is OK.
- Not compiled (no dotnet on the device VM).

## Next (15b)
- **Oathbound:** Pyre, Rime, Gale, Mountain. Each lasts the rest of the fight and is active only while you hold attunement in no other element.
- **Stormcaller:** Call the Front (weather), Raise the Glacier.
