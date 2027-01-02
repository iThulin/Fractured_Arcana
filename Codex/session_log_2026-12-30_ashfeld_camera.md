# Expedition camera and visibility pass

30 December 2026. Based on 5bdce6ea.

Changed ExpeditionWindow3D only. Camera-relative ground dragging uses an accumulated
five-pixel threshold, wheel zoom eases, and Space recenters. A new step replaces
the previous pawn tween. Repeat refreshes for that destination leave the tween
alone. The field party gets a larger silhouette and gold ring. Alt or tile hover
reveals local details. Permanent beams are replaced by objective rings. Smaller
ash and seep motes, softer daylight and local grassland and hill mixes give the
travel view a quieter background. The shared Atlas palette is unchanged.

The isolated Godot test uses a copied save and test-only save paths. The build
check covers the uninstrumented C# source. Further playtesting should cover the
chamber transition, controller or keyboard focus, close terrain, marching across
window boundaries, fog and weather in other realms. Full terrain rebuilds,
bespoke models and continuous travel animation remain open.

No rulings needed for this pass. Review the appearance of other realms before
extending this color treatment to the strategic Atlas.

Build and run: tools/build-check.cmd exited 0. Godot 4.8 ran Ashfeld Crossing.
Validated normal and Alt views, orbit, wheel zoom, rotated drag and Space recenter.
The test sandbox disabled shader caching. No timing conclusions were drawn.

## Local integration on 2026-12-31

The clean renderer matched the handoff baseline. The applied renderer matches
blob 911fe46614c409022fa520023e3be2e06f0e8d99. The Windows build gate ended in
exit code 0 with the existing CS0649 warning in SceneMomentAssert.cs.

Godot 4.8 .NET ran the full scene moment drill in a fresh test profile.
The drill passed, including the Ashfeld step from (66,48) to (67,47), which
cost 3 fuel and survived a reload. The rendered probe copied the drill's
generated save, world seed 9, into a second isolated profile. It resumed
Ashfeld Crossing at (67,47) in Ashfall with three restored wilds patrols.
The renderer logged seven sighted places. Both tests used disposable data.

The captures in
[the local test folder](../Codex%20outputs/ashfeld-smoke-051272ed9f4248c08055f42ebc161db5/)
show travel, Alt inspection, a 91-degree orbit, overview, close zoom, and
Look Up and return. They are 1280 by 720 on Forward+ with a GeForce RTX 4090.
The camera starts at distance 16 with pitch 58.7 degrees and FOV 56.4 degrees.
At the close and overview limits the distances are 8 and 36, with FOV 49 and
75 degrees respectively. Look Up reached 16 degrees of pitch at FOV 75 and
returned to the previous camera. The synthetic drag at 91 degrees left the
pawn position unchanged. Space restored the previous camera position with
zero measured displacement. Travel and Alt captures show the same pose
with different costs and labels.

The graphical probe initially opened on the portrait display. The final
captures were taken after moving the window to the primary display and
setting its size in the test process. Persistent display settings were left
alone. Godot reported shader-cache directory errors on the second launch
and still rendered the captures. No timings are reported.

Still to verify in play: small click tremors, drag release across HUD
edges, button focus and modal input, spell targeting, hover and fog cases,
route refresh and interruption during a multi-step march. A dry daylight
comparison, pre-change captures and representative march profiling remain
pending. Crossing geometry and the miniature asset kit belong to later
production work.

Rulings needed: none for this pass.
