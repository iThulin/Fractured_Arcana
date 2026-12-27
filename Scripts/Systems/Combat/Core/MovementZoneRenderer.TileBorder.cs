using Godot;
using System.Collections.Generic;

// ============================================================
// MovementZoneRenderer.TileBorder.cs  (partial)
//
// Purpose:        A low glowing wall around a set of tiles, on its
//                 own mesh and material. The exit zone and the
//                 objective zone each own one, so neither erases the
//                 other and selection churn erases neither.
// Layer:          Combat / rendering
// Collaborators:  MovementZoneRenderer.ExitZone.cs and .Objective.cs
//                 (the two owners), MovementZoneRenderer.cs (geometry
//                 helpers: AxialToWorld2D, HexCorner, EdgeForDir,
//                 HexDirs)
// See:            docs/combat_c5_edge_withdraw_v1.md
// ============================================================

public partial class MovementZoneRenderer : Node3D
{
    private sealed class TileBorder
    {
        private readonly MovementZoneRenderer _owner;
        private readonly ImmediateMesh _mesh = new();
        private readonly StandardMaterial3D _material = new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
            VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };

        /// <summary>Makes the mesh and adds it under the renderer. Safe mid-combat.</summary>
        public TileBorder(MovementZoneRenderer owner, string name, bool castShadow = true)
        {
            _owner = owner;
            var instance = new MeshInstance3D { Mesh = _mesh, Name = name };
            if (!castShadow)
                instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            owner.AddChild(instance);
        }

        /// <summary>Draws the wall around the tiles in place of whatever it drew before. It is
        /// <paramref name="color"/> at the foot and fades to <paramref name="topAlpha"/>.</summary>
        public void Draw(HashSet<Vector2I> tiles, Color color, float topAlpha, float height)
        {
            var top = new Color(color.R, color.G, color.B, topAlpha);
            _mesh.ClearSurfaces();
            _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, _material);

            foreach (var coord in tiles)
            {
                float tileY = 0.02f;
                var td = _owner._grid.GetTile(coord);
                if (td != null)
                    tileY = td.Height * HexTile.HeightStep + 0.02f;

                var center2D = _owner.AxialToWorld2D(coord);
                for (int d = 0; d < 6; d++)
                {
                    if (tiles.Contains(coord + HexDirs[d]))
                        continue;   // interior edge: no border here

                    int edge = EdgeForDir[d];
                    var cA = center2D + _owner.HexCorner(edge);
                    var cB = center2D + _owner.HexCorner((edge + 1) % 6);
                    var a0 = new Vector3(cA.X, tileY, cA.Y);
                    var b0 = new Vector3(cB.X, tileY, cB.Y);
                    var a1 = new Vector3(cA.X, tileY + height, cA.Y);
                    var b1 = new Vector3(cB.X, tileY + height, cB.Y);

                    Vertex(a0, color);
                    Vertex(b0, color);
                    Vertex(a1, top);
                    Vertex(a1, top);
                    Vertex(b0, color);
                    Vertex(b1, top);
                }
            }

            _mesh.SurfaceEnd();
        }

        public void Clear() => _mesh.ClearSurfaces();

        private void Vertex(Vector3 at, Color color)
        {
            _mesh.SurfaceSetColor(color);
            _mesh.SurfaceAddVertex(at);
        }
    }
}
