using Godot;
using System.Collections.Generic;

// ============================================================
// MovementZoneRenderer.Objective.cs  (partial)
//
// Purpose:        Persistent OBJECTIVE-ZONE overlay: the "hold this
//                 ground" indicator for hold_zone fights (O4, city
//                 siege gate defense). Same XCOM border-wall visual
//                 grammar as the movement/threat zones, but on its OWN
//                 mesh + material so ShowPlayerZone/Clear churn from
//                 selection changes never erases it. Gold, solid (no
//                 dash animation, since it is a fact, not a preview), and
//                 NoDepthTest so it stays readable behind the
//                 gatehouse shell.
// Layer:          Combat / rendering
// Collaborators:  CombatManager.Objectives (caller),
//                 MovementZoneRenderer.cs (geometry helpers:
//                 AxialToWorld2D, HexCorner, EdgeForDir, HexDirs)
// ============================================================

public partial class MovementZoneRenderer : Node3D
{
    /// <summary>Objective-zone border colour. Gold, deliberately outside the
    /// blue/red movement/threat vocabulary.</summary>
    [Export] public Color ObjectiveColor = new Color(1.00f, 0.78f, 0.22f, 0.85f);

    /// <summary>Objective wall height, between the player lip (0.1) and the
    /// threat walls (0.6): present, not looming.</summary>
    [Export] public float ObjectiveWallHeight = 0.28f;

    private TileBorder _objectiveBorder;

    /// <summary>Draws the persistent border around the objective tiles.
    /// Static geometry, built once per call; safe to re-call. Creates its
    /// node lazily (this is invoked mid-combat, well after _Ready).</summary>
    public void ShowObjectiveZone(HashSet<Vector2I> tiles, HexGridManager grid)
    {
        if (tiles == null || tiles.Count == 0 || grid == null)
            return;

        _grid = grid;
        _canopyObjective.Clear();
        _canopyObjective.UnionWith(tiles);

        _objectiveBorder ??= new TileBorder(this, "ObjectiveZoneMesh");
        _objectiveBorder.Draw(tiles, ObjectiveColor, 0.10f, ObjectiveWallHeight);
    }

    /// <summary>Removes the objective overlay (combat teardown / next fight).</summary>
    public void ClearObjectiveZone()
    {
        _canopyObjective.Clear();
        _objectiveBorder?.Clear();
    }
}
