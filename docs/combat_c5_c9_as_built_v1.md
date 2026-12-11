# Combat C5 to C9: the rules as built (2026-11-25)

Status: BUILT and PLAYED. Owner, 2026-11-25: "everything looks and plays well enough." Windows checkout `D:\Development\Fractured Arcana`, branch `combat/c3-posts`, uncommitted on top of `96c631d` when this was written.

The five stage docs were written as each stage was built, and several rules changed afterwards. Where this doc and a stage doc disagree, this doc is right.

- `docs/combat_c5_edge_withdraw_v1.md` (withdraw)
- `docs/combat_c6_extraction_v1.md` (reach as an extraction)
- `docs/combat_c7_work_objects_v1.md` (work objects)
- `docs/combat_c8_obstructions_v1.md` (the barrier)
- `docs/combat_c9_enemy_interactions_v1.md` (enemies and the board)

## 1. Withdraw (C5)

- Each party unit leaves by itself. It must stand on an exit tile, be selected, have 1 action point, and have no enemy next to it. Your turn, round 2 or later. One press, no confirm.
- The exit is the player's deployment tiles, outlined in green for the whole fight.
- A unit that leaves keeps its health and cannot come back. The fight goes on for the rest.
- The fight ends as Withdrawn (no rewards, no Anchor spent) when the last party unit leaves, or when everyone still on the board falls after the wizard has left. If the wizard is still on the board when the rest fall, it is a defeat.
- Offered in field fights. The debug launcher has an "Allow Withdraw" box.
- Summons, constructs, structures and troop lines cannot leave.

## 2. Reach, as an extraction (C6)

- The marked ground on the far side is the **far exit**: gold outline and green outline.
- Units leave by it one at a time with Withdraw, under the same rules and cost.
- Won the moment half the party, rounded up, is out by the far exit with the wizard among them. The party for that count is everyone still standing on the board plus everyone who left by either exit.
- **Left behind:** party units still on the board when the fight is won lose half their current health.
- **Held exit:** while any living enemy stands on the far exit, nobody can leave by it.
- The Withdraw button shows in every reach fight. Leaving by the deployment tiles is still possible where Withdraw was already offered, and does not count.
- The board grows by 3 size steps (radius 5 becomes radius 8).

What stands in the way:

| Thing | Rule |
|---|---|
| Warden | The toughest plain melee enemy, posted on the far exit. Strikes within 3 tiles. Leaves its post once hurt. |
| Picket | Half the roster again (1 to 3), spawned just outside the barricade. Those that can hold a post do. |
| Barricade | A ring of objects one step outside the far exit. Cracked Pillars (8 health, block sight, leave rubble), every fourth a Powder Cask (3 health, bursts for 6). |
| Gateway | Two ring tiles facing the middle of the board. **Starts open.** |
| Gate Winch | **Inside the ring**, two or three tiles round from the gateway, never beside it. |
| Gate keeper | One more enemy from the roster, beside the winch. On its turn it closes the gate if a party unit is within 4 tiles of the gateway. It does this once, then holds a post. If no suitable enemy can be placed, the gate starts closed. |

## 3. Work objects (C7)

The Interact action already existed (levers, hammering obstacles). A work object is a map object that answers to it with an effect of its own. Stand beside it, pay one melee action. A plain click works it.

| Object | Health | Worked |
|---|---|---|
| Gate Winch | 8 | Closes or opens the gate within 4 tiles of it. |
| Field Supplies | 4 | The unit regains up to 5 health. Used up. Debug object list only. |
| Signal Fire | 8 | Put out, if not yet lit. |

**The gate comes down on what is under it.** When a gate closes, any unit in the gateway, friend or foe, takes 6 damage. If it lives it is thrown to the free tile beside it farthest from the winch, and the gate closes on its tile. With nowhere to be thrown it holds that tile open. A field object in the gateway keeps its tile open.

**Where a winch stands (ruled 2026-11-25):** on the defender's side of the work, and only there. One winch per gate. Two or three tiles from the gateway, never in or beside the opening.

## 4. The barrier (C8)

- A **palisade** from one edge of the board to the other, through the midpoint, across the fight's axis. 2.2 tall against a unit's 1.5. It blocks movement **and sight**. 10 health a section. The same on every biome.
- It is drawn on for 10 tiles past each edge of the board. Those pieces are looks only.
- Spawn tiles and open water are left as gaps.
- A two-tile gateway at the midpoint, **open** at the start.
- One Gate Winch, on the party's side, against the palisade two tiles along from the gateway.
- Rolled in real fights: 15% at skirmish tier, 35% at other tiers. Never in reach, hold-zone or protect fights, exams, scripted fights, sieges, interiors or the castle deck. The debug launcher's "Obstruction" dropdown forces or forbids it.

## 5. Enemies and the board (C9)

- **Walking round.** On a map with a barrier or a reach barricade, melee enemies score moves by walking distance, so they go through the gate. On other maps they move as before.
- **Breaking through.** A melee enemy with no walking route to its target walks to the nearest breakable thing in the way and hits it for its attack damage. A post-holder never does.
- **Opening a gate.** If a winch with a closed gate can be walked to, the enemy works it and does not hammer. With one winch per gate on the defender's side, this only happens when enemies are inside their own work.
- **Closing a gate.** Only the reach gate keeper (section 2).
- **Signal Fire.** One on every barrier map, on the enemy's side, 4 to 6 tiles from the gateway. The plain melee enemy nearest it is the runner. If it reaches the fire it lights it, and 2 enemies from the roster arrive 2 rounds later. The fight cannot be won until they have arrived. Stop it by killing the runner, breaking the fire, or putting it out. Because the palisade blocks sight, the fire cannot be shot from the party's side.

Three runtime-only behaviour keys carry this, on the pattern of `hold_post`: `light_signal`, `man_winch`, and the post itself. Each has a line in `UIContent.cs` that the nameplate tooltip shows.

## 6. Debug launcher

- The objective boxes are in the first section, with Allow Withdraw.
- "Obstruction": (roll), none, barrier.
- Object list: Field Supplies and Signal Fire added.
- Settings: the Developer tools button turns Debug Mode on as it opens.

## 7. Open

- The barrier's live roll (15% and 35%) and the Signal Fire that comes with it have been played in the debug launcher only. Not yet judged across real field fights.
- Nothing an enemy does to the board is shown as an intent: hammering, opening a gate, closing the gate, running for the fire. The warnings are log lines and nameplate text.
- A ranged enemy shut behind a closed gate has not been looked at.
- The runner does not defend itself until the fire is settled.
- Work objects and barricade pieces use the placeholder unit body. The palisade is a placeholder slab.
- The wave size, the picket size and the keeper do not scale with tier.
- Whether Withdraw should cost a day (carried from C1).

## 8. Next candidates

- An intent kind and glyph for "works an object", so gate and fire actions are telegraphed like attacks.
- More obstruction kinds: a chasm with one rope bridge that can be cut, a river with one ford.
- Seize (work K points, carry out by the exit) and destroy (break K marked objects) missions, which now have every part they need.
- A crewed weapon an enemy walks to and fires, which the party can take.
