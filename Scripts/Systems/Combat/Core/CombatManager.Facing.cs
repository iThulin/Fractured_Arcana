// ============================================================
// CombatManager.Facing.cs
// Stage 0D of docs/enemy_combat_integration_v1.md (2026-12-14).
//
// Direction-locked attacks and the arrow that shows them.
//
// A channelled blast also draws the arrow, toward its aim point: which
// way, not which tile, and not how far.
//
// Direction-locked today:
//   - a charger's strike (the charge tag);
//   - the brute's swing and its body-check (melee_target_highest_hp);
//   - the gust shove (the shove key).
// Each still aims at a locked tile underneath, exactly as before.
// What this stage adds:
//
//   The arrow. A direction-locked intent draws an arrow on the ground
//   from the enemy toward its locked tile. It shows at normal vision,
//   with the kind glyph, without a reveal. It says which way, not
//   which tile.
//
//   The front arc (the brute only). A brute's swing or body-check
//   covers the three tiles to its front. Once the brute stands beside
//   its locked tile, a mark that stepped off that tile but still
//   stands in one of the two tiles either side of it is struck there.
//   A mark that left the arc, or that the brute could not close on,
//   is missed. The blow follows only its own mark, never someone else
//   who happens to stand in the arc.
//
// A charger's lane (phase 3) and the brute's sweep (phase 4) replace
// the locked tile underneath; this file is where they will read the
// facing from.
//
// In every fight (ruled 2026-12-15).
//
// Layer:          System (combat AI) and its board marks
// Collaborators:  CombatManager.Commitment.cs (CommitPlan),
//                 CombatManager.EnemyIntents.cs (ExecuteMeleeIntent,
//                 ExecuteShoveIntent), CombatManager.cs (_Ready and
//                 _Process hooks), UITheme (intent colours)
// ============================================================

using Godot;
using System.Text;

public partial class CombatManager
{
    private static readonly Vector2I[] FacingDirs =
    {
        new Vector2I(1, 0),
        new Vector2I(1, -1),
        new Vector2I(0, -1),
        new Vector2I(-1, 0),
        new Vector2I(-1, 1),
        new Vector2I(0, 1)
    };

    private MeshInstance3D _facingArrows;
    private ImmediateMesh _facingMesh;
    [NotSaved] private string _facingSignature;

    private const float FacingLift = 0.14f;
    private const float FacingStart = 0.42f;      // along the way to the next tile's centre
    private const float FacingNeck = 0.78f;
    private const float FacingTip = 1.02f;
    private const float FacingShaftHalf = 0.07f;  // in tile-centre distances
    private const float FacingHeadHalf = 0.20f;
    private const float FacingSideScale = 0.7f;   // the two side arrows of a revealed front arc

    // ── Planning ─────────────────────────────────────────────────────────────

    /// <summary>The hex direction that points most nearly from one tile to another.
    /// Zero when the two are the same tile.</summary>
    private Vector2I FacingToward(Vector2I from, Vector2I to)
    {
        if (grid == null || from == to)
            return Vector2I.Zero;
        Vector3 want = grid.AxialToWorld(to) - grid.AxialToWorld(from);
        Vector3 origin = grid.AxialToWorld(Vector2I.Zero);
        Vector2I best = FacingDirs[0];
        float bestDot = float.MinValue;
        foreach (var dir in FacingDirs)
        {
            float dot = want.Dot(grid.AxialToWorld(dir) - origin);
            if (dot > bestDot)
            {
                bestDot = dot;
                best = dir;
            }
        }
        return best;
    }

    /// <summary>Marks a plan direction-locked when it is a charger's strike, a brute's
    /// swing or body-check, or a gust. True when it did, so CommitPlan stops there.</summary>
    private bool CommitFacing(Unit enemy, EnemyIntent intent)
    {
        if (enemy?.CurrentTile == null || intent?.TargetTile == null)
            return false;
        if (intent.Commitment == IntentCommitment.Direction && intent.LockedDirection.HasValue)
            return true;   // its planner already committed it (a lancer's charge)

        bool brute = CycleKeyFor(enemy) == "melee_target_highest_hp";
        bool strike = intent.Kind == IntentKind.Attack && (brute || enemy.HasBehaviorTag("charge"));
        bool shove = intent.Kind == IntentKind.Shove;
        if (!strike && !shove)
            return false;

        var facing = FacingToward(enemy.CurrentTile.Axial, intent.TargetTile.Value);
        if (facing == Vector2I.Zero)
            return false;

        intent.Commitment = IntentCommitment.Direction;
        intent.LockedDirection = facing;
        intent.FrontArc = brute && (strike || intent.ShoveTiles == 1 || intent.Brute == BruteAct.BodyCheck);
        return true;
    }

    // ── Execution ────────────────────────────────────────────────────────────

    /// <summary>The front arc. Call once the attacker has closed in. Returns the tile the
    /// blow lands on: the locked tile, or the mark's tile when the mark stepped off the
    /// locked tile but still stands in the two tiles either side of it, beside the
    /// attacker. When the blow follows, the intent's tile moves with it.</summary>
    private Vector2I FrontArcTile(Unit enemy, EnemyIntent intent, Vector2I tile)
    {
        if (intent == null || !intent.FrontArc || enemy?.CurrentTile == null)
            return tile;
        if (enemy.AttackTiming != IntentTiming.Normal)
            return tile;   // a blow moved in time lands on its locked tile

        var here = enemy.CurrentTile.Axial;
        if (grid.Distance(here, tile) != 1)
            return tile;   // it never reached its front

        var mark = intent.TargetUnit;
        if (!IsValidActor(mark) || mark.CurrentTile == null || mark.HasStatus("untargetable"))
            return tile;

        var now = mark.CurrentTile.Axial;
        if (now == tile)
            return tile;
        if (grid.Distance(here, now) != 1 || grid.Distance(tile, now) != 1)
            return tile;   // out of the arc

        string msg = $"{enemy.Name}'s blow follows {mark.Name} across its front.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);

        intent.TargetTile = now;
        intent.ThreatTiles.Remove(tile);
        if (!intent.ThreatTiles.Contains(now))
            intent.ThreatTiles.Add(now);
        return now;
    }

    // ── The arrow ────────────────────────────────────────────────────────────

    /// <summary>Builds the arrow node. Called once from _Ready, beside EnsureAimLines.</summary>
    private void EnsureFacingArrows()
    {
        if (_facingArrows != null && IsInstanceValid(_facingArrows))
            return;
        _facingMesh = new ImmediateMesh();
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RenderPriority = 1,
        };
        _facingArrows = new MeshInstance3D
        {
            Name = "IntentFacingArrows",
            Mesh = _facingMesh,
            MaterialOverride = mat,
            TopLevel = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(_facingArrows);
    }

    /// <summary>Per frame: redraw the arrows when a direction-locked intent, its enemy's
    /// tile or its visibility changed.</summary>
    private void RefreshFacingArrows()
    {
        if (grid == null || enemyUnits == null || _facingArrows == null || !IsInstanceValid(_facingArrows))
            return;
        if (DragPayloadManager.IsDragging || GetViewport().GuiIsDragging())
            return;   // never touch the scene mid-drag; the signature catches up after

        var sig = new StringBuilder();
        foreach (var enemy in enemyUnits)
        {
            if (!FacingShown(enemy, out var facing))
                continue;
            var intent = enemy.CurrentIntent;
            sig.Append(enemy.GetInstanceId()).Append(':').Append(enemy.CurrentTile.Axial).Append('>')
               .Append(facing).Append((int)intent.Kind)
               .Append(intent.Revealed && intent.FrontArc ? 'A' : 'a')
               .Append((int)intent.Lance).Append((int)intent.Brute).Append(';');
        }

        string s = sig.ToString();
        if (s == _facingSignature)
            return;
        _facingSignature = s;

        _facingMesh.ClearSurfaces();
        if (s.Length == 0)
        {
            _facingArrows.Visible = false;
            return;
        }

        _facingArrows.Visible = true;
        _facingMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var enemy in enemyUnits)
        {
            if (!FacingShown(enemy, out var facing))
                continue;
            var intent = enemy.CurrentIntent;
            // Shape and colour by kind of threat (the plan's table): a displacement is yellow
            // chevrons, a charge an amber arrow, artillery's aim an orange arrow, any other
            // blast its channel colour, a committed strike red.
            bool displaces = intent.Kind == IntentKind.Shove || intent.Brute == BruteAct.Groundbreaker;
            bool charges = intent.Lance == LanceBeat.Charge
                           || (intent.Kind == IntentKind.Attack && enemy.HasBehaviorTag("charge"));
            bool blasts = intent.Kind == IntentKind.Channel || intent.Kind == IntentKind.Release;
            Color color = displaces ? UITheme.ThreatDisplace
                : charges ? UITheme.ThreatCharge
                : blasts ? (UsesBombardment(enemy) ? UITheme.ThreatArtillery
                            : intent.Kind == IntentKind.Channel ? UITheme.IntentChannel : UITheme.IntentRelease)
                : UITheme.IntentAttack;
            color.A = 0.92f;
            if (displaces)
                AddFacingChevrons(enemy.CurrentTile.Axial, facing, color, 1f);
            else
                AddFacingArrow(enemy.CurrentTile.Axial, facing, color, 1f);

            // Read in full, a brute's blow shows all three tiles of its front.
            if (intent.Revealed && intent.FrontArc)
            {
                int i = System.Array.IndexOf(FacingDirs, facing);
                Color side = color;
                side.A = 0.55f;
                AddFacingArrow(enemy.CurrentTile.Axial, FacingDirs[(i + 1) % 6], side, FacingSideScale);
                AddFacingArrow(enemy.CurrentTile.Axial, FacingDirs[(i + 5) % 6], side, FacingSideScale);
            }
        }
        _facingMesh.SurfaceEnd();
    }

    /// <summary>Whether this enemy draws an arrow now, and which way. The way is read
    /// from where the enemy stands to its locked tile, so an enemy that was moved
    /// still points at what it will strike.</summary>
    private bool FacingShown(Unit enemy, out Vector2I facing)
    {
        facing = Vector2I.Zero;
        if (!IsValidActor(enemy) || enemy.CurrentTile == null)
            return false;
        var intent = enemy.CurrentIntent;
        if (intent == null || intent.HasTwoPredictions(enemy))
            return false;
        // A channelled blast is not direction-locked, but it shows which way it is aimed:
        // the broad warning everyone gets for a blast they have not read.
        Vector2I? aim = intent.TargetTile;
        bool blast = (intent.Kind == IntentKind.Channel || intent.Kind == IntentKind.Release)
                     && !IsRitualist(enemy) && !IsWarpChanneler(enemy);
        if (blast)
            aim = enemy.ChannelTile ?? intent.TargetTile;
        else if (intent.Commitment != IntentCommitment.Direction)
            return false;
        if (aim == null)
            return false;
        if (enemy.AttackTiming == IntentTiming.Spent)
            return false;
        if (!ShowIntentKindByDefault && !intent.Revealed)
            return false;
        if (grid.GetTileView(enemy.CurrentTile.Axial) == null)
            return false;

        facing = FacingToward(enemy.CurrentTile.Axial, aim.Value);
        if (facing == Vector2I.Zero)
            facing = intent.LockedDirection ?? Vector2I.Zero;
        return facing != Vector2I.Zero;
    }

    /// <summary>One flat arrow on the ground: a shaft and a head, from the enemy's tile
    /// toward the next tile in <paramref name="dir"/>.</summary>
    private void AddFacingArrow(Vector2I at, Vector2I dir, Color color, float scale)
    {
        var view = grid.GetTileView(at);
        if (view == null)
            return;
        Vector3 step = grid.AxialToWorld(at + dir) - grid.AxialToWorld(at);
        float length = step.Length();
        if (length < 0.01f)
            return;

        Vector3 origin = view.GlobalPosition + new Vector3(0f, FacingLift, 0f);
        Vector3 side = new Vector3(-step.Z, 0f, step.X);   // same length as step, at a right angle

        float tip = FacingStart + (FacingTip - FacingStart) * scale;
        float neck = FacingStart + (FacingNeck - FacingStart) * scale;
        Vector3 a = origin + step * FacingStart;
        Vector3 b = origin + step * neck;
        Vector3 c = origin + step * tip;
        Vector3 shaft = side * (FacingShaftHalf * scale);
        Vector3 head = side * (FacingHeadHalf * scale);

        FacingTri(a - shaft, a + shaft, b + shaft, color);
        FacingTri(a - shaft, b + shaft, b - shaft, color);
        FacingTri(b - head, b + head, c, color);
    }

    /// <summary>Two flat chevrons on the ground, one behind the other, pointing from the enemy's
    /// tile toward the next tile in <paramref name="dir"/>: the mark for a shove.</summary>
    private void AddFacingChevrons(Vector2I at, Vector2I dir, Color color, float scale)
    {
        var view = grid.GetTileView(at);
        if (view == null)
            return;
        Vector3 step = grid.AxialToWorld(at + dir) - grid.AxialToWorld(at);
        if (step.Length() < 0.01f)
            return;
        Vector3 origin = view.GlobalPosition + new Vector3(0f, FacingLift, 0f);
        Vector3 side = new Vector3(-step.Z, 0f, step.X);
        Vector3 wing = side * (FacingHeadHalf * scale);
        float depth = 0.18f * scale;    // how far back the wings sweep
        float thick = 0.09f * scale;    // the chevron's thickness along the way
        for (int n = 0; n < 2; n++)
        {
            float tip = FacingStart + (0.30f + 0.30f * n) * scale;
            Vector3 front = origin + step * tip;
            Vector3 inner = origin + step * (tip - thick);
            Vector3 backL = origin + step * (tip - depth) - wing;
            Vector3 backR = origin + step * (tip - depth) + wing;
            Vector3 backLi = origin + step * (tip - depth - thick) - wing;
            Vector3 backRi = origin + step * (tip - depth - thick) + wing;
            FacingTri(front, backL, backLi, color);
            FacingTri(front, backLi, inner, color);
            FacingTri(front, inner, backRi, color);
            FacingTri(front, backRi, backR, color);
        }
    }

    private void FacingTri(Vector3 p0, Vector3 p1, Vector3 p2, Color color)
    {
        _facingMesh.SurfaceSetColor(color); _facingMesh.SurfaceAddVertex(p0);
        _facingMesh.SurfaceSetColor(color); _facingMesh.SurfaceAddVertex(p1);
        _facingMesh.SurfaceSetColor(color); _facingMesh.SurfaceAddVertex(p2);
    }
}
