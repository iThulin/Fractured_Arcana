using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.PropSettle.cs
//
// Purpose:        Keeps grass, flowers, rocks and trees on the ground
//                 when the ground moves in the middle of a fight (a
//                 crater, a sinkhole, Raise Terrain, ground_rises).
//                 The scatters are placed once, in GenerateMap, at the
//                 height the surface had then. This moves the ones near
//                 a changed tile by exactly as much as the surface under
//                 them moved, so sink depths and offsets survive.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.Visuals.cs (RebuildTileAndNeighbors
//                 asks for a settle), PainterlyGrass / Flowers / Rocks /
//                 Canopy partials (own the MultiMesh groups),
//                 GroundSurface.cs through SampleGrassSurfaceY
// Notes:          Works on MultiMesh.Buffer, one read and one write per
//                 field, because a call per instance is slow on dense
//                 grass. The out-of-bounds ground is one mesh and is not
//                 rebuilt, so only props over playable tiles move.
// ============================================================

public partial class HexGridManager
{
    private const int TransformFloats = 12;            // a 3x4 matrix, row by row
    private const int OriginX = 3, OriginY = 7, OriginZ = 11;

    /// <summary>The height and terrain each tile had when the props last sat on it.</summary>
    [NotSaved] private readonly Dictionary<Vector2I, (int Height, TileTerrainType Terrain)> _propGround = new();
    [NotSaved] private bool _propSettleQueued;

    /// <summary>Call once the scatters are placed: the ground they stand on is this one.</summary>
    private void RememberPropGround()
    {
        _propGround.Clear();
        foreach (var kv in Tiles)
            _propGround[kv.Key] = (kv.Value.Height, kv.Value.TerrainType);
    }

    /// <summary>Asks for one settle at the end of the frame, however many tiles change in it.</summary>
    private void QueuePropSettle()
    {
        if (_propSettleQueued || _propGround.Count == 0 || !IsInsideTree())
            return;
        _propSettleQueued = true;
        Callable.From(SettleProps).CallDeferred();
    }

    private void SettleProps()
    {
        _propSettleQueued = false;

        var changed = new List<TileData>();
        var near = new HashSet<Vector2I>();   // the blended surface moves one tile further out
        bool obstacleMoved = false;
        foreach (var kv in _propGround)
        {
            if (!Tiles.TryGetValue(kv.Key, out var tile)
                || (tile.Height, tile.TerrainType) == kv.Value)
                continue;
            changed.Add(tile);
            obstacleMoved |= !string.IsNullOrEmpty(tile.ObstacleKind);
            near.Add(kv.Key);
            foreach (var dir in HexDirection.All)
                near.Add(kv.Key + dir);
        }
        if (changed.Count == 0)
            return;

        foreach (Node child in (PropParent ?? this).GetChildren())
            if (child is MultiMeshInstance3D { Multimesh: not null } field
                && (field.IsInGroup(PainterlyGrassGroup) || field.IsInGroup(FlowerPropGroup)
                    || field.IsInGroup(RockPropGroup) || field.IsInGroup(CanopyPropGroup)))
                SettleField(field.Multimesh, changed, near);

        if (obstacleMoved)
            RefreshObstacleVisuals();
        RememberPropGround();
    }

    /// <summary>Moves the instances of one field that stand on or beside a changed tile.</summary>
    private void SettleField(MultiMesh field, List<TileData> changed, HashSet<Vector2I> near)
    {
        float[] buffer = field.Buffer;
        if (buffer.Length == 0 || field.InstanceCount == 0)
            return;   // the headless renderer keeps no buffer
        int stride = buffer.Length / field.InstanceCount;
        if (stride < TransformFloats)
            return;

        Vector3 origin = GlobalPosition;
        var moved = new List<(int At, TileData Tile, float Before)>();
        for (int at = 0; at + TransformFloats <= buffer.Length; at += stride)
        {
            var axial = NearestAxial(new Vector2(buffer[at + OriginX] - origin.X, buffer[at + OriginZ] - origin.Z));
            if (near.Contains(axial) && Tiles.TryGetValue(axial, out var tile))
                moved.Add((at, tile, 0f));
        }
        if (moved.Count == 0)
            return;

        // Read the old surface by putting the old ground back for a moment. Nothing is
        // drawn or scored in between.
        SwapPropGround(changed);
        for (int i = 0; i < moved.Count; i++)
        {
            var m = moved[i];
            moved[i] = (m.At, m.Tile, SampleGrassSurfaceY(m.Tile, buffer[m.At + OriginX], buffer[m.At + OriginZ]));
        }
        SwapPropGround(changed);

        float low = 0f, high = 0f;
        foreach (var (at, tile, before) in moved)
        {
            float shift = SampleGrassSurfaceY(tile, buffer[at + OriginX], buffer[at + OriginZ]) - before;
            buffer[at + OriginY] += shift;
            low = Mathf.Min(low, shift);
            high = Mathf.Max(high, shift);
        }

        field.Buffer = buffer;
        Aabb box = field.CustomAabb;
        box.Position += new Vector3(0f, low, 0f);
        box.Size += new Vector3(0f, high - low, 0f);
        field.CustomAabb = box;
    }

    /// <summary>Trades the remembered ground with the current one. Calling it twice restores both.</summary>
    private void SwapPropGround(List<TileData> changed)
    {
        foreach (var tile in changed)
        {
            var remembered = _propGround[tile.Axial];
            _propGround[tile.Axial] = (tile.Height, tile.TerrainType);
            tile.Height = remembered.Height;
            tile.TerrainType = remembered.Terrain;
        }
    }
}
