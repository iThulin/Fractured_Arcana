using Godot;

// ============================================================
// BoardOverlay.cs
//
// Purpose:        A flat coloured drawing laid over the board: the aim
//                 arcs, the facing arrows and the guard tethers are one
//                 each. It is seen through scenery, casts no shadow, and
//                 is redrawn only when what it shows has changed and
//                 nothing is being dragged.
// Layer:          Combat (presentation)
// Collaborators:  CombatManager.AimLines.cs, .Facing.cs, .Protection.cs
//                 (each builds one in _Ready and refreshes it per frame)
// ============================================================

public partial class BoardOverlay : MeshInstance3D
{
    private readonly ImmediateMesh _mesh = new();
    private string _signature;

    public BoardOverlay()
    {
    }

    public BoardOverlay(string name)
    {
        Name = name;
        Mesh = _mesh;
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RenderPriority = 1,
        };
        TopLevel = true;
        CastShadow = ShadowCastingSetting.Off;
        Visible = false;
    }

    /// <summary>False while a card or anything else is being dragged: the scene is left alone
    /// for the whole drag (the drag hang of 2026-10-02), and the signature catches up after.</summary>
    public bool MayRedraw() => !DragPayloadManager.IsDragging && !GetViewport().GuiIsDragging();

    /// <summary>Starts a redraw and returns true when <paramref name="signature"/> differs from
    /// what is drawn. An empty signature means there is nothing to show: the overlay hides.
    /// After true, add the triangles and call <see cref="End"/>.</summary>
    public bool Begin(string signature)
    {
        if (signature == _signature)
        {
            return false;
        }
        _signature = signature;
        _mesh.ClearSurfaces();
        Visible = signature.Length > 0;
        if (Visible)
        {
            _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        }
        return Visible;
    }

    public void End() => _mesh.SurfaceEnd();

    public void Triangle(Vector3 p0, Vector3 p1, Vector3 p2, Color color)
    {
        Vertex(p0, color);
        Vertex(p1, color);
        Vertex(p2, color);
    }

    /// <summary>A four-sided piece running from edge a to edge b, fading between their colours.</summary>
    public void Quad(Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0, Color ca, Color cb)
    {
        Vertex(a0, ca);
        Vertex(a1, ca);
        Vertex(b1, cb);
        Vertex(a0, ca);
        Vertex(b1, cb);
        Vertex(b0, cb);
    }

    private void Vertex(Vector3 at, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(at);
    }
}
