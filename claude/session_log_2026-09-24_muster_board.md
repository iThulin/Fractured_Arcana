# Session log, 2026-09-24: Field Party v1 increment 16, the muster board

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo. Mirrored here.

---

# Increment 16: the muster board, and figures on the map

Asked for 2026-09-24: a way to see who is assigned to field parties and every
other place a person can be, with a visual for the people assigned. The
shared animation rig is nearly done; this is built to take it.

## Where the truth is, and why a resolver came first

Assignment lives in six places, each the owner of its own truth:
`Companion.Posting` and `FieldPartyId` (crew and field), `Council.ActiveMissions`
(envoys), `Council.Imprisoned` (the gaol), `WorldPoi.OverseerCompanionId`
(depots), `InjuredLunationsRemaining` (the infirmary). Any board that stored
its own copy would drift from at least one of them within a session.

`CompanionWhereabouts.Resolve(cycle)` (new, `Scripts/Data/FeatureBuilders/`)
reads all six and ranks them: Imprisoned over Envoy over Overseer over
Detachment and FieldParty over Crew over Campus, with injury as a flag on top.
Crew stations are computed the way the sortie computes them
(`CrewStations.AutoAssign` over the able crew), so the board names the station
the Helm will actually use. It stores nothing. The muster board, the map
figures and, later, the picker all read it, so they cannot disagree with the
systems they describe.

## The board

A right-edge drawer (`ShowMusterDrawer`, the warfront drawer's shape), opened
from a `Muster` chrome button that is never gated: "where is everyone" has an
answer in every mode. Grouped by station, then by place, so two parties and
three detachments each get their own heading. One row per person: a swatch
in their school colour (the same colour their figure wears on the map), name
and school, then place and detail ("Castle crew, Helm  ·  best in slot",
"Ashfeld depot  ·  overseer, with Field Party detachment", "the court at
Vaelmoor  ·  Gather Intelligence, 1 moon(s) left", "injured, 2 lunation(s)").

Read-only on purpose. Every verb that moves a person already lives beside the
thing they are moved to (the party picker, the posting sheet, the council
screen), and a second set on the board would be a second set to keep in
step. A row with a piece behind it selects that piece and flies the camera to
it; the drawer closes so the ring is visible.

## The figures

`CompanionFigure.Build(tint, injured)` (new, `Scripts/Systems/Strategic/`)
returns one small figure. If `res://Assets/Units/base_humanoid.glb` exists it
is instanced, tinted through the `M_Tint` named-material contract
(`unit_visual_pipeline_v1` section 3.2, duplicated per instance so one
figure's tint never bleeds into another), and plays `idle` looped if the rig
carries it. Until the file exists, a procedural stand-in of the same 1.75 m
height stands in: a tapered six-sided body in the school colour and a
skin-neutral head, the same prism vocabulary as the castle and party tokens.
Nothing in the callers changes when the art arrives; the swap is the file
appearing. `MapScale = 0.42` puts a person at about a third of a tile.

`WorldAtlas3D.SetPieces` gained two more optional lists: `partyFigures`
(parallel to `PartyTiles`, one list of school tints per piece) and
`castleFigures` (the crew). `PlaceFigures` rings them around the piece, or
around a detachment's banner pole, at radius 0.95 (1.75 for the castle).
Injured members are drawn darker rather than omitted, so a piece never looks
smaller than it is. Figures join the tile's marker set and so hide with it in
city view.

## For the rig, when it lands

Drop `base_humanoid.glb` at `Assets/Units/`. The figure code needs only the
`M_Tint` material name and, optionally, an `idle` clip. The pipeline doc's
scale ruling (1.75 m) is what `MapScale` assumes; if the rig comes in at a
different height, `MapScale` is the one number to move. Props and body
variants are not read here yet; `CompanionFigure.Build` is where a per-school
prop (a staff, a hood) would be attached once `props.glb` exists.

## Verification

Balance deltas against HEAD unchanged on `StrategicView.cs` and
`WorldAtlas3D.cs`; both new files balance. Em-dash gates clean tree-wide.
Every new symbol has a definition and a caller. Externals checked:
`CrewStations.AutoAssign` / `BestStationFor`, `ExpeditionAnchors.Crew`,
`CouncilQueries.IsImprisoned` / `IsOnMission`, `ImprisonedEnvoy.PrisonX/Y`,
`SupplyCacheSystem.IsOverseer` / `HostName`, `SchoolColors.GetBorderColor`,
`CardSchool`, `UITheme` colours, `WorldAtlas3D.AddMarker(Node3D,int,int)` /
`MarkerPos` / `FlyToTile`, `ResourceLoader.Exists` / `Load<PackedScene>`,
`MeshInstance3D.GetActiveMaterial` / `SetSurfaceOverrideMaterial`.

**In-engine confirm owed, after the build:** (1) open Muster on a fresh
cycle: crew listed with stations, bench at the campus. (2) Take the field
with two, post one as a garrison, send an envoy: four headings, each person
under exactly one. (3) Zoom to the castle: crew figures ring it in their
school colours; zoom to a party: its members; a detachment: its members at
the pole. (4) Injure someone (debug) and confirm the darker figure. (5) Drop
the rig at `Assets/Units/base_humanoid.glb` and reload: the log prints
"Shared rig found" and the figures are the rig, tinted.
