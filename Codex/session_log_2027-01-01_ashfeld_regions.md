# Ashfeld release checks and regional rollout

2027-01-01. The owner authorised regional expansion after the checks available on this machine. See [travel verification](session_log_2027-01-01_ashfeld_travel.md) and [regional art](../docs/ashfeld_regional_art_v1.md).

## Built

- The expedition renderer uses the existing kingdom template on revealed land. Unclaimed wilderness gets the frontier kit. Terrain pigment bands are static so they do not compete with moving weather. Regional canopy tints, wall and roof materials, roof heights and 15 temporary landmarks reuse existing batches and shading.
- Known towns can replace a tower. Sparse countryside copies use deterministic off-centre lots, slope checks and route, site, hazard and crossing exclusions. Fog, material identity and field marks participate in refresh decisions. No new gameplay sites, movement rules, save fields or strategic art.
- Focus loss now cancels camera dragging. The [checklist](../docs/ashfeld_model_checklist_v1.md) replaces eight generic proposals with 15 named regional requests. Production models remain outstanding.
- Compiled using tools/build-check.cmd. Read build.log through exit code 0. One existing CS0649 warning in SceneMomentAssert.World.Never. Ran Godot 4.8 Mono debug at 1920 by 1080 on primary landscape display 1 with dummy audio and disposable profiles. No player saves used.

## Checks

- Before rollout, four approximate quarter turns with both zoom limits kept the party in the frustum. Inspect took keyboard focus. Movement during Look Up left the party at 61,54 with 130 fuel. Earlier camera probes lost the pawn reference on a forced rebuild, so the rotation test ran without rebuilding. Forced comparisons ran separately below.
- After rollout, repeated the three generated Ashfeld routes from the travel log. Exact multimesh buffers and array mesh vertex positions matched forced rebuilds on all three. Five stationary refreshes per run kept object and node counts stable. All three saves restored their landing coordinates and fuel.

| Seed | End tile | Fuel | Matched batches | First frames sampled | p95 ms | Peak ms |
| --- | --- | --- | --- | --- | --- | --- |
| 9 | 73,55 | 131 | 50 | 81 | 18.26 | 36.75 |
| 20261 | 61,54 | 130 | 48 | 101 | 20.04 | 43.23 |
| 104729 | 56,19 | 98 | 28 | 73 | 19.12 | 26.58 |

Frame windows use the earlier route sample counts for comparability. Seed 20261 recorded a 16.23 ms managed pause during travel. Two extended recordings also showed 104 to 105 ms frames after arrival near the deferred save. These are open performance risks. Development hardware was a Ryzen 9 9950X3D and RTX 4090.

## Regional checks

- Generated terrain on seeds 9, 20261 and 104729 supplied ten other templates. Boreal March, Cogwork Reach, The Crags, Hollow Mire, Dustreach and the shorter Glacial Threshold route reached the requested tile. A guard prevented departure in Amber Downs. Sunken Archive and Tidewrack Coast presented story decisions. The Convergence halted at low health. All ten matched forced rebuilds at the stopping point.
- An earlier longer Glacial Threshold run entered ambush deployment. The temporary runner tried to query the unloaded field and stopped. Added scene validity checks to the runner and repeated the shorter route. No claim of combat completion.
- A controlled map on seed 20261 used the same explored terrain and cleared sample lots to compare all 15 template IDs. Every style produced 18 copies in a single batch with one mesh surface. Frontier Wilds, Jade Coast, Obsidian Waste and Verdant Deep received controlled coverage only. Checked the template IDs against the data files, mesh cases and checklist.
- Local evidence in the ignored Codex outputs folder includes release-cam3, region-check-0 through region-check-2, region-tour-1 and region-tour-2, region-review-2 and region-gallery. The first comparison captured some frames during the fade. Replacement views wait for the scene. The close camera is for model inspection only.

## Remaining verification

Test an exported Godot 4.8 Mono build on the proposed minimum hardware. This machine has 4.6.2 Mono export templates. Repeat with an unfamiliar player for the five second readability check. Review interruptions, long sessions, frame spikes and imported models before release. No export, production asset import or blind playtest was performed.

## Rulings needed

No new art ruling. The earlier question about march affordability remains open.
