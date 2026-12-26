using Godot;
using System.Collections.Generic;

// ============================================================
// CanopyOcclusionManager.cs
//
// Project the things the player needs to see through the crowns.
// A single screen mask covers overlapping layers and any number of
// actors. Rebuild on motion, then let the old edges close gradually.
// See docs/painted_terrain_v1.md.
// ============================================================

public partial class CanopyOcclusionManager : Node3D
{
    [Export] public ShaderMaterial CanopyMaterial;
    [Export] public string OccluderGroup = "units";
    [Export] public NodePath UnitsRoot;
    [Export] public float FeetYOffset = 0.0f;
    [Export(PropertyHint.Range, "1,9,0.1")] public float UnitRadius = 4.8f;
    [Export(PropertyHint.Range, "1,9,0.1")] public float FocusRadius = 4.0f;
    [Export(PropertyHint.Range, "0.01,2,0.01")] public float RecoverySeconds = 0.42f;

    private const int Width = 256;
    private const int Height = 160;
    private readonly byte[] _field = new byte[Width * Height];
    private readonly byte[] _target = new byte[Width * Height];
    private readonly List<Vector4> _spots = new();
    private readonly List<Vector4> _previous = new();
    private readonly HashSet<Vector2I> _marked = new();
    private Image _image;
    private ImageTexture _mask;
    private HexGridManager _grid;
    private bool _closing;

    public override void _Ready()
    {
        // Read the camera and the presenter after they have moved this frame.
        ProcessPriority = 100;
        SetCanopyMaterial(CanopyMaterial);
    }

    public void SetCanopyMaterial(ShaderMaterial material, HexGridManager grid = null)
    {
        if (CanopyMaterial != null)
            CanopyMaterial.SetShaderParameter("opening_mask", default);
        _grid = grid;
        CanopyMaterial = material;
        _previous.Clear();
        _closing = false;
        SetProcess(material != null);
        if (material == null)
            return;

        System.Array.Clear(_field);
        System.Array.Clear(_target);
        _image ??= Image.CreateEmpty(Width, Height, false, Image.Format.R8);
        _image.SetData(Width, Height, false, Image.Format.R8, _field);
        _mask ??= ImageTexture.CreateFromImage(_image);
        _mask.Update(_image);
        material.SetShaderParameter("opening_mask", _mask);
        _Process(0);
    }

    public override void _Process(double delta)
    {
        var viewport = GetViewport();
        var camera = viewport.GetCamera3D();
        if (camera == null || CanopyMaterial == null)
            return;

        _spots.Clear();
        var rect = viewport.GetVisibleRect();
        if (rect.Size.X <= 0 || rect.Size.Y <= 0)
            return;
        var right = camera.GetCameraTransform().Basis.X;
        var scale = new Vector2(Width, Height) / rect.Size;

        void Project(Vector3 point, float radius)
        {
            if (camera.IsPositionBehind(point))
                return;
            var center = camera.UnprojectPosition(point);
            float extent = center.DistanceTo(camera.UnprojectPosition(point + right * radius));
            if (extent < 0.1f || !rect.Grow(extent).HasPoint(center))
                return;
            var p = (center - rect.Position) * scale;
            _spots.Add(new Vector4(p.X, p.Y, extent * scale.X, extent * scale.Y));
        }

        void Add(Node node, float radius, float lift)
        {
            if (node is not Node3D n || n.IsQueuedForDeletion() || !n.IsVisibleInTree()
                || n.GetViewport() != viewport)
                return;
            if (n is Unit u && (!u.Stats.IsAlive || u.IsDeathQueued))
                return;
            Project(n.GlobalPosition + Vector3.Up * lift, radius);
        }

        var root = UnitsRoot == null || UnitsRoot.IsEmpty ? null : GetNodeOrNull(UnitsRoot);
        foreach (var node in root != null ? root.GetChildren() : GetTree().GetNodesInGroup(OccluderGroup))
            Add(node, UnitRadius, FeetYOffset + 0.65f);
        foreach (var node in GetTree().GetNodesInGroup("canopy_focus"))
            Add(node, FocusRadius, 0f);

        if (_grid != null)
        {
            _marked.Clear();
            foreach (var node in GetTree().GetNodesInGroup("canopy_zones"))
                if (node is MovementZoneRenderer zone && zone.IsVisibleInTree())
                    zone.CollectCanopyTiles(_grid, _marked);
            foreach (TileData tile in _grid.Tiles.Values)
                if (tile.TileView != null && tile.TileView.NeedsCanopyOpening)
                    _marked.Add(tile.Axial);
            foreach (var coord in _marked)
                if (_grid.GetTileView(coord) is HexTile tile)
                    Project(tile.GlobalPosition, _grid.HexRadius * 1.82f);
        }

        bool changed = _spots.Count != _previous.Count;
        for (int i = 0; !changed && i < _spots.Count; i++)
            changed = _spots[i] != _previous[i];
        if (!changed && !_closing)
            return;

        if (changed)
        {
            System.Array.Clear(_target);
            foreach (var spot in _spots)
                Stamp(spot);
            _previous.Clear();
            _previous.AddRange(_spots);
        }
        int step = Mathf.Max(1, Mathf.RoundToInt(255f * (float)delta / Mathf.Max(RecoverySeconds, 0.01f)));
        _closing = false;
        for (int i = 0; i < _field.Length; i++)
        {
            int next = Mathf.Max(_target[i], _field[i] - step);
            _closing |= next > _target[i];
            _field[i] = (byte)next;
        }
        _image.SetData(Width, Height, false, Image.Format.R8, _field);
        _mask.Update(_image);
    }

    private void Stamp(Vector4 spot)
    {
        int left = Mathf.Max(0, Mathf.FloorToInt(spot.X - spot.Z));
        int right = Mathf.Min(Width, Mathf.CeilToInt(spot.X + spot.Z));
        int top = Mathf.Max(0, Mathf.FloorToInt(spot.Y - spot.W));
        int bottom = Mathf.Min(Height, Mathf.CeilToInt(spot.Y + spot.W));
        float sx = 1f / spot.Z;
        float sy = 1f / spot.W;
        for (int y = top; y < bottom; y++)
        {
            float dy = (y + 0.5f - spot.Y) * sy;
            for (int x = left; x < right; x++)
            {
                float dx = (x + 0.5f - spot.X) * sx;
                float fade = Mathf.SmoothStep(0.38f, 1f, dx * dx + dy * dy);
                int i = y * Width + x;
                _target[i] = (byte)Mathf.Max(_target[i], Mathf.RoundToInt(255f * (1f - fade)));
            }
        }
    }
}
