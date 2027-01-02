using Godot;
using System.Collections.Generic;
using Fog = OverworldHex.FogState;

// ExpeditionWindow3D.Atmosphere.cs
// Presentation only. WeatherAtTile resolves overlapping fronts and the fog model
// decides which cells may contribute. Rebuilding never advances a front.
public partial class ExpeditionWindow3D
{
    public Vector2 WeatherOrigin;
    public bool InspectPinned;
    private bool ReducedMotion => SettingsManager.Instance?.ReduceFieldMotion == true;
    private bool QuietEffects => SettingsManager.Instance?.LimitFieldEffects == true;
    private Node3D _atmosphere, _boundaries;
    private bool _lastQuiet;
    private readonly Dictionary<Vector2I, double> _reveals = new();
    private readonly List<(Node3D node, Vector2I tile)> _magicDetails = new();
    private readonly Shader _washShader = new() { Code = WashCode };
    private readonly Shader _driftShader = new() { Code = DriftCode };

    // World-space noise keeps cloud contours continuous across tile boundaries.
    private const string WashCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform int kind;
        uniform float speed;
        uniform float elapsed = 0.;
        varying vec2 ground;
        float hash21(vec2 p) {
            vec3 q = fract(p.xyx * vec3(.1031,.103,.0973));
            q += dot(q, q.yzx + 33.33);
            return fract((q.x + q.y) * q.z);
        }
        float cloud(vec2 p) {
            vec2 i = floor(p), f = smoothstep(vec2(0.),vec2(1.),fract(p));
            return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),
                       mix(hash21(i+vec2(0,1)),hash21(i+vec2(1)),f.x),f.y);
        }
        void vertex() { ground = VERTEX.xz; }
        void fragment() {
            vec2 p = ground - UV2 * TIME * speed;
            float n = cloud(p*.39)*.62 + cloud(p*.94)*.26 + cloud(p*2.4)*.12;
            float density = smoothstep(.16,.84,n);
            vec3 tint = vec3(.055,.115,.175);
            float opacity = .13 + density*.24;
            if (kind == 2) { tint = vec3(.68,.74,.76); opacity = .07 + density*.39; }
            if (kind == 3) { tint = vec3(.36,.49,.44); opacity = .05 + .16*cloud(p*vec2(.3,2.)); }
            if (kind == 4) { tint = vec3(.013,.026,.072); opacity = .24 + density*.43; }
            if (kind == 5) { tint = vec3(.64,.79,.94); opacity = .19 + density*.33; }
            if (kind == 6) { tint = vec3(.23,.145,.113); opacity = .14 + density*.28; }
            if (kind == 7) { tint = vec3(.27,.056,.42); opacity = .09 + density*.30; }
            if (kind == 8) {
                tint = vec3(.75,.61,.38);
                float age = UV2.x + elapsed;
                opacity = .84 * smoothstep(age*2.-.23,age*2.+.17, UV.x*.65 + n*.35);
            }
            ALBEDO = tint;
            ALPHA = opacity * smoothstep(.02,.87,UV.y + (n-.5)*.28);
        }
        """;

    // Each droplet has a stable phase. Project the world wind into the view
    // before elongating the brush so orbiting the camera keeps the wind aligned.
    private const string DriftCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform int kind;
        varying float fade;
        varying float phase;
        void vertex() {
            float seed = COLOR.r;
            bool rain = kind == 1 || kind == 4;
            bool mist = kind == 2;
            bool gale = kind == 3;
            bool snow = kind == 5;
            float rate = rain ? 2.3 : (mist ? .14 : (gale ? 1.03 : .48));
            float t = fract(TIME * rate * (.75 + COLOR.g*.45) + seed);
            phase = seed;
            fade = smoothstep(.0,.18,t)*(1.-smoothstep(.67,1.,t));
            float fall = rain ? 1.75 : (gale || mist ? .04 : (kind == 7 ? -1.1 : 1.65));
            vec3 air = vec3(UV2.x,0.,UV2.y);
            vec3 drift = air * (gale ? 2.45 : (snow ? 1.65 : .72)) - vec3(0.,fall,0.);
            VERTEX += drift*(t-.5) + vec3(0.,abs(fall)*.5+.13,0.);
            if (!rain) VERTEX.y += sin(t*5.+seed*24.)*(gale ? .20 : .08);
            vec2 axis = (VIEW_MATRIX * vec4(drift,0.)).xy;
            axis = mist ? vec2(1.,0.) : normalize(axis+vec2(.001));
            vec2 size = rain ? vec2(.024,.36) : vec2(.064,.086);
            if (gale) size = vec2(.046,1.45);
            if (snow) size = vec2(.044,.21);
            if (mist) size = vec2(.82,3.1);
            if (kind == 7) size = vec2(.052,.074);
            vec2 brush = (UV-.5)*size*(.70+COLOR.b*.68);
            vec2 delta = vec2(-axis.y,axis.x)*brush.x + axis*brush.y;
            VERTEX += (INV_VIEW_MATRIX * vec4(delta,0.,0.)).xyz;
        }
        void fragment() {
            vec2 q = UV*2.-1.;
            if (kind == 3) q.x += .54*sin(q.y*3.+phase*8.);
            float mask = 1.-smoothstep(.08,1.,dot(q,q));
            vec3 hue = vec3(.58,.78,.96);
            float strength = .73;
            if (kind == 2) { hue = vec3(.80,.85,.85); strength = .27; }
            if (kind == 3) { hue = vec3(.77,.87,.76); strength = .48; }
            if (kind == 5) hue = vec3(.93,.98,1.);
            if (kind == 6) hue = mix(vec3(.12,.094,.08),vec3(.90,.74,.56),phase);
            if (kind == 7) hue = vec3(.82,.45,1.);
            ALBEDO = hue;
            ALPHA = mask * strength * fade;
        }
        """;

    private void RecordReveals(ExpeditionFogModel next, bool reset)
    {
        if (reset || _fog == null || QuietEffects)
        {
            _reveals.Clear();
            return;
        }
        double now = Time.GetTicksMsec() / 1000.0;
        foreach (Vector2I tile in _windowTiles)
        {
            if (next.FogAt(tile) == Fog.Revealed && _fog.FogAt(tile) != Fog.Revealed)
                _reveals[tile] = now;
        }
    }

    private Vector2 FrontWind(Vector2I tile, WeatherType type)
    {
        Vector2 point = HexCoord.OffsetRenderPosition(tile.X, tile.Y, 1f) - WeatherOrigin;
        foreach (var front in WeatherSystem.Fronts)
        {
            if (type == front.Type && point.DistanceTo(front.Center) <= front.Radius && !front.Velocity.IsZeroApprox())
                return new Vector2(front.Velocity.X * ColSpacing, front.Velocity.Y * RowSpacing).Normalized();
        }
        return Vector2.Right;
    }

    // Each patch crosses the managed/native boundary once, including the
    // coincident vertices expanded by the particle shader.
    private sealed class InkBatch
    {
        private readonly List<Vector3> _points = new();
        private readonly List<Vector2> _coords = new(), _winds = new();
        private readonly List<Color> _colors = new();
        private Vector2 _uv, _wind;
        private Color _color;
        private bool _textured, _colored;

        public void SurfaceSetColor(Color color)
        {
            _colored = true;
            _color = color;
        }

        public void SurfaceSetUV(Vector2 uv)
        {
            _textured = true;
            _uv = uv;
        }

        public void SurfaceSetUV2(Vector2 wind) => _wind = wind;

        public void SurfaceAddVertex(Vector3 point)
        {
            _points.Add(point);
            if (_colored) _colors.Add(_color);
            if (!_textured) return;
            _coords.Add(_uv);
            _winds.Add(_wind);
        }

        public void Clear()
        {
            _points.Clear();
            _coords.Clear();
            _winds.Clear();
            _colors.Clear();
            _colored = _textured = false;
        }

        public ArrayMesh Build()
        {
            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            Pack(arrays, Mesh.ArrayType.Vertex, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_points));
            if (_colored) Pack(arrays, Mesh.ArrayType.Color, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_colors));
            if (_textured)
            {
                Pack(arrays, Mesh.ArrayType.TexUV, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_coords));
                Pack(arrays, Mesh.ArrayType.TexUV2, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_winds));
            }
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }

    private readonly Stack<InkBatch> _inkPool = new();
    private readonly Dictionary<Vector2, float> _weatherHeights = new();

    private float WeatherHeight(Vector2I c, Vector3 p)
    {
        var key = new Vector2(p.X, p.Z);
        if (_weatherHeights.TryGetValue(key, out float height)) return height;
        height = Mathf.Max(WaterSurfaceY, SampleGround(c, p));
        _weatherHeights.Add(key, height);
        return height;
    }

    private InkBatch BeginInk() => _inkPool.TryPop(out InkBatch batch) ? batch : new InkBatch();

    private MeshInstance3D FinishInk(Node3D parent, string name, InkBatch mesh, Material material)
    {
        var node = new MeshInstance3D
        {
            Name = name, Mesh = mesh.Build(), MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4f,
        };
        mesh.Clear();
        _inkPool.Push(mesh);
        parent.AddChild(node);
        return node;
    }

    private void PaintFront(int kind, List<Vector2I> cells)
    {
        var wash = BeginInk();
        InkBatch drift = QuietEffects || kind == 8 ? null : BeginInk();
        var members = new HashSet<Vector2I>(cells);
        System.Span<Vector2I> neighbors = stackalloc Vector2I[6];
        foreach (Vector2I c in cells)
        {
            Vector3 center = TileOrigin(c.X, c.Y);
            Vector2 wind = FrontWind(c, (WeatherType)kind);
            if (kind == 8)
            {
                // Shader time and OS uptime have different origins. The material
                // receives the elapsed reveal time through its local tween below.
                wind = new Vector2((float)(Time.GetTicksMsec() / 1000.0 - _reveals[c]), 0);
            }
            wash.SurfaceSetUV2(wind);
            // A shared corner blends all three participating cells. The extra
            // midpoints keep the wash on the same slope as the painted land.
            Vector3 Ground(Vector3 p)
            {
                p.Y = WeatherHeight(c, p) + .055f;
                return p;
            }
            void Vertex(Vector3 p, float radial, float weight)
            {
                wash.SurfaceSetUV(new Vector2(radial, weight));
                wash.SurfaceAddVertex(p);
            }
            var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
            for (int i = 0; i < neighbors.Length; i++)
            {
                var (dq, dr) = HexCoord.AxialDirections[i];
                var (x, y) = HexCoord.AxialToOffset(q + dq, r + dr);
                neighbors[i] = new Vector2I(x, y);
            }
            Vector3 top = Ground(center);
            for (int side = 0; side < 6; side++)
            {
                Vector2I n = neighbors[side];
                Vector3 mid = (TileOrigin(n.X, n.Y) + center) * .5f;
                float edge = members.Contains(n) ? 1f : 0f;
                Vector3 edgeTop = Ground(mid);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2I adjacent = neighbors[(side + sign + 6) % 6];
                    Vector3 corner = (mid * 2 + TileOrigin(adjacent.X, adjacent.Y)) / 3;
                    float cornerWeight = edge * (members.Contains(adjacent) ? 1f : 0f);
                    Vector3 half = Ground(center.Lerp(corner, .5f));
                    Vertex(top, 0, 1);
                    Vertex(edgeTop, .86f, edge);
                    Vertex(half, .5f, Mathf.Lerp(.52f, 1f, cornerWeight));
                    Vertex(half, .5f, Mathf.Lerp(.52f, 1f, cornerWeight));
                    Vertex(edgeTop, .86f, edge);
                    Vertex(Ground(corner), 1, cornerWeight);
                }
            }
            if (drift == null) continue;
            int amount = kind switch { 1 => 10, 4 => 15, 5 => 12, 6 => 6, 2 => 2, _ => 3 };
            for (int i = 0; i < amount; i++)
            {
                uint salt = (uint)(500 + i * 5);
                Vector3 p = center + new Vector3(H01(Hash(c, salt))-.5f, 0, H01(Hash(c, salt+1))-.5f)*1.48f;
                p.Y = WeatherHeight(c, p);
                drift.SurfaceSetColor(Color.Color8((byte)(Hash(c, salt+2) & 255),
                    (byte)(Hash(c, salt+3) & 255), (byte)(Hash(c, salt+4) & 255)));
                drift.SurfaceSetUV2(wind);
                foreach (Vector2 uv in _brushCorners)
                {
                    drift.SurfaceSetUV(uv);
                    drift.SurfaceAddVertex(p);
                }
            }
        }
        var material = new ShaderMaterial { Shader = _washShader };
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("speed", QuietEffects || kind == 8 ? 0f : kind == 3 ? .98f : .36f);
        MeshInstance3D surface = FinishInk(_atmosphere, $"Wash{kind}", wash, material);
        if (kind == 8)
        {
            Tween fade = surface.CreateTween();
            fade.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("elapsed", t)), 0f, .7f, .7);
            fade.TweenCallback(Callable.From(surface.QueueFree));
        }
        if (drift != null)
        {
            var brush = new ShaderMaterial { Shader = _driftShader };
            brush.SetShaderParameter("kind", kind);
            FinishInk(_atmosphere, $"Drift{kind}", drift, brush);
        }
        if (kind >= 7) return;
        var def = WeatherCatalog.Def((WeatherType)kind);
        var label = new Label3D
        {
            Name = $"Front{kind}", Text = def.Name,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 30, PixelSize = .009f, OutlineSize = 12,
            Modulate = UITheme.TextPrimary, OutlineModulate = UITheme.WorldDeep,
            NoDepthTest = true,
        };
        _atmosphere.AddChild(label);
        Vector2 centroid = Vector2.Zero;
        foreach (Vector2I c in cells) centroid += (Vector2)c;
        _weatherLabels.Add((label, cells, centroid / cells.Count));
    }

    private readonly List<(Label3D label, List<Vector2I> cells, Vector2 center)> _weatherLabels = new();

    private void PositionWeatherLabels()
    {
        foreach (var (label, cells, center) in _weatherLabels)
        {
            float best = float.MaxValue;
            Vector2I tile = cells[0];
            foreach (Vector2I c in cells)
            {
                int distance = HexCoord.OffsetDistance(c.X, c.Y, _party.X, _party.Y);
                float score = center.DistanceSquaredTo(c) + (distance < 2 ? 30f : 0f)
                    + (_siteNames.ContainsKey(c) ? 8f : 0f);
                if (score >= best) continue;
                best = score;
                tile = c;
            }
            Vector3 at = TileOrigin(tile.X, tile.Y);
            at.Y = SampleGround(tile, at) + .64f;
            label.Position = at;
        }
    }

    private static readonly Vector2[] _brushCorners =
    {
        Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Zero, Vector2.One, Vector2.Down
    };

    private void RebuildAtmosphere()
    {
        _weatherLabels.Clear();
        _atmosphere?.Hide();
        Retire(_atmosphere);
        _lastQuiet = QuietEffects;
        if (_atmosphere != null) RemoveChild(_atmosphere);
        _atmosphere = new Node3D { Name = "FieldAtmosphere" };
        AddChild(_atmosphere);
        _boundaries = new Node3D { Name = "InspectBoundaries", Visible = false };
        _atmosphere.AddChild(_boundaries);
        var groups = new Dictionary<int, List<Vector2I>>();
        void Collect(int kind, Vector2I c)
        {
            if (!groups.TryGetValue(kind, out var cells))
                groups[kind] = cells = new List<Vector2I>();
            cells.Add(c);
        }
        double now = Time.GetTicksMsec() / 1000.0;
        foreach (Vector2I c in new List<Vector2I>(_reveals.Keys))
            if (now - _reveals[c] > .7 || !InWindow(c) || _fog.FogAt(c) != Fog.Revealed)
                _reveals.Remove(c);
        var lines = new Dictionary<int, InkBatch>();
        foreach (Vector2I c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;
            var tile = _world.GetTile(c.X, c.Y);
            WeatherType weather = WeatherAtTile?.Invoke(c) ?? WeatherType.Clear;
            if (weather != WeatherType.Clear) Collect((int)weather, c);
            bool seep = SeepTile?.Invoke(c) == true;
            if (seep && !tile.IsWater) Collect(7, c);
            if (!QuietEffects && _reveals.ContainsKey(c)) Collect(8, c);
            int mark = FieldMark?.Invoke(c) ?? 0;
            foreach (Vector2I n in HexNeighbours(c))
            {
                if (!InWindow(n) || _fog.FogAt(n) != Fog.Revealed) continue;
                Vector3 a = TileOrigin(c.X, c.Y), b = TileOrigin(n.X, n.Y);
                Vector3 axis = (b - a).Normalized();
                Vector3 side = axis.Cross(Vector3.Up);
                void Stroke(int id, float inset, float width, float gap)
                {
                    if (!lines.TryGetValue(id, out var ink)) lines[id] = ink = BeginInk();
                    Vector3 mid = (a + b)*.5f - axis*inset;
                    Vector3 Point(float along, float across)
                    {
                        Vector3 p = mid + side*along + axis*across;
                        p.Y = WeatherHeight(c, p) + .047f;
                        return p;
                    }
                    for (int j = -1; j <= 1; j++)
                    {
                        float left = j*.31f - .15f + gap, right = j*.31f + .15f - gap;
                        Vector3 l = Point(left, -width), r = Point(right, width);
                        ink.SurfaceAddVertex(l);
                        ink.SurfaceAddVertex(Point(left, width));
                        ink.SurfaceAddVertex(r);
                        ink.SurfaceAddVertex(l);
                        ink.SurfaceAddVertex(r);
                        ink.SurfaceAddVertex(Point(right, -width));
                    }
                }
                if (weather != WeatherType.Clear && WeatherAtTile(n) != weather) Stroke(0, .09f, .022f, .02f);
                if (seep && SeepTile?.Invoke(n) != true) Stroke(1, .155f, .034f, 0);
                if ((mark == 1 || mark == 2) && FieldMark(n) is not (1 or 2)) Stroke(2, .05f, .032f, .035f);
                if (mark == 3 && _world.ProvinceIndexAt(c.X,c.Y) != _world.ProvinceIndexAt(n.X,n.Y)
                    && !tile.IsWater && !_world.GetTile(n.X,n.Y).IsWater)
                {
                    var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
                    var (u, v) = HexCoord.OffsetToAxial(n.X, n.Y);
                    int bit = 1 << OverworldMovementCost.EdgeDirection(new Vector2I(q,r), new Vector2I(u,v));
                    if (((tile.RoadEdges | tile.RiverEdges) & bit) == 0) Stroke(3, 0, .016f, .05f);
                }
            }
        }
        foreach (var (kind, cells) in groups)
        {
            if (kind >= 7)
            {
                PaintFront(kind, cells);
                continue;
            }
            // Disjoint patches of the same weather need separate labels.
            var unseen = new HashSet<Vector2I>(cells);
            foreach (Vector2I first in cells)
            {
                if (!unseen.Remove(first)) continue;
                var patch = new List<Vector2I> { first };
                for (int i = 0; i < patch.Count; i++)
                {
                    foreach (Vector2I n in HexNeighbours(patch[i]))
                        if (unseen.Remove(n)) patch.Add(n);
                }
                PaintFront(kind, patch);
            }
        }
        PositionWeatherLabels();
        foreach (var (id, mesh) in lines)
        {
            Color tint = id switch { 0 => UITheme.TextPrimary, 1 => UITheme.Violet,
                2 => UITheme.Danger, _ => UITheme.WorldDeep };
            FinishInk(id < 2 ? _boundaries : _atmosphere, $"Boundary{id}", mesh, new StandardMaterial3D
            {
                AlbedoColor = tint with { A = id == 3 ? .62f : .87f },
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            });
        }
    }
}
