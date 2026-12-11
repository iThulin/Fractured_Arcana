# Session log, 2026-10-25: the Ceremony Hall map

**Asked:**
- **Playtest feedback** (adept, played to the Sundering): the prologue text is good but needs flow and wording work. That pass is not yet requested as a task.
- **The map was wrong:** a coast map with broken water.
- **The request:** build "a specific map for all of the prologue fights": a Hogwarts-style feast hall with a narrow, designated duel arena. The goal is to keep the teaching focused and let the player see the battle around them.
- **Rulings given:** built in code and swappable; 5 hexes wide; empty for now.
- **Later, from a Mac:** "can you reapply the changes you made to the code on this computer. I lost that last edit", and "make the scene less directly hogwarts main hall, and push it more towards a unique look".
- **2026-10-26, after building and playing the second look** (two screenshots): "The stone texture and raised platform feels off for the room, but otherwise i think this is a pretty decent stand in building. Anything we're missing or need to change?"
- **2026-10-26, after committing pass 3 as `f3788cf` and playing it** (five screenshots), six notes:
  1. The school choice in the exam, after picking a school on the founding screen, "feels weird".
  2. The prologue text is "fine, but boring": "I'll need to work on this system and what i want it to do" (the user's own task).
  3. Turn the dueling ground 180 degrees, so the player faces the archmagi, not the door, for the surprise of the invasion behind you.
  4. The ground should be "perfectly flat with no height variation".
  5. The mulligan and deployment should be "worked into the tutorial, or disabled during the tutorial".
  6. The Examiner fight feels flat and its objective is hard to read: "Most tutorials have you play through a series of actions and you see a counter mark up as you achieve that first goal."

**Done:**
- **Reapplied:** the first look went to the PC, but was never committed there. The Mac had just pulled to `8e49e11` without it. All 10 files were reapplied to the Mac, each checked against the same base first.
- **Rebuilt as "the house of the sphere":** canon (R24) says the hall was the Fast's house of the sphere, the feast is in the Refectory, and families sit in rows. So the new look has:
  - tiers of benches and a walk on each wall
  - a stepped hexagonal dais with the sphere at its center
  - six turned bowls in the six schools' colors
  - seven chairs in a ring with their backs to the sphere
  - limewash on hexagonal piers, and round-headed windows with shutters
  - shafts of daylight that never cross the floor
- **The second look built clean on the Mac** and ran.
- **Pass 3, from the screenshots:**
  - The board is laid into the floor: tiles 4 cm proud, in a slate panel.
  - The tiles are dressed pale stone with flat tops, painted on a copy of the splat template.
  - A ceiling shows only from below.
  - The bowls are bronze and smaller, and the sphere's glass and lights are clearer.
- **Pass 3 also found and fixed a bug from the first build:** "tile relief" capped `TerrainNoiseAmplitude`, which nothing reads. The tile tops' noise comes from the per-terrain `*NoiseAmp` exports, and stone's is 0.52, which made the rocky board.
- **Written:** to the Mac, uncommitted. Pass 3's build: pending.
- **The as-built record** is `docs/ceremony_hall_map_v1.md`, covering both looks, every decision and the rulings.

## Pass 4, "the turn" (2026-10-26)

**Done** (notes 3, 4 and 5; 1 and 6 wait on rulings; 2 is the user's):
- **Flat floor.** A new recipe key, `"base_terrain": {"flat": true}`, puts every tile at step 0. The hall recipes had written 0 and 0 for the height steps, which the field reads as "default": that was the hills (bug 6).
- **The turn.** The trial and the practicals start the candidate at the east end, facing the dais, the archmagi and the sphere, with the doors behind. The Register line that said "Behind you" now says "On the lectern" (D25).
- **A spawn bug caught first.** The legacy spawn code kept the player in the west half whatever the anchors said; with the anchors swapped, both zones would have landed on the center tile. The halves now follow the anchors (bug 7). A simulation confirmed the turned plan is the mirror of pass 3, and that every other recipe is unchanged.
- **The Sundering** gets its own recipe, `ceremony_hall_sundering`: the old facing, toward the east doors, which now stand open with daylight in the doorway (H8 done). Reason (D21): the Keepers arrive in the enemy's zone and the camera faces it, so the fight has to open on the doors the copy says they came through.
- **Scripted fights** skip the opening-hand sculpt (the practicals' hands are authored) and confirm deployment themselves after 0.25 s, through the normal `EndDeploymentPhase` (D23, D24).

**Written to the PC** (`D:\Development\Fractured Arcana`, on `f3788cf`, uncommitted): 11 changed files and 1 new (`Data/Maps/bf_ceremony_hall_sundering.json`). Blobs are in the as-built doc, section 3.
- Each of the seven C# files was changed by exact-once edits and written whole, the three Claude-authored ones (`HallSet.cs`, `HexGridManager.Interior.cs`, `CombatManager.Scripted.cs`) included.
- The data changes are a round-trip-checked JSON rewrite (the two hall recipes), a new recipe, and exact-match edits (the Sundering's `mapRecipe`; the two Register lines).

**Checks:**
- No compiler: the PC's Linux shell has no `dotnet`, and this workspace cannot reach the .NET download host (refused by policy). The checks were static.
- The lexer passed on all 7 C# files. Every name the new code uses is declared where expected. There are no local-name clashes in the patched methods.
- All four JSON files parse. No other recipe sets anchors.
- The spawn plan simulation covered 1/1, 3/3 and 2/4 slots, in both facings, with the old and the new filter.
- On the PC, each file matched its `f3788cf` blob before the write and its new blob after. No em dash.

**Test** after `dotnet build`:
- The trial opens on the Examiner with the dais behind her.
- The board is flat.
- No Opening Hand dialog appears.
- Deployment passes by itself, with `[Scripted] Deployment confirmed: the party stands where the story puts it.` in the log.
- The Sundering opens on the open doors, with the Provost by you at the lectern end.

**Rulings asked, then answered and built the same day** (`claude/session_log_2026-10-26_prologue_tutorial.md`):
- **Q1, the double school choice:** the founding pick is the intention. The Examiner reads it back.
- **Q2, the trial's goal:** a checklist that ends the trial. It has four steps with counters and a 6-round cap.

## Written

- **To the PC** (first look, uncommitted there): `HallSet.cs` and `HexGridManager.Interior.cs` (new), plus 8 surgical edits: `CombatManager.cs`, `HexGridManager.cs`, `HexGridManager.Spawns.cs`, `MapRecipe.cs`, both hall recipes, `prologue_fights.json` and `prologue.json`. A second write of `HallSet.cs` before any build fixed it to canon: seven chairs, the honored chair nearest the sphere, the cradle at a seated reach, the gallery and side door, the drape removed.
- **To the Mac:** the same 10 files. Then `HallSet.cs` rewritten whole (Claude-authored, so a complete drop-in) for the second look, plus three data edits:
  - both recipes' atmosphere and background, as a round-trip-checked JSON rewrite
  - the trial opener's line, as one exact match: "Benches stand in rows for the families."
- **Save:** nothing new.

## Checks run

- **No compiler was reachable,** so the checks were static.
- **Lexer:** all 10 files pass. The declarations lost from `HallSet.cs` are the first look's, and nothing refers to them.
- **Declarations:** every repo name the new code uses is declared where expected, with the access it needs.
- **Godot API:** every member used already appears elsewhere in the repo, apart from:
  - `PrismMesh` (first look only)
  - `SphereMesh.IsHemisphere`
  - `StandardMaterial3D.AlbedoTexture`
  - These were checked by hand.
- **Mesh winding:** the new hexagonal prism fixes its winding per triangle, against the repo's own note in `HexGridManager.WaterPlane.cs`: front faces are clockwise seen from the front.
- **Shader:** every shader parameter set exists in `painterly_world_prism.gdshader`, inside its hint range.
- **Data:** the JSON parses. All ten prologue fights name a hall recipe. No feature ops run, so the floor is empty except for the frost patch.
- **Layout:** computed for the 13 x 5 board.
  - All 20 light sheets were sampled: none passes over the board.
  - The south rays land 3.4 to 4.0 m from the wall; the board's edge is 6.6 m out.
  - The honored chair's back clears the sphere by 11 cm at the equator, and the cradle lip by 16 cm.
  - The bowls, chairs and runner do not overlap.
  - The lectern and the mark clear the frame and the lowest step.
- **The Mac:**
  - Before each write, every file matched what it replaced, byte for byte.
  - Every write had a modification-time guard.
  - Afterwards, all 10 matched by hash.
  - No em dash in any of them.

## Open

- **Pass 4:**
  - `dotnet build` and play: the trial, one practical and the Sundering.
  - Commit from the PC, with the new recipe.
  - H10 (the Sundering's facing) stands at its default. Q1 and Q2 are answered and built.
- **The copy pass:** carry "On the lectern" (D25) and "Benches" (D15) into `docs/prologue_script_v1.md`. Its section 3.6 still describes the old 10 x 8 recipe with colonnades.

- **Build on the Mac:** `dotnet build`, then play to the first fight. The log should carry `[Hall] The Ceremony Hall: 54.8 x 28.4 m around a 30.9 x 15.2 m examination floor, floor at -0.04.`
- **Next hall pass (H8):** open the east doors for the Sundering.
- **Commit from the Mac,** with the two new scripts' `.uid` files. On the PC, discard the older uncommitted copies before pulling.
- **Tuning from screenshots:**
  - the floor tone (H9)
  - the limewash against the board (H7)
  - shaft strength
  - light levels
  - tier tones
- **Cleanup:** `TerrainNoiseAmplitude` is a dead export on HexGridManager.
- **Rulings H1 to H7** are in the as-built doc. H1, the Commencement copy naming the traitor twice, is a real bug in every run, and belongs in the prologue copy pass.
- **Carried over:** slice 3 (C6, the Convergence story director) is next on the engine list, and its two rulings still stand at their defaults. The Remembrancer's Hall anchoring, A1, and RevealPois are still owed as before.
