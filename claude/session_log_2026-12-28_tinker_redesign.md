# Session log 2026-12-28: the Tinker redesign

Spec: `docs/class_identity_tinker_v1.md`. Section 7 is the as-built record.
Branch `claude/project-thread-hu7wal`, from `combat/c3-posts`, with the
Elementalist and Druid cards of the same day merged in. Compiled with
`tools/build-check.sh`: exit code 0. Run headless only. Nobody has played it
with a mouse yet.

## Built

- **Construct parts**: Grapple, Furnace, Plating and Spare Part, shown as chips.
  Each part lost with its construct gives 1 more Schematics.
- **13 new cards** with four upgrade tiers each. The pool is 37, one of them
  (Conductor's Baton) still held as unfinished.
- **The rewordings** of section 4. Conductor's Baton has its new text.
- **One path for every construct action**: the end of turn, Redline, Full Salvo,
  Firing Solution and Daisy Chain all use the same targeting and the same shot.
- **Register lines** for the first part, the first Burnout and the first
  Schematics.
- **Test suite** `tinker` in the headless player.

## Fixed on the way

- Constructs chose the nearest enemy even when they could not hit it.
- Chainflex said that the moved construct cannot act this turn, but it did.

## Checked

- Every half of every Tinker card casts at every tier it has.
- The staged results of each new and reworded half match its text.
- Card and content verifiers and the save assertions pass.
- The Necromancer, Elementalist and Druid suites still pass.
- Closing and reopening the fight after every action ends the same as leaving it
  open, both on the siege map and with parts, a Daisy Chain and a Capacitor in play.

## Not done

- Weapon Oil and Smoke Bomb (section 5 of the spec). They are items.
- No balance pass. In ordinary headless fights the player uses the starter
  deck only.

## To verify in the game

- Read the cards at every tier in the library, and the part chips on a nameplate.
- Move a part with Refit: two clicks, then a choice when there are several.
- Cast Daisy Chain on a turret and yourself, then attack.
- Let a turret burn out beside you, with and without Controlled Demolition.
- Cast Clear the Site with two construct cards in hand.

## Ruled by Magos this session

- Burnout hurts everyone next to the construct, your side included.

## Rulings needed

1. Whether Conductor's Baton leaves the unfinished list now that it works.
2. Whether the upgrade steps suit you.
