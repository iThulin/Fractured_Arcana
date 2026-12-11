# Field visual pass: notes to pick up later

Magos plans one large visual pass on the field after the systems work (said 2026-11-10,
12:05 and 14:07). These are the items raised or seen so far. Nothing here is built.

## Raised by Magos

1. **Province edge.** The pale dots on the border tiles are hard to see. They work for now.
2. **Hover readout.** It shows the right facts since the 3D fix, but the way the information
   is displayed should change. Screenshot of 14:05: a plain dark box, three lines, at the
   cursor.

## Seen in the 14:05 screenshot (Claude)

3. The readout's second line is the raw kind, "Combat". A guard should read "Guard".
4. The guard sentence is out of order: "Guard: holds the ground around it. Beat it to pass,
   or go around (Battle)." The tier belongs beside the word Guard.
5. The readout is one very wide line. It needs a width limit and wrapped text.
6. The readout covers the march's "about 1 day" label when both sit near the cursor.
7. Sites of unknown kind and known kind differ only by colour. A shape or icon per kind
   would carry more than a tint.
8. The beacon label over a fight reads "Combat" in large red letters.
9. The left panel still speaks the castle's language on a field run: "Weather: Blizzard
   (+1 fuel, -2 Hull, scry -2)", "Supply: in range (0/12)", and "3D expedition view. Click
   an adjacent tile to walk."
10. The "Elsewhere" panel shows the castle's fuel during a field run.
11. Patrol words ("On patrol") are small and hard to read at distance.
12. Held ground (red discs), raid lines and lure lines share one red family with fights.

Items 3, 4 and 9 are wording and belong to wording stage V3 as much as to the visual pass.

## Seen in the 14:17 screenshot of the strategic map (Claude)

13. Top bar: "Anchors 2" is drawn under "Lunation 2 of 12 · day 1 · The Quickening". The
    two overlap.
14. The top bar still says "Lunation" where the field says "Moon" (wording stage V3).
15. The Maneuvers panel (C2, 2026-11-10) lights the aimed province in gold and dims the rest
    of the map. The tint strengths and the line to the castle are first guesses.

## Added 2026-11-10, late (Magos, from play in Crownland)

16. **Weather has no visual on either map.** A storm over the party was only a line of text
    in the left panel and was missed. The field has weather emitters and cloud meshes
    (`UpdateWeatherVfx`), and they did not read at all in the 23:31 screenshots. Needs: the
    front's edge drawn on the table so the party can walk out of it, and a mark on the
    strategic map for a province under a front.
17. Field labels now grow with the camera (from distance 24, up to 1.6 times). First guess.
    At the first setting (2.6 times) the site names were far too large.
18. Seep marks on the strategic map: violet wash at 0.42, vault name above its spike. The
    excavation is a bar on the province card. A fill ring on the spike would let six vaults
    be compared without clicking.
19. Site beacons (the tall coloured beams) and their names crowd the view when many sites
    are known.
