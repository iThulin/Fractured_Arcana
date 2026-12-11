# Session log 2026-11-10: the 3D readout fix and castle works C1

Magos committed everything through the spell rewrite as `0c02f47 [feat] Overworld spells
rework`. C1 is applied over it by `Claude outputs/castle_c1/apply_c1.py`. Not compiled on
Claude's side.

## The 3D readout (in `0c02f47`, confirmed working)

The tile and site readout never showed in the 3D view. `MouseIsOverUi` counted the 3D view's
full-screen container as UI, and `PositionTooltip` read the tile from the hidden 2D grid. Fixed
in `ExpeditionManager` (`_hover3D`, `TooltipLayout`). The site card from P2 was invisible in 3D
until then. Display changes wait for the visual pass: `docs/field_visual_pass_notes.md`.

## Castle audit

Ten of the eleven maneuvers already do force and movement. Clockwork Skimmer charts ground.
Missing: a scry, anything against a rival's plan, anything for a siege.

## C1: three castle works every guild has

`CastleManeuvers.IsCastleWork`: a maneuver whose id starts `castle_` needs no spell.

| Work | Essence | Aim | Effect |
|---|---|---|---|
| Scry Province (`castle_scry`) | 2 | province in reach | Runs the site fill and guard posting if no party has been there, then every site in it is found and known. Reports fights, guards, other sites and the ruler's plan. |
| Sow Discord (`castle_discord`) | 4 | province in reach | The realm ruling it holds no plan for the rest of this moon and the next (`KingdomState.HinderedMoons`), and its annexation bids gain nothing at the next moon. Open fronts keep moving. |
| Bombardment (`castle_bombard`) | 5 | front in reach | `CastleManeuverState.BombardedFronts`. The next Seize there swings the bar double, and spends it won or lost. |

Clockwork Skimmer at the castle is unchanged (it still charts ground).

## Known limits

- Sow Discord does not stop a front. Thornwall and Stasis Snare do that.
- A bombardment stays until used. It is not cleared when its front closes.
- `CastleReach.Survey` still finds the places of the castle's province each moon.

## Next (RA4)

P7, the removals. Then R3 and R4.
