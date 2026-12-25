using Godot;
using System.Collections.Generic;

// ============================================================
// GrassLodController.cs
//
// Purpose:        Decides, per grass chunk, how many tufts are sent to the
//                 GPU and which mesh tier they use, from the camera distance.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.PainterlyGrass.cs (creates this node per
//                 spawn and registers every chunk; the node is in the
//                 painterly_grass group, so ClearPainterlyGrass frees it),
//                 painterly_grass.gdshader (shrinks each tuft away by the
//                 same density curve), GrassMeshLod.cs (the mesh tiers)
// See:            docs/grass_rendering_v2.md
//
// HOW THE TWO HALVES FIT TOGETHER
//
// Every chunk's tufts are stored in random order, and each carries its rank in
// that order (0..1). The shader keeps a tuft while the density at its distance is
// above its rank, shrinking it smoothly over the last RankBand. This node works
// out the density at the chunk's NEAREST point and draws only that prefix of the
// buffer. The tufts it leaves out are ones the shader has already shrunk to
// nothing, so changing the count is never visible.
//
// The curve's settings live on the grass material and are read from there, so
// there is one place to tune them.
// ============================================================

/// <summary>Sets the tuft count and mesh tier of each grass chunk by camera distance.</summary>
public partial class GrassLodController : Node
{
    /// <summary>Must match RANK_BAND in painterly_grass.gdshader.</summary>
    private const float RankBand = 0.15f;

    // How far a chunk must move past a tier boundary before it swaps back.
    private const float TierMargin = 1f;

    // The camera is checked every frame. Settings are re-read this often, so the live
    // tuner works with the camera still.
    private const double SettingsInterval = 0.5;

    /// <summary>Distance up to which chunks use the mesh as modelled.</summary>
    public float NearMeshDistance = 10f;

    /// <summary>Distance up to which chunks use the two-triangle leaves. Beyond it, one triangle.</summary>
    public float MidMeshDistance = 22f;

    /// <summary>The grass material, read for the density curve.</summary>
    public ShaderMaterial Material;

    private sealed class Chunk
    {
        public MultiMeshInstance3D Node;
        public MultiMesh Tufts;
        public Mesh[] Tiers;
        public Aabb Bounds;
        public int Total;
        public int Drawn = -1;
        public int Tier = -1;
    }

    private readonly List<Chunk> _chunks = new();
    private double _sinceSettings = SettingsInterval;
    private Vector3 _lastPosition;
    private float _lastLens;

    private bool _thins = true;
    private float _thinStart, _thinFraction, _fadeStart, _fadeEnd;

    /// <summary>Registers one chunk. <paramref name="bounds"/> is in world space.</summary>
    public void Register(MultiMeshInstance3D node, Mesh[] tiers, Aabb bounds) => _chunks.Add(new Chunk
    {
        Node = node,
        Tufts = node.Multimesh,
        Tiers = tiers,
        Bounds = bounds,
        Total = node.Multimesh.InstanceCount
    });

    public override void _Process(double delta)
    {
        Camera3D cam = GetViewport()?.GetCamera3D();
        if (cam == null)
            return;

        Vector3 position = cam.GlobalPosition;
        // The distances are tuned for a 75 degree lens, like the shader's.
        float lens = CameraController.LensDistanceScale(cam);

        _sinceSettings += delta;
        bool reread = _sinceSettings >= SettingsInterval;
        if (!reread && lens == _lastLens && position.DistanceSquaredTo(_lastPosition) < 0.0001f)
            return;

        if (reread)
        {
            _sinceSettings = 0.0;
            ReadSettings();
        }
        _lastPosition = position;
        _lastLens = lens;

        foreach (Chunk c in _chunks)
            Apply(c, position.DistanceTo(position.Clamp(c.Bounds.Position, c.Bounds.End)) / lens);
    }

    private void Apply(Chunk c, float distance)
    {
        int drawn = Mathf.Min(c.Total, Mathf.CeilToInt(c.Total * Density(distance) * (1f + RankBand)));
        if (drawn != c.Drawn)
        {
            c.Node.Visible = drawn > 0;
            c.Tufts.VisibleInstanceCount = drawn;
            c.Drawn = drawn;
        }

        int tier = TierAt(distance);
        // Hold the current tier until the chunk is clearly past the boundary.
        if (c.Tier >= 0 && tier != c.Tier && TierAt(distance + (tier > c.Tier ? -TierMargin : TierMargin)) == c.Tier)
            tier = c.Tier;
        if (drawn > 0 && tier != c.Tier)
        {
            c.Tufts.Mesh = c.Tiers[tier];
            c.Tier = tier;
        }
    }

    private int TierAt(float distance) => distance <= NearMeshDistance ? 0 : distance <= MidMeshDistance ? 1 : 2;

    /// <summary>Share of tufts standing at a distance. Must match grass_density() in the shader.</summary>
    private float Density(float d)
    {
        if (!_thins)
            return 1f;
        float thin = Mathf.Lerp(1f, _thinFraction, Mathf.Clamp((d - _thinStart) / Mathf.Max(_fadeStart - _thinStart, 0.001f), 0f, 1f));
        return thin * (1f - Mathf.Clamp((d - _fadeStart) / Mathf.Max(_fadeEnd - _fadeStart, 0.001f), 0f, 1f));
    }

    private void ReadSettings()
    {
        _thins = Read("use_distance_fade", true).AsBool();
        _thinStart = Read("thin_start", 9f).AsSingle();
        _thinFraction = Read("thin_fraction", 0.5f).AsSingle();
        _fadeStart = Read("fade_start", 18f).AsSingle();
        _fadeEnd = Read("fade_end", 40f).AsSingle();
    }

    /// <summary>A material reports nothing for a setting left at the shader's default.</summary>
    private Variant Read(string name, Variant shaderDefault)
    {
        Variant v = Material?.GetShaderParameter(name) ?? default;
        return v.VariantType == Variant.Type.Nil ? shaderDefault : v;
    }
}
