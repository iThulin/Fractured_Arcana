# Session log, 2026-11-10 (01:15 to 02:30): the wording overhaul begun, the field ruled, P1 built

Continues claude/session_log_2026-11-10_timeline_end_te1.md. Work moved from the Windows checkout to the Mac (`~/Development/Fractured_Arcana`) at 01:30; Magos had committed and pushed the earlier slices ("Game over screen rework", then "Tutorial writing revisions"), and the Mac tree was clean each time before anything was written.

## 1. Wording (docs/voice_and_terms_v1.md)

**Asked, 01:15 and 01:19:** the game's text tries to be poetic without explaining anything, and has bothered him for a while; he wants a foundational overhaul of tone that keeps the theme.

**Ruled:**
- Three kinds of text: instruction (plain), rules text (the card style guide), story (keeps its voice). Story is not rewritten, only checked ("the story sections are not too bad").
- "Moon" replaces lunation ("I wanted lunation to work, but it felt too obscure").
- "Unlock" for clarity, though it loses something he loved. Resolved by the proper-noun rule: a theme word may stay as the name of a thing or ceremony (Declaration, Practical, a reading in the Register's mouth) with the plain word beside it, never as a bare verb or status.
- The pattern where story must also instruct: voice first, one plain line last. Seen in the build at 01:40: "looks good overall".

**Built and committed by Magos:** the end-of-timeline screen in plain words; V1, the loop's dialogs and fight results; V2, the opening (gate lines in `Interval.cs`, the two opening quests, eleven of the Register's notes with its own lines untouched, "Moon N" on the top bar). `CLAUDE.md` gained a "Player-facing text" section. Found on the way: the Register's barks already carry a voiced line and a plain note, so the structure existed. Fixed on the way: a fight lost before the founding would have broken an Anchor; and the old unmaking note said fragments start fresh, which the persistence model contradicts.

**Not done:** docs/voice_and_terms_v1.md still reads as a proposal and does not record these rulings. V3 onward waits for the field (below), so text is not rewritten on screens that are changing.

## 2. The field (docs/province_field_v1.md)

Claude first proposed deleting the 3D map and resolving every place from the strategic map (a carve doc, since deleted). **Rejected, 02:00:** the vision is nearer Path of Exile 2's endgame, the strategic map as the macro layer and the 3D map as the maneuvering to fights and map equivalents. At 02:13: not a node graph, which he has been steering away from on purpose. **Agreed, 02:17:** free movement over dense, guarded ground with nothing drawn; moving patrols stay ("the other factions are playing the same game as you"); one province per outing to start. **Ruled, 02:22:** FR1 to FR7 on their defaults (20 sites a province, a third fights; rations cut; about half the landmarks have a way round their guard; an outing ends at the border or the castle's camp; patrols placed from the strategic tick on arrival; castle sorties cut; the layer is "the field").

This amends C3: what retires is stepping tile by tile through fog, not the 3D map.

## 3. P1 built (applied to the Mac, uncommitted, over `7a92659`)

Through `Claude outputs/field_p1/apply_p1.py`: surgical edits to `ExpeditionManager.cs`, `ExpeditionWindow3D.cs` and `StrategicView.cs`. Not compiled on Claude's side.

- **P1-1. The brisk walk is how a party moves.** It was the Resolve from Camp A/B switch; now it is always on in the field: a click on a far tile walks there at about nine tiles a second, does not stop for sightings, and stops on a place.
- **P1-2. The field's budget is shown as days.** The counter underneath is the old ration count, four to a day, so the day clock and saves are unchanged. The HUD reads "Days left: 7.5 of 10", the path preview "about 1.5 days", and running out reads "Out of time". This is FR2 in presentation: nothing is called a ration in the field any more.
- **P1-3. Castle sorties are untouched** and still read in fuel. They go at P7.

Left behind on purpose: the `DebugResolveFromCamp` checkbox still exists and now does nothing; it is removed at P7 with the other switch.

## Gate P1

1. Godot builds.
2. Take the field. Hover a far tile: the path shows "about N days". Click: the party walks there without stopping for sightings, and stops if it lands on a place.
3. The HUD reads "Days left: X of 10" and drops as the party walks.
4. Walk until the days run out: the dialog is titled "Out of time".
5. By feel: does crossing the province in three or four clicks read as travel?

## Next

P2: the province open on arrival, sites by knowledge state, vantages, and the site card (strength, modifiers, pay) before committing.
