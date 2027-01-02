using Godot;
using System.Collections.Generic;
using Site = OverworldHex.POIType;

// ============================================================
// ExpeditionMiniatures.cs
//
// Purpose:        Temporary site and traveller silhouettes for the scrying table.
// Layer:          Expedition rendering
// Collaborators:  ExpeditionWindow3D resolves knowledge before requesting a mesh.
// ============================================================

// Bake the pieces once per silhouette. Each copy has one surface and no collision.
internal static partial class ExpeditionMiniatures
{
    private static readonly Dictionary<Site, ArrayMesh> _sites = new();
    private static readonly Color _stone = Hex3DPalette.TerrainColor(OverworldHex.TerrainType.Ruins).Lightened(0.42f);
    private static readonly Color _wood = Hex3DPalette.RoadStroke.Darkened(0.32f);
    private static readonly Color _iron = Hex3DPalette.RiverBank;
    private static readonly Color _cloth = UITheme.TextPrimary;
    private static ArrayMesh _wagon;
    private static ArrayMesh _patrol;
    private static ArrayMesh _barricade;

    private sealed class Model
    {
        private readonly SurfaceTool _surface = new();

        public Model()
        {
            _surface.Begin(Mesh.PrimitiveType.Triangles);
        }

        private static readonly Vector3[] _block = new BoxMesh().GetFaces();
        private static readonly Vector3[] _round = new SphereMesh { RadialSegments = 8, Rings = 4 }.GetFaces();
        private static readonly Dictionary<int, Vector3[]> _roofs = new();

        private void Part(Vector3[] faces, Color tint, Vector3 at, Vector3 size, float tilt)
        {
            var basis = new Basis(Vector3.Back, tilt) * Basis.FromScale(size);
            _surface.SetColor(tint);
            foreach (Vector3 point in faces)
                _surface.AddVertex(at + basis * point);
        }

        public void Block(Color tint, float x, float y, float z, float width, float height, float depth, float tilt = 0f)
        {
            Part(_block, tint, new Vector3(x, y, z), new Vector3(width, height, depth), tilt);
        }

        public void Round(Color tint, Vector3 at, Vector3 size, float tilt = 0f)
        {
            Part(_round, tint, at, size, tilt);
        }

        public void Roof(Color tint, float x, float y, float z, float width, float height, int sides = 4)
        {
            if (!_roofs.TryGetValue(sides, out Vector3[] faces))
            {
                using var roof = new CylinderMesh
                {
                    TopRadius = 0f, BottomRadius = 0.5f, Height = 1f, RadialSegments = sides, Rings = 0,
                };
                _roofs[sides] = faces = roof.GetFaces();
            }
            Part(faces, tint, new Vector3(x, y, z), new Vector3(width, height, width), 0f);
        }

        public void Flag(float x, float top, float z, Color cloth, Color trim)
        {
            Block(_wood, x, top / 2f, z, 0.04f, top, 0.04f);
            // Fold the second panel toward the viewer to keep a profile at side angles.
            Block(trim, x + 0.105f, top - 0.1f, z, 0.22f, 0.22f, 0.045f);
            Block(cloth, x + 0.11f, top - 0.1f, z, 0.18f, 0.16f, 0.055f);
            for (int side = -1; side <= 1; side += 2)
                Block(cloth, x + 0.28f, top - 0.1f + side * 0.075f, z + 0.045f,
                    0.18f, 0.068f, 0.10f, side * 0.23f);
        }

        public ArrayMesh Finish()
        {
            _surface.GenerateNormals();
            ArrayMesh result = _surface.Commit();
            result.SurfaceSetMaterial(0, PainterlyProps.SharedPropMaterial());
            return result;
        }
    }

    public static ArrayMesh SiteMesh(Site kind, Color accent)
    {
        if (_sites.TryGetValue(kind, out ArrayMesh cached)) return cached;
        var model = new Model();
        switch (kind)
        {
            case Site.Combat:
                model.Roof(_wood, -0.15f, 0.21f, -0.09f, 0.69f, 0.45f);
                model.Flag(0.08f, 0.86f, -0.14f, accent, _iron);
                for (int side = -1; side <= 1; side += 2)
                    model.Block(_stone, 0f, 0.30f, 0.22f, 0.085f, 0.87f, 0.085f, side * 0.78f);
                break;
            case Site.Rest:
                model.Round(accent, new Vector3(0f, 0.13f, -0.13f), new Vector3(0.83f, 0.5f, 0.49f));
                model.Block(_iron, 0f, 0.11f, 0.09f, 0.33f, 0.22f, 0.09f);
                model.Round(_wood, new Vector3(0f, 0.035f, 0.33f), new Vector3(0.35f, 0.13f, 0.35f));
                model.Roof(UITheme.Gold, 0f, 0.185f, 0.33f, 0.21f, 0.27f, 6);
                break;
            case Site.Narrative:
                model.Block(_stone, -0.27f, 0.32f, 0f, 0.19f, 0.67f, 0.27f);
                model.Block(_stone, 0.27f, 0.21f, 0f, 0.20f, 0.45f, 0.27f);
                model.Block(_stone, -0.13f, 0.69f, 0f, 0.42f, 0.18f, 0.29f, 0.32f);
                model.Block(_stone, 0.22f, 0.50f, 0f, 0.25f, 0.16f, 0.27f, -0.55f);
                model.Block(accent, 0.13f, 0.065f, 0.27f, 0.21f, 0.12f, 0.13f, -0.22f);
                break;
            case Site.Negotiation:
                model.Roof(accent, 0f, 0.67f, 0f, 1.04f, 0.48f, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    model.Block(_wood, side * 0.39f, 0.53f, 0.08f, 0.055f, 1.08f, 0.055f);
                    model.Block(_cloth, side * 0.46f, 0.84f, 0.10f, 0.15f, 0.39f, 0.07f);
                    model.Round(UITheme.Gold, new Vector3(side * 0.39f, 1.07f, 0.08f), Vector3.One * 0.11f);
                }
                break;
            case Site.Outpost:
                model.Block(_wood, 0f, 0.32f, 0f, 0.35f, 0.68f, 0.35f);
                model.Block(_stone, 0f, 0.65f, 0f, 0.52f, 0.20f, 0.52f);
                model.Roof(accent, 0f, 0.88f, 0f, 0.85f, 0.30f);
                for (int i = -3; i <= 3; i++)
                    if (i != 0) model.Block(_wood, i * 0.115f, 0.14f, 0.32f, 0.085f, 0.31f, 0.09f);
                break;
            case Site.Prison:
                model.Block(_iron, 0f, 0.07f, 0f, 0.84f, 0.15f, 0.68f);
                for (int i = -2; i <= 2; i++)
                    model.Block(_iron, i * 0.14f, 0.36f, 0.14f, 0.065f, 0.61f, 0.12f);
                model.Block(_stone, 0f, 0.69f, 0.14f, 0.84f, 0.15f, 0.32f);
                break;
            case Site.Settlement:
                for (int i = -1; i <= 1; i++)
                {
                    float height = i == 0 ? 0.63f : 0.25f;
                    model.Block(_stone, i * 0.29f, height / 2f, 0f, 0.24f, height, 0.29f);
                    model.Roof(i == 0 ? accent : _wood, i * 0.29f, height + 0.10f, 0f, 0.47f, 0.24f);
                }
                break;
            case Site.Seat:
            case Site.Objective:
                for (int i = 0; i < 3; i++)
                    model.Block(_stone, 0f, 0.10f + i * 0.21f, 0f, 0.91f - i * 0.19f, 0.22f, 0.73f - i * 0.15f);
                for (int i = -1; i <= 1; i++)
                    model.Roof(UITheme.Gold, i * 0.21f, 0.74f, 0f, 0.23f, i == 0 ? 0.59f : 0.31f);
                break;
            case Site.SupplyCache:
                model.Block(_wood, -0.17f, 0.22f, 0f, 0.29f, 0.46f, 0.33f);
                model.Block(_wood, 0.17f, 0.12f, 0f, 0.28f, 0.25f, 0.38f);
                model.Block(accent, 0f, 0.52f, 0f, 0.83f, 0.08f, 0.57f, -0.28f);
                break;
            case Site.Stash:
                model.Block(_wood, 0f, 0.13f, 0f, 0.61f, 0.29f, 0.36f);
                model.Round(_wood, new Vector3(0f, 0.27f, 0f), new Vector3(0.62f, 0.24f, 0.37f));
                model.Block(accent, 0f, 0.20f, 0f, 0.10f, 0.40f, 0.39f);
                break;
            case Site.Shrine:
                for (int side = -1; side <= 1; side += 2)
                    model.Block(_stone, side * 0.29f, 0.33f, 0f, 0.13f, 0.70f, 0.21f, side * 0.16f);
                model.Block(accent, 0f, 0.56f, 0f, 0.22f, 0.22f, 0.22f, Mathf.Pi / 4f);
                break;
            default:
                // One closed seal for every unknown site, including its shadow.
                model.Round(_iron, new Vector3(0f, 0.13f, 0f), new Vector3(0.68f, 0.25f, 0.68f));
                model.Round(_cloth, new Vector3(0f, 0.20f, 0f), new Vector3(0.56f, 0.19f, 0.56f));
                model.Block(_iron, 0f, 0.28f, 0f, 0.22f, 0.06f, 0.22f, Mathf.Pi / 4f);
                break;
        }
        return _sites[kind] = model.Finish();
    }

    public static ArrayMesh Barricade()
    {
        if (_barricade != null) return _barricade;
        var model = new Model();
        for (int i = -2; i <= 2; i++)
        {
            model.Block(_wood, i * 0.18f, 0.15f, 0f, 0.10f, 0.38f, 0.10f);
            model.Roof(_stone, i * 0.18f, 0.40f, 0f, 0.15f, 0.15f);
        }
        model.Block(UITheme.Danger, 0f, 0.24f, 0.06f, 0.92f, 0.12f, 0.07f);
        return _barricade = model.Finish();
    }

    public static ArrayMesh Patrol()
    {
        if (_patrol != null) return _patrol;
        var model = new Model();
        for (int i = -1; i <= 1; i++)
        {
            float z = i == 0 ? -0.19f : 0.09f;
            model.Roof(_iron, i * 0.21f, 0.22f, z, 0.28f, 0.48f, 6);
            model.Round(_stone, new Vector3(i * 0.21f, 0.39f, z), Vector3.One * 0.16f);
        }
        model.Flag(0f, 0.92f, -0.12f, UITheme.Danger, _iron);
        return _patrol = model.Finish();
    }

    public static ArrayMesh Wagon()
    {
        if (_wagon != null) return _wagon;
        var model = new Model();
        model.Block(_wood, 0f, 0.23f, 0f, 0.72f, 0.19f, 0.44f);
        model.Round(_cloth, new Vector3(0f, 0.36f, 0f), new Vector3(0.76f, 0.57f, 0.48f));
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                model.Round(_iron, new Vector3(i * 0.23f, 0.14f, j * 0.23f), new Vector3(0.29f, 0.29f, 0.09f));
        return _wagon = model.Finish();
    }

    public static ArrayMesh Standard(Color accent)
    {
        var model = new Model();
        model.Flag(0.02f, 0.90f, -0.10f, _cloth, _iron);
        model.Block(accent, 0.10f, 0.80f, -0.10f, 0.07f, 0.18f, 0.065f);
        return model.Finish();
    }
}
