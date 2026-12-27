using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// OverworldHexGrid.cs
//
// Purpose:        Owns the expedition's 2D hex window: one
//                 OverworldHex per loaded tile, axial-coord lookup
//                 and neighbour/distance helpers. Same axial
//                 coordinate convention as HexGridManager (combat
//                 grid). It generates nothing: WorldWindowBuilder
//                 fills Hexes from WorldData.
// Layer:          System
// Collaborators:  OverworldHex.cs (child tiles),
//                 WorldWindowBuilder.cs (fills and streams the tiles),
//                 FogOfWarManager.cs (child)
// See:            README §3, overworld layer
// ============================================================

/// <summary>2D flat-top hex grid for the overworld map. Owns the per-tile <see cref="OverworldHex"/> children and exposes axial-coord helpers.</summary>
public partial class OverworldHexGrid : Node2D
{

    [Export] public float HexSize = 36f;

    // ── Runtime data ────────────────────────────────────────────────────

    public Dictionary<Vector2I, OverworldHex> Hexes { get; private set; } = new();
    public Vector2I EntryCoord { get; private set; }
    public Vector2I ObjectiveCoord { get; private set; }

    // ── Hex spacing (flat-top) ──────────────────────────────────────────
    private float _hexSize;

    // ── Signals ─────────────────────────────────────────────────────────
    [Signal] public delegate void HexClickedEventHandler(Vector2I axial);
    [Signal] public delegate void HexHoveredEventHandler(Vector2I axial);
    [Signal] public delegate void HexUnhoveredEventHandler(Vector2I axial);


    public override void _Ready()
    {
        _hexSize = HexSize;
    }

    // ── Coordinate math (same convention as HexGridManager) ─────────────

    /// <summary>
    /// Convert axial hex coordinate to 2D world position (flat-top layout).
    /// Mirrors HexGridManager.AxialToWorld but returns Vector2 for 2D.
    /// </summary>
    public Vector2 AxialToWorld(Vector2I axial)
    {
        float x = _hexSize * 1.5f * axial.X;
        float y = _hexSize * Mathf.Sqrt(3f) * (axial.Y + axial.X / 2f);
        return new Vector2(x, y);
    }

    /// <summary>
    /// Convert a 2D world position back to the nearest axial coordinate.
    /// Useful for mouse picking if you ever need it.
    /// </summary>
    public Vector2I WorldToAxial(Vector2 world)
    {
        float q = (2f / 3f * world.X) / _hexSize;
        float r = (-1f / 3f * world.X + Mathf.Sqrt(3f) / 3f * world.Y) / _hexSize;
        return AxialRound(q, r);
    }

    private Vector2I AxialRound(float q, float r)
    {
        float s = -q - r;
        int rq = Mathf.RoundToInt(q);
        int rr = Mathf.RoundToInt(r);
        int rs = Mathf.RoundToInt(s);

        float qDiff = Mathf.Abs(rq - q);
        float rDiff = Mathf.Abs(rr - r);
        float sDiff = Mathf.Abs(rs - s);

        if (qDiff > rDiff && qDiff > sDiff)
            rq = -rr - rs;
        else if (rDiff > sDiff)
            rr = -rq - rs;

        return new Vector2I(rq, rr);
    }

    // ── Neighbor / distance helpers ─────────────────────────────────────

    public static readonly Vector2I[] HexDirs =
    {
        new Vector2I(1, 0),
        new Vector2I(1, -1),
        new Vector2I(0, -1),
        new Vector2I(-1, 0),
        new Vector2I(-1, 1),
        new Vector2I(0, 1)
    };

    public List<Vector2I> GetNeighbors(Vector2I axial)
    {
        var result = new List<Vector2I>();
        foreach (var dir in HexDirs)
        {
            var neighbor = axial + dir;
            if (Hexes.ContainsKey(neighbor))
                result.Add(neighbor);
        }
        return result;
    }

    /// <summary>
    /// Hex distance (same formula as HexGridManager.Distance).
    /// </summary>
    public int Distance(Vector2I a, Vector2I b)
    {
        int ax = a.X, az = a.Y, ay = -ax - az;
        int bx = b.X, bz = b.Y, by = -bx - bz;
        return (Math.Abs(ax - bx) + Math.Abs(ay - by) + Math.Abs(az - bz)) / 2;
    }

    /// <summary>
    /// Get all hex coords within a radius of a center coord.
    /// Used for vision, AOE, etc.
    /// </summary>
    public List<Vector2I> GetHexesInRange(Vector2I center, int range)
    {
        var result = new List<Vector2I>();
        foreach (var kvp in Hexes)
        {
            if (Distance(center, kvp.Key) <= range)
                result.Add(kvp.Key);
        }
        return result;
    }

    /// <summary>Re-emit a child hex's click through the grid's own signal.
    /// OverworldHex.HexClicked is wired to this.</summary>
    public void RaiseHexClicked(Vector2I axial)
    {
        EmitSignal(SignalName.HexClicked, axial);
    }

    /// <summary>There is no objective; the entry IS the staging
    /// point (grid-local 0,0). Set both anchors so any code reading EntryCoord /
    /// ObjectiveCoord stays valid (e.g. HUD distance, which we repurpose).</summary>
    public void SetWindowAnchors(Vector2I partyStartLocal)
    {
        EntryCoord = partyStartLocal;
        ObjectiveCoord = partyStartLocal;
    }
}
