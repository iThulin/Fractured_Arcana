# Provinces v1, section 7c: the province readout

Status: specified and built 2026-11-03 (18:48 to the evening), applied on the Windows checkout at 21:11, uncommitted. Moved out of docs/provinces_v1.md on 2026-11-04, when that doc reached the size the project tool can read in one pass; the text below is unchanged. Decisions D251 to D258 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 9. Followed by docs/provinces_v1_7d_lenses.md.

## 1. The readout (2026-11-03, 18:48)

Magos, after building and committing PV1 and PV2a (f5195ea, "Strategic holdings part 1"), found no way to see the reach in the game itself, only in the debug printout, and asked for a tooltip on hover or some other way, because the player needs to see this stat.

The stat has to be visible. The PV2 gate asks the player to choose a province to work, and that choice needs the number and the line it sits against. The Reach lens draws influence as brightness, which shows that one province is ahead of another, but not by how much or how near the hold line, and nothing on screen explains the lens.

**The case against a hover tooltip, first.**

- A hover is invisible until someone finds it, and it does not exist on a gamepad or a touch screen. If it is the only place the numbers live, a player who never points at a province never learns the rules.
- A bare number is the weaker half. The choice turns on three lines (40, where presence stops; 60, to hold; below 50, to lose) and on which way the province is moving. "34" says little. "34 of the 60 that holds it; next lunation +3, with the castle beside it" says what to do.
- A box that follows the pointer adds motion over a painted map.

So the readout leads with the state and the forecast, not only the number, and it is not the only place the stat shows: the Reach lens gets a key, and the place card already carries the line.

**Built.**

- **The readout.** Pointing at painted land shows, beside the pointer:
  1. The province's name.
  2. "A woodland province of <realm>", ending ", its capital" for a capital. The realm is named as the place card names it.
  3. A bar of the guild's influence, 0 to 100, marked at 40 (presence stops) and 60 (held): gold while held, blue otherwise.
  4. "Guild influence 34 of the 60 that holds it." or "Held by the guild: influence 72, lost below 50."
  5. What the next lunation does if nothing else happens, and why. For example: "Next lunation: +8, with the castle here."; "Next lunation: no change. The castle's presence stops at 40; deeds take it further."; "Next lunation: -2, with the castle away. The hold is lost in 11 lunations."; "Next lunation: no change. The guild rules this kingdom, so its influence does not fade."
  - The forecast is ProvinceInfluence.NextLunation: the lunation's own arithmetic, read without changing anything. The asserts check that the forecast equals what the lunation then does.
  - It shows on every lens. It hides over unpainted ground (unless the debug reveal is on), over water, over land outside every province, in city view, while a panel has the map, and while a mouse button is held for a drag or an orbit. It re-reads its province four times a second, so a deed that lands while the pointer rests shows at once.
- **The Reach key.** A line under the lens buttons while the Reach lens is on: "Reach: the guild's influence in each province. Brighter means more; a gold edge marks a province the guild holds (60 or more). Point at a province for its numbers."
- **Not built: numbers on the map (PR23).** On the Reach lens each province could carry its influence as a label at its seat. That is the best answer for a gamepad and for reading the whole map at once, and it costs about sixty labels and clutter at whole-world zoom.

## 2. As built (2026-11-03, evening)

Decisions D251 to D257 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 9. Two files are new: StrategicView.ProvinceHover.cs (the readout and the Reach key) and WorldAtlas3D.Hover.cs (the tile under the pointer). ProvinceInfluence.cs gains NextLunation, LunationsUntilLost, InfluenceLine and NextLunationLine, and ProvinceSaveAssert.cs gains AssertForecast. StrategicView.cs and WorldAtlas3D.cs get hooks only: two event subscriptions, the lens card's key, one line each in UpdateLensButtons and _Process, and one input branch. It ships as one git patch against f5195ea. `git apply --check` passes on that commit's files, and the result matches the validated blobs.

On the Python mirror the forecast equals the lunation for all 68,100 province-lunations of a randomized test on four stand-in worlds, covering all seven reasons, and the count of lunations until a hold is lost is exact. The lexer and the scope checker pass all six files.
