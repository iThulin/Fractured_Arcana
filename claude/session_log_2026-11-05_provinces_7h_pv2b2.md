# Session log, 2026-11-05: the dialogs, the map fixes (7h) and favors as deeds (PV2b-2)

Continues claude/session_log_2026-11-03_provinces_pv2a.md, whose last decision was D305.

**Asked (2026-11-04, 23:54),** with a screenshot of the "Take the field" dialog and no Go button on the screen: "Ill go with the defaults for your decisions. Lets keep the stabilit as built and do the one call in with two choices. i dont know how to send out a field party to actually test a combat encounter. I want to do the map fixes as well".

**Where:** the Windows checkout (`D:\Development\Fractured Arcana`), HEAD f5195ea, with 7c to 7f and PV2b-1 applied and uncommitted. Every starting blob matched the last pass before anything was written.

## 1. Rulings recorded

| Ruling | Recorded |
|---|---|
| PR22 (stability reads the holds) | Ruled: keep, as built in PV2b-1 ("Lets keep the stabilit as built"). |
| PR44 (favors as deeds) | Ruled: the default, one call-in with two uses ("do the one call in with two choices"). Built as PV2b-2 (section 4). |
| 7f section 9, items 1 to 8 | Built on their defaults as section 7h (section 3). |

## 2. The dialogs (00:00 to 00:10)

- **D306. The cause, and the fix in two halves.** Checked against the Godot 4.6.2 source: a wrapping Label reports a minimum width of 1 pixel; a dialog sizes itself from its contents and only grows; measured narrow before layout, the labels were many lines tall, the dialog grew past the bottom of the screen and its buttons (placed from its bottom edge) went with it. New `Scripts/UI/DialogFit.cs`: Wrap gives a wrapping label a minimum width; PopupFixed turns WrapControls off and pops the dialog at a fixed size, shrunk to the screen. The two dialogs with lists (Take the field, Post here) get both; the two that should fit their text (the scrying table, the scry desk's card) get Wrap. A sweep of every dialog in Scripts, row helpers included, found no other. Applied by `Claude outputs/dialog_fit/apply_dialog_fit.py`.
- Magos was told how to reach a fight: select the Field Party, Take the field, Go, walk onto a hostile site, Engage. Only a field party works a hostile site; the castle's sortie charts it ("The castle cannot work it: send the field party").

## 3. The map fixes, section 7h (00:10 to 00:25)

docs/provinces_v1_7h_map_fixes.md has the table. The choices behind it:

- **D307. Fix 1, the notes' list fits its area.** List = area height less the panel's chrome (its minimum height less the list's), clamped to 120..min(520, half the screen), every frame, written only when it changes. The no-region area (the left edge) still gives 520, so nothing changes off the regions.
- **D308. Fix 2, glints off by strength, not by deletion.** SeaGlintStrength 0; the zoom ramp stays for a softer glint later.
- **D309. Fix 3, a screen-space clamp against the projected frame.** The frame's inner rectangle projected at the frame's top gives a quadrilateral that turns with the camera; a seat name's box (text and halo at its pixel size, set by its alignment) is pushed inward edge by edge, three passes, with a margin of 0.6 percent of the screen's height; the shift goes back to the world through the camera at the label's depth. Seats only. A name is pushed, never flipped below its seat.
- **D310. Fix 4, 2.0 percent from a 64 pixel font.** The pieces' size; 64 stays sharp at 2 percent of 2160 pixels.
- **D311. Fix 5, the map's name only.** SeatMapName (the seat's own name, else the realm's) labels the map; SettlementDisplayName keeps "<realm> Seat" for the chronicle and the city view, where the kind says something.
- **D312. Fix 6, hidden at 0.8 of the whole-world distance.** One wheel notch in still hides; the second shows. The rule restores only the names it hid, and not during a march, whose rebuild makes new names that the rule then applies to at once.
- **D313. Fix 7, a place line of its own.** "Province, realm", with the realm as its seat is named on the map (the province readout names the ruling faction instead; unifying the two is a later ruling). The status line drops the place; a party on the road names its destination's province alone. Tooltips: the place line's adds the tile; the status line's now shows (a Label ignores the mouse by default, so it never had).
- **D314. Fix 8, the chip beside Muster.** Folded, the card is hidden and a chip "Destinations · n" stands for it; the chip unfolds, the card's button folds. RefreshDispatch records whether there is anywhere to go; ApplyDispatchCollapse shows the card or the chip.

Applied by `Claude outputs/provinces_map_7h/apply_provinces_map_7h.py`.

## 4. PV2b-2, favors as deeds (00:25 to 00:31)

docs/provinces_v1_7g_deeds_and_courts.md, section 17, has the rules and the files.

- **D315. One call-in, two uses, as a choice.** A favor whose type has a deed (Political, Military, Economic, Intelligence) opens "Call in the favor": In the field (the effect it always had) or As a deed, each with what it does and, when it cannot be had, why. The ledger's Call In button shows while either use can be had. Arcane and Passage favors go straight to their field effect.
- **D316. Both uses only inside the creditor's territory.** The field effects always required it; the deed keeps the rule so a favor is called in where its court can hear, and one rule covers both.
- **D317. A Military favor never decides a front.** It moves the invasion of the realm (the open front with the realm as defender nearest to taking it) 10 back, but never below an Advance of 1. The plan before this pass resolved the front through a new public helper in KingdomTickSimulation. Rejected: a front resolved mid-expedition runs a repulse or a guild seizure outside the lunation tick, while a run is open on the same world. Clamping keeps the front's outcome a thing fought for, and KingdomTickSimulation is untouched.
- **D318. The estate, or the capital.** A Military or Economic favor lands in the courtier's estate; a courtier without one (a legacy court before its sync) falls back to the realm's capital province.
- **D319. The Spymaster's dossier.** Every unconsumed site in the province the party stands in becomes Discovered and Known; the newly found are charted one tile around and a settlement among them grants its staging point, as the chart packet does. With nothing left to learn there, the deed cannot be spent.
- **D320. Through ProvinceInfluence.DeedIn.** A new public entry adds by province index (an estate can lie anywhere in the realm); the court's weight and ill will apply, and nothing moves while the interval walks or in a world without provinces.
- **D321. Majors.** A major Political favor's charter is +35; the other types' deeds are the same for a major favor, whose field use stays the courtier's gift.
- **D322. No Python mirror this time.** PV2b-2 adds no arithmetic beyond DeedGain, which PV2b-1's mirror covers; ProvinceSaveAssert gains AssertFavorDeeds (charter 20 and 35 in the realm only; the estate's 15 and 10; the front 10 back and never to the deciding line; the dossier; no deed for Arcane, Passage or a favor owed by the guild; none while the interval walks). It runs in Godot only and has not been run. Confidence in the rules: high; that the assert passes first time: moderate.

Applied by `Claude outputs/provinces_pv2b2/apply_provinces_pv2b2.py`.

## 5. Verification

No C# compiler reaches either shell. Each script was tested on a copy of the files first (dry run, run, a second run that refused, the copy byte-equal to the expected result), then on the checkout the same way. Every changed C# file passed the lexer, the scope check (one known, older flag) and the duplicate member check across its class's partials. Both CLAUDE.md em dash greps stay empty.

## 6. Open

- Gate 7h and Gate PV2b-2 (the docs' own sections), and a fight with a Register note open.
- Still unreported from 7f: the frame rate with AtlasNativeResolution on and off.
- The realm's name: the map's seat name in the selection panel, the faction in the province readout (D313).
- Magos committed 7c to PV2b-2 himself as a420580 before 11:20 on 2026-11-05. The cleanup below is not committed yet.

## 7. Repository cleanup (11:20 to 11:35)

**Asked (11:20),** with two screenshots (the party in the field; a fight with the margin notes open above the log, both as Gate 7h wants): "Can you look through the repository, I feel like weve added alot of files that are not actually needed for the gam eto run, mostly tools and logs. Can we take a moment to clean up those files?"

Magos had committed everything first (a420580), so every tracked file removed here is in git. Each scope below was his choice, all four the recommended option.

- **D323. Claude outputs emptied:** 225 files, 11.7 MB, every patch, apply script, bundle and preview since August, all applied. The folder stays, ignored by git (`Claude outputs/*` with `!Claude outputs/.gdignore`), and a `.gdignore` keeps Godot from importing it. Apply scripts are still delivered there and are no longer committed. The .csproj's `Compile Remove="Claude outputs/**"` stays, because .gdignore does not reach MSBuild.
- **D324. tools: the three one-offs removed** (city_compiler_proto.py, convert_negotiations_v3.py, negotiation_squeeze_sim.py). Kept: the three verify scripts (verify_negotiations.py is named by two in-game debug messages), generate_token_art.py, generate_voice_placeholders.py, build-check, glyph_cipher/ and Tile reference size.blend. Two code comments (CityBattlemapCompiler.cs, ICityCombatSource.cs) and two specs (negotiation_narrative_spec_v1.md, negotiation_tuning_v1.md) still name removed tools; they are in a420580.
- **D325. docs: 40 of the 41 session logs and verification notes removed.** Kept docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md, which seven scripts cite as their design reference. The 42 specs stay. The project's GitHub sync drops the removed logs once the deletions are pushed; the logs written to this project (claude/) are unaffected.
- **D326. Leftovers removed:** build.log, FracturedArcana.csproj.old to .old.3, the __pycache__ folders, and the two tracked .blend1 backups (Stone Pillar, Tile reference size). The untracked Tinker .blend1 backups were left alone: art in progress, not in git. The .gitignore's Blender comment lost its em dash.

Result: 276 files removed (266 tracked deletions for the next commit), .gitignore changed, `Claude outputs/.gdignore` new. Nothing the game loads was touched.

The next decision number is D327.
