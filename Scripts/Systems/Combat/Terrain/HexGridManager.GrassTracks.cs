using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.GrassTracks.cs
//
// Purpose:        Stamp visible feet, their fading trails and the forms that
//                 stand on imbued tiles into one world-space texture shared
//                 by all grass chunks.
// Layer:          System
// Collaborators:  Unit.cs, HexTile.cs, HexGridManager.PainterlyGrass.cs, painterly_grass.gdshader
// See:            docs/meadow_grass_v1.md
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Grass Interaction")]

    /// <summary>World radius of the grass pushed aside by a unit. Set to zero to disable.</summary>
    [Export(PropertyHint.Range, "0,2,0.05")] public float GrassTrackRadius = 1.25f;

    /// <summary>Seconds for a track to return to the wind after a unit passes.</summary>
    [Export(PropertyHint.Range, "0.1,3,0.05")] public float GrassRecoveryTime = 0.95f;

    // An element's form fills its tile and is lower than the meadow, so the grass has to
    // give way a little past the tile's edge or the blades in front still cover it.
    private const float FormRadiusInHexes = 1.45f;

    private const int MaxTrackPixels = 512;
    private readonly record struct Track(Vector2 From, Vector2 To, double Time);
    [NotSaved] private readonly List<Track> _tracks = new();
    [NotSaved] private Dictionary<ulong, Vector2> _feet = new();
    [NotSaved] private Dictionary<ulong, Vector2> _lastFeet = new();
    [NotSaved] private double _trackTime;
    [NotSaved] private Vector2 _trackCorner;
    [NotSaved] private float _pixelsPerUnit;
    [NotSaved] private int _trackSize;
    [NotSaved] private byte[] _trackPixels;
    [NotSaved] private byte[] _formPixels;     // the forms alone, which every change of the tracks starts from
    [NotSaved] private bool _formsChanged;
    private Image _trackImage;
    private ImageTexture _trackTexture;
    private ShaderMaterial _trackMaterial;

    private void InitGrassTracks(ShaderMaterial material)
    {
        material.SetShaderParameter("use_tracks", false);
        if (GrassTrackRadius <= 0f || Tiles.Count == 0)
            return;

        // GridBounds is recomputed after scatter. Measure playable centres here
        // so an off-centre board or a wide vista never costs footprint resolution.
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (TileData tile in Tiles.Values)
        {
            if (tile.TileView == null)
                continue;
            Vector3 p = tile.TileView.GlobalPosition;
            var xz = new Vector2(p.X, p.Z);
            min = min.Min(xz);
            max = max.Max(xz);
        }
        if (min.X > max.X)
            return;
        float extent = Mathf.Max(max.X - min.X, max.Y - min.Y) + 2f * (HexRadius + GrassTrackRadius);
        _trackCorner = (min + max - Vector2.One * extent) * 0.5f;
        _trackSize = Mathf.Clamp(Mathf.CeilToInt(extent * 8f), 32, MaxTrackPixels);
        _pixelsPerUnit = _trackSize / extent;
        _trackPixels = new byte[_trackSize * _trackSize * 4];
        _formPixels = new byte[_trackPixels.Length];
        _formsChanged = true;
        _trackImage = Image.CreateFromData(_trackSize, _trackSize, false, Image.Format.Rgba8, _trackPixels);
        _trackTexture = ImageTexture.CreateFromImage(_trackImage);
        _trackMaterial = material;
        material.SetShaderParameter("track_corner", _trackCorner);
        material.SetShaderParameter("track_extent", extent);
        material.SetShaderParameter("track_field", _trackTexture);
        material.SetShaderParameter("use_tracks", true);
    }

    private void ClearGrassTracks()
    {
        if (_trackMaterial != null && IsInstanceValid(_trackMaterial)
            && _trackMaterial.GetShaderParameter("track_field").AsGodotObject() == _trackTexture)
        {
            _trackMaterial.SetShaderParameter("use_tracks", false);
            _trackMaterial.SetShaderParameter("track_field", default);
        }
        _trackMaterial = null;
        _trackImage?.Dispose();
        _trackImage = null;
        _trackTexture?.Dispose();
        _trackTexture = null;
        _trackPixels = null;
        _formPixels = null;
        _tracks.Clear();
        _feet.Clear();
        _lastFeet.Clear();
        _trackTime = 0;
    }

    /// <summary>Call when an element or a reaction appears on a tile or leaves it.</summary>
    internal void PartGrassAroundForms() => _formsChanged = true;

    private void StampForms()
    {
        _formsChanged = false;
        System.Array.Clear(_trackPixels);
        foreach (TileData tile in Tiles.Values)
        {
            if (tile.TileView?.HasForm != true)
                continue;
            Vector3 p = tile.TileView.GlobalPosition;
            var xz = new Vector2(p.X, p.Z);
            StampTrack(xz, xz, 1f, HexRadius * FormRadiusInHexes);
        }
        System.Array.Copy(_trackPixels, _formPixels, _trackPixels.Length);
    }

    public override void _Process(double delta)
    {
        if (_trackTexture == null)
            return;

        _trackTime += delta;
        bool dirty = _tracks.Count > 0 || _formsChanged;
        float lifetime = Mathf.Max(GrassRecoveryTime, 0.01f);
        int expired = 0;
        while (expired < _tracks.Count && _trackTime - _tracks[expired].Time >= lifetime)
            expired++;
        _tracks.RemoveRange(0, expired);

        // CombatPresenter animates the body after rules resolution. Sample the
        // actual position, sweeping between frames so fast steps leave no gaps.
        (_lastFeet, _feet) = (_feet, _lastFeet);
        _feet.Clear();
        foreach (Node node in GetTree().GetNodesInGroup("units"))
        {
            if (node is not Unit unit || unit.IsMapObject || unit.IsQueuedForDeletion()
                || !unit.IsVisibleInTree() || unit.GetViewport() != GetViewport())
                continue;
            ulong id = unit.GetInstanceId();
            Vector3 pos = unit.GlobalPosition;
            var foot = new Vector2(pos.X, pos.Z);
            _feet[id] = foot;
            if (!_lastFeet.TryGetValue(id, out Vector2 from))
            {
                dirty = true;
                continue;
            }
            if (from == foot)
                continue;

            dirty = true;
            // A neighbouring hex is sqrt(3) radii away. A full snap is a
            // placement or teleport and must never draw a path across the board.
            if (from.DistanceSquaredTo(foot) < 2.56f * HexRadius * HexRadius)
                _tracks.Add(new Track(from, foot, _trackTime));
        }
        if (!dirty && _feet.Count == _lastFeet.Count)
            return;

        if (_formsChanged)
            StampForms();
        else
            System.Array.Copy(_formPixels, _trackPixels, _trackPixels.Length);
        foreach (Track track in _tracks)
        {
            float age = (float)(_trackTime - track.Time) / lifetime;
            StampTrack(track.From, track.To, 1f - Mathf.SmoothStep(0.08f, 1f, age), GrassTrackRadius);
        }
        foreach (Vector2 pos in _feet.Values)
            StampTrack(pos, pos, 1f, GrassTrackRadius);

        _trackImage.SetData(_trackSize, _trackSize, false, Image.Format.Rgba8, _trackPixels);
        _trackTexture.Update(_trackImage);
    }

    private void StampTrack(Vector2 from, Vector2 to, float strength, float worldRadius)
    {
        float radius = worldRadius * _pixelsPerUnit;
        Vector2 start = (from - _trackCorner) * _pixelsPerUnit;
        Vector2 end = (to - _trackCorner) * _pixelsPerUnit;
        Vector2 step = end - start;
        Vector2 forward = step.Normalized();
        float invLengthSq = 1f / Mathf.Max(step.LengthSquared(), 0.00001f);
        int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(start.X, end.X) - radius));
        int top = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(start.Y, end.Y) - radius));
        int right = Mathf.Min(_trackSize, Mathf.CeilToInt(Mathf.Max(start.X, end.X) + radius));
        int bottom = Mathf.Min(_trackSize, Mathf.CeilToInt(Mathf.Max(start.Y, end.Y) + radius));

        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) - start;
                offset -= step * Mathf.Clamp(offset.Dot(step) * invLengthSq, 0f, 1f);
                float d = offset.Length();
                if (d >= radius)
                    continue;
                int i = (y * _trackSize + x) * 4;
                int press = Mathf.RoundToInt(255f * strength * (1f - Mathf.SmoothStep(0.27f, 1f, d / radius)));
                if (press == 0 || press < _trackPixels[i + 2])
                    continue;

                // Premultiply the direction by pressure so empty texels are
                // exactly zero and bilinear filtering cannot pull to one side.
                Vector2 push = (offset / Mathf.Max(d, 0.2f * radius) + forward * 0.62f).LimitLength();
                _trackPixels[i] = (byte)Mathf.RoundToInt((push.X + 1f) * 0.5f * press);
                _trackPixels[i + 1] = (byte)Mathf.RoundToInt((push.Y + 1f) * 0.5f * press);
                _trackPixels[i + 2] = (byte)press;
            }
        }
    }
}
