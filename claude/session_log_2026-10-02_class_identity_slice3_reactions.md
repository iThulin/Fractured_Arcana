# Session log 2026-10-02: class identity slice 3, element reactions

**Gates:** slices 1–2 passed `tools/build-check.sh` (0 errors; the 4 warnings were pre-existing). The F10 cipher result was not reported. Slice 3 compiled and reactions trigger in play (Magos, 2026-10-02), but no visuals showed. That is fixed below; the rebuild is pending.
- Cumulative diff: `Claude outputs/class_identity_slices1-3_2026-10-02.patch` (md5 `0115dcba…`).
- Visuals fix: `Claude outputs/reaction_visuals_2026-10-02.patch`.
- New file (untracked, so not in the diff): `Scripts/Systems/Combat/Core/ElementReactions.cs` (md5 `27491dcd…`).

## What it does (`docs/class_identity_elementalist_v1.md` §2)

`ElementReactions` is now the **one runtime write path** for tile elements:
- `TileEntryReactions.ImbueTile` delegates to it. That covers enemy imbue intents, imbue-on-hit, map events, brazier spills and castle defense.
- Every card imbue site is routed through it: `ImbueTileEffect`, summon imbues, raise terrain, `ElementPick`, Terraform, Worldshaper, Maelstrom, the Avatar aura and trail, `ImbuePath`, `ImbueArea`, and attunement auto-imbue.
- Map generation still writes directly.

**Rules:** imbuing a different reactive element (Fire, Frost, Storm, Earth) onto one already there reacts.

| Reaction | Effect |
|---|---|
| Steam | Element cleared; blocks targeting sight via `FirstLosBlocker`; 2 rounds |
| Fulgurite | 5 to the occupant; rubble terrain modifier and scar; permanent; halts forced movement |
| Magma | Element cleared, hazardous, shows as molten; `StepAllowed` forbids walking in; forced entry allowed (`ForcedMayEnter`) for 6 damage and a halt; 3 rounds, then Earth; Frost quenches it to Earth early |
| Wildfire | Tile stays Fire; at round end, spreads one plain Fire tile toward the nearest unit hostile to the source team (deterministic, claimed tiles skipped, writes after expiry so a spread can itself react); 2 rounds |
| Brittle | `Unit.ApplyDamage` adds +3 per hit; a Frozen occupant takes +8, thaws, and the Brittle is spent; 2 rounds |
| Glacier | Raises a `glacier` obstacle (new catalog kind, 8 HP, high role, so it blocks movement and sight and gives High cover); breaking it leaves Frost, not rubble (`DamageObstacle` special case); melts to Frost after 2 rounds. On an occupied or blocked tile, the occupant is Frozen 1 instead and the tile keeps Frost |

**Other plumbing:**
- `TileData`: `Reaction`, `ReactionRounds`, `ReactionTeam`.
- Round tick: `ElementReactions.TickEndOfRound` after `Growth.TickEndOfEnemyTurn`. Reset and log sink are set at combat `_Ready`.
- `Unit.HighestAttunementElement` now delegates to `ElementalAttunement.HighestElement` (one tie-order rule).
- The hazard flag is now recomputed when a tile stops being Fire through a reaction. Previously it stuck on.

## Communication shipped (§2a)

| # | Item | Status |
|---|---|---|
| 1 | Cast preview | Done. `CombatSim` predictions (overlay-aware, so two imbues on one tile predict correctly), "WILL FORM X" markers. The preview now also runs when dragging over **empty** ground (reaction markers only; the HP flash still needs an enemy). `ImbueAreaEffect` added to the preview whitelist. Fulgurite damage lands in the HP preview. |
| 2 | Form on the tile | **Borrowed forms (visuals fix).** `ImbuementOverlay.SetReactionForm` reuses an element's sculpted form, recoloured with `ElementColors.Reaction`: Steam = Air ribbons, Fulgurite = Lightning spikes, Magma and Wildfire = Fire flames, Brittle = Frost crystals. Glacier = the obstacle only. `HexTile` keeps `_reaction`; while it is set, element writes re-apply the reaction form instead of hiding the overlay; clearing restores `Data.ElementType`. The name label grew to `Label3DPoi` at `Label3DPoiHeight` (preview label 0.4 above). Unique sculpted forms remain art work. |
| 3 | Tile tooltip | Done: name, rounds left, rule text. |
| 4 | 4×4 reference chart | **Not yet.** Needs a UI slot (Card Library / pause). |
| 5 | First-time explanation | **Waits for the Register bark system.** |
| 6 | Combat log line | Done ("Frost meets Fire at (q,r): Steam. …"). |
| 7 | Enemy intent reaction icon | **Not yet.** |

**Root cause of the missing visuals:** most reactions clear the tile element through `WriteRaw`, which called `HexTile.SetElement(None)` and hid the imbuement overlay. The only marker left was a size-24 Label3D at y 1.05, which was easy to lose under units and nameplates.

## Known limits
- Attunement auto-imbue (tier 2) reacts in play but isn't simulated in the preview, because it's a separate cast-time step.
- Ragnarok now sets off reactions board-wide, as designed: Steam on Fire tiles, Fulgurite on Earth tiles. Expect it to feel very different. Tune after playtest.
- Steam and Brittle borrow the Air and Frost forms, so at a glance they can be confused with a plain Air or Frost tile. The tint and label separate them; unique forms would fix it properly.

## Build gate
`tools/build-check.sh`, then an in-engine pass:
1. Ember Bolt then Frost Shard on the same enemy tile → Steam (pale ribbons and label), and a targeting block through it.
2. Fire onto Earth (Lava Flow) → Magma (orange flames); an enemy shoved onto it takes 6.
3. Frost and Earth on an empty tile → Glacier wall; break it → Frost.
4. Chain Lightning onto Frost under an enemy → Brittle (pale blue crystals); the next hit shows +3 in the preview.
5. Wildfire spreads one tile per round.
6. Each reaction's form disappears on expiry and the tile shows the resulting element (Earth after Magma, Frost after Glacier).
