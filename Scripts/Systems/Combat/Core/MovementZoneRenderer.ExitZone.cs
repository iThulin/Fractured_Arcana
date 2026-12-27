using Godot;
using System.Collections.Generic;

// ============================================================
// MovementZoneRenderer.ExitZone.cs  (partial)
//
// Purpose:        Persistent EXIT-ZONE overlay: the tiles a unit
//                 stands on to withdraw from the fight (stage C5).
//                 Same border-wall grammar as the objective zone, on
//                 its own mesh and material so selection churn and
//                 the objective overlay never erase it. Green, low
//                 and solid: a fact about the board, not a preview.
// Layer:          Combat / rendering
// Collaborators:  CombatManager.Outcome.cs (caller),
//                 MovementZoneRenderer.cs (geometry helpers:
//                 AxialToWorld2D, HexCorner, EdgeForDir, HexDirs)
// See:            docs/combat_c5_edge_withdraw_v1.md
// ============================================================

public partial class MovementZoneRenderer : Node3D
{
    /// <summary>Exit-zone border colour. Green, outside the blue and red of
    /// movement and threat and the gold of the objective.</summary>
    [Export] public Color ExitColor = new Color(0.45f, 0.92f, 0.62f, 0.80f);

    /// <summary>Exit wall height. Lower than the objective wall (0.28) so an
    /// objective drawn on the same tiles still reads on top.</summary>
    [Export] public float ExitWallHeight = 0.16f;

    private TileBorder _exitBorder;

    /// <summary>Draws the border around the exit tiles. Static geometry, built
    /// once per call. Safe to call again with a different set.</summary>
    public void ShowExitZone(HashSet<Vector2I> tiles, HexGridManager grid)
    {
        if (tiles == null || tiles.Count == 0 || grid == null)
            return;

        _grid = grid;
        _canopyExit.Clear();
        _canopyExit.UnionWith(tiles);

        _exitBorder ??= new TileBorder(this, "ExitZoneMesh", castShadow: false);
        _exitBorder.Draw(tiles, ExitColor, 0.08f, ExitWallHeight);
    }

    /// <summary>Removes the exit overlay (the fight ended, or Withdraw is not offered).</summary>
    public void ClearExitZone()
    {
        _canopyExit.Clear();
        _exitBorder?.Clear();
    }
}
