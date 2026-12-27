using Godot;
using System.Collections.Generic;

// ============================================================
// RoamerToken.cs
//
// Purpose:        A NON-HOSTILE roaming agent (merchant caravan)
//                 on the expedition map. It is the living-map minimum
//                 (discovery_loop_spec Layer E). Wanders one hex
//                 per player step; never hunts, never captures.
//                 When it and the party share a hex, the
//                 ExpeditionManager offers a one-time opportunity
//                 encounter, so the map generates a moment you
//                 didn't author tile-by-tile. Fog-aware like a
//                 patrol, so you glimpse it crossing the distance.
// Layer:          UI / System
// Collaborators:  ExpeditionManager.cs (spawns, ticks, contact),
//                 OverworldHexGrid.cs (coord helpers),
//                 OverworldHex.cs (terrain + fog state)
// Cf.:            PatrolToken.cs (the hostile sibling)
// ============================================================

/// <summary>Non-hostile roaming caravan. Wanders each player step; contact is
/// resolved by ExpeditionManager, not here. Distinct amber diamond visual.</summary>
public partial class RoamerToken : Node2D
{

    public Vector2I CurrentCoord { get; private set; }

    private OverworldHexGrid _grid;
    private Vector2I _prevCoord;
    private RandomNumberGenerator _rng;

    // ── Step 4 (convergence spec): injected queries (see PatrolToken) ────
    public System.Func<Vector2I, WorldTile?> TileQuery;
    public System.Func<Vector2I, OverworldHex.FogState> FogQuery;

    public void Initialize(OverworldHexGrid grid, Vector2I start, int seed)
    {
        _grid = grid;
        CurrentCoord = start;
        _prevCoord = start;
        _rng = new RandomNumberGenerator { Seed = (ulong)seed };
    }

    /// <summary>Wander one hex per player step. Non-hostile, never hunts.</summary>
    public void Tick()
    {
        if (_grid == null) return;
        var next = Wander();
        if (next != CurrentCoord) MoveTo(next);
    }

    public bool IsOnSameHex(Vector2I coord) => CurrentCoord == coord;

    private void MoveTo(Vector2I coord)
    {
        _prevCoord = CurrentCoord;
        CurrentCoord = coord;
    }

    private Vector2I Wander()
    {
        var neighbors = _grid.GetNeighbors(CurrentCoord);
        var candidates = new List<Vector2I>();
        foreach (var n in neighbors)
        {
            if (!IsPassable(n) || n == _prevCoord) continue;
            candidates.Add(n);
        }
        if (candidates.Count == 0)
            foreach (var n in neighbors)
                if (IsPassable(n)) candidates.Add(n);
        if (candidates.Count == 0) return CurrentCoord;
        return candidates[(int)(_rng.Randi() % (uint)candidates.Count)];
    }

    private bool IsPassable(Vector2I coord)
    {
        if (!_grid.Hexes.ContainsKey(coord))
            return false;   // Step 4: explicit loaded gate (simulation LOD)
        if (TileQuery != null)
        {
            var t = TileQuery(coord);
            return t.HasValue && !t.Value.IsWater &&
                   t.Value.Terrain != OverworldHex.TerrainType.Mountain;
        }
        return _grid.Hexes.TryGetValue(coord, out var hex)
               && !hex.IsWater && hex.Terrain != OverworldHex.TerrainType.Mountain;
    }
}
