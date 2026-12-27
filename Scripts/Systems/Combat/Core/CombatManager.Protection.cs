// ============================================================
// CombatManager.Protection.cs
// Phase 2 of docs/enemy_combat_integration_v1.md (2026-12-15):
// the Defender keeps a ward alive.
//
// Who: every unit with the bulwark tag (the Defender, the Shieldsworn,
// the faction wardens). It binds once to a ward and keeps it until the
// ward dies; after that it fights as an ordinary armoured soldier
// (the 2026-07-29 ruling, unchanged).
//
// The ward is chosen by role, not by distance:
//   1. artillery and channelling casters
//   2. ground casters, the gust, the warp channeler
//   3. anything else that fights at range
// A defender prefers a ward no other defender has taken. With nobody
// of those kinds on its side it takes no ward and engages. It no
// longer wards a melee unit: it could never keep up with one.
//
// Each activation, a defender with a living ward does one of three
// things (PlanWardDefender):
//   Shield Bash  a player unit stands beside the ward and beside the
//                defender: 2 damage on a collision and a 1-tile shove,
//                through the same resolver as a body-check.
//   Interpose    it is not beside its ward: it walks to the tile beside
//                the ward that is nearest the party.
//   Brace        it is beside its ward: +3 armour until its next
//                activation, and it takes the first direct,
//                single-target attack aimed at the ward this round.
//
// Interception (Unit.ApplyDamage): only a bolt, an arc or a melee blow.
// An area, ground, damage over time or anything untyped goes through to
// the ward. Once per brace. The defender must be alive, able to act and
// still beside the ward, so a shove that parts them breaks the guard.
// The blow the defender takes is untyped, so it cannot be passed on
// again.
//
// The player sees it: a line on the ground from a braced defender to
// its ward, in blue (UITheme.ThreatProtect), with no reveal needed, and the
// defender's intent tooltip names the ward.
//
// Layer:          System (combat AI and resolution) and its board mark
// Collaborators:  CombatManager.EnemyIntents.cs (PlanDefender,
//                 ExecuteGuardIntent, GetBulwarkWard, RunEnemyTurn),
//                 Unit (InterceptedBy, InterceptReady, GuardingName,
//                 ApplyDamage), CombatManager.cs (_Ready, _Process)
// ============================================================

using Godot;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

public partial class CombatManager
{
    private const int WardBraceArmor = 3;
    private const int ShieldBashDamage = 2;

    private MeshInstance3D _guardTethers;
    private ImmediateMesh _guardMesh;
    [NotSaved] private string _guardSignature;

    private const float GuardTetherLift = 0.18f;
    private const float GuardTetherHalfWidth = 0.05f;

    // ── Choosing the ward ────────────────────────────────────────────────────

    /// <summary>1 artillery, 2 other casters, 3 other ranged, 0 not a ward.</summary>
    private static int WardRank(Unit ally)
    {
        string key = CycleKeyFor(ally);
        if (key == "ranged_charge" || UsesBombardment(ally))
            return 1;
        if (key == "shove" || key == "warp_channeler" || (ally.IntentCycle?.Contains("imbue") ?? false))
            return 2;
        if (ally.AttackRange > 1)
            return 3;
        return 0;
    }

    /// <summary>The ward a defender binds to at its first plan, or null for none.</summary>
    private Unit PickWardByRole(Unit defender)
    {
        if (defender?.CurrentTile == null)
            return null;

        Unit best = null;
        int bestRank = int.MaxValue;
        int bestDist = int.MaxValue;
        foreach (var ally in SideOf(defender))
        {
            if (ally == null || ally == defender || !IsInstanceValid(ally) || !ally.Stats.IsAlive
                || ally.CurrentTile == null || ally.TeamId != defender.TeamId
                || ally.IsStructure || ally.IsMapObject || ally.HasBehaviorTag("bulwark"))
                continue;
            int rank = WardRank(ally);
            if (defender.FieldProfile == "engineer_shop_frame" &&
                ally.FieldProfile is "engineer_grand_turret" or "engineer_bench_turret")
                rank = -12;
            if (rank == 0)
                continue;
            if (_bulwarkWards.ContainsValue(ally))
                rank += 10;   // already has a defender: spread out first
            int dist = grid.Distance(defender.CurrentTile.Axial, ally.CurrentTile.Axial);
            if (rank < bestRank || (rank == bestRank && dist < bestDist))
            {
                best = ally;
                bestRank = rank;
                bestDist = dist;
            }
        }
        return best;
    }

    // ── Planning ─────────────────────────────────────────────────────────────

    /// <summary>A bound defender's plan: bash, interpose or brace. Null when the unit has no
    /// living ward, so PlanDefender carries on as before.</summary>
    private EnemyIntent PlanWardDefender(Unit enemy)
    {
        if (enemy?.CurrentTile == null || !enemy.HasBehaviorTag("bulwark"))
            return null;
        var ward = GetBulwarkWard(enemy);
        if (ward?.CurrentTile == null)
        {
            enemy.GuardingName = "";
            SetPlanNote(enemy, "no_ward");
            return null;
        }
        enemy.GuardingName = ward.Name;

        var here = enemy.CurrentTile.Axial;
        var wardTile = ward.CurrentTile.Axial;

        // Shield Bash: someone stands beside the ward, within the defender's reach.
        foreach (var coord in grid.GetNeighbors(wardTile))
        {
            if (enemy.FieldProfile == "wenna_proctor" && enemy.FieldCooldown > 0)
                break;
            var threat = grid.GetTile(coord)?.Occupant;
            if (threat == null || !IsInstanceValid(threat) || !threat.Stats.IsAlive
                || !FoesOf(enemy).Contains(threat) || threat.IsStructure || threat.HasStatus("untargetable"))
                continue;
            if (grid.Distance(here, coord) != 1)
                continue;

            var threatTiles = new List<Vector2I> { coord };
            var dir = ForcedMove.StepAwayFrom(grid, here, coord);
            var landing = grid.GetTile(coord + dir);
            if (landing != null && landing.CanEnter(threat))
                threatTiles.Add(landing.Axial);
            SetPlanNote(enemy, $"bash ward={ward.DefinitionId} ward_dist={grid.Distance(here, wardTile)}");
            return new EnemyIntent
            {
                Kind = IntentKind.Shove,
                TargetUnit = threat,
                TargetTile = coord,
                ThreatTiles = threatTiles,
                Value = ShieldBashDamage,
                BaseValue = ShieldBashDamage,
                ShoveTiles = 1,
                ShoveCollision = ShieldBashDamage,
            };
        }

        SetPlanNote(enemy, $"guard ward={ward.DefinitionId} ward_dist={grid.Distance(here, wardTile)}");

        // Interpose when it is away from its ward, brace when it is beside it. Both are a
        // Guard intent: ExecuteGuardIntent hands it to TryExecuteWardGuard.
        return new EnemyIntent
        {
            Kind = IntentKind.Guard,
            TargetUnit = enemy,
            Value = WardBraceArmor,
            BaseValue = WardBraceArmor
        };
    }

    // ── Execution ────────────────────────────────────────────────────────────

    /// <summary>From ExecuteGuardIntent: a bound defender interposes, then braces if it ends
    /// beside its ward. False when the unit has no living ward.</summary>
    private async Task<bool> TryExecuteWardGuard(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy) || enemy.CurrentTile == null || !enemy.HasBehaviorTag("bulwark"))
            return false;
        var ward = GetBulwarkWard(enemy);
        if (ward?.CurrentTile == null)
            return false;

        var wardTile = ward.CurrentTile.Axial;
        if (grid.Distance(enemy.CurrentTile.Axial, wardTile) > 1 && MayMove(enemy, out _))
        {
            var dest = InterposeTile(enemy, ward);
            if (!dest.HasValue)
                NoteEnemyAction("no_free_tile_beside_ward");
            if (dest.HasValue)
            {
                await MoveTowardTile(enemy, dest.Value, quiet: true);
                if (!IsValidActor(enemy))
                    return true;
                combatUI?.AppendActionLog($"{enemy.Name} moves to shield {ward.Name}.");
            }
        }

        if (!IsValidActor(ward) || ward.CurrentTile == null
            || grid.Distance(enemy.CurrentTile.Axial, ward.CurrentTile.Axial) > 1)
        {
            NoteEnemyAction(IsValidActor(ward) && ward.CurrentTile != null
                ? $"not_beside_ward dist={grid.Distance(enemy.CurrentTile.Axial, ward.CurrentTile.Axial)}"
                : "ward_gone");
            return true;   // not there yet: no brace this turn
        }

        enemy.Stats.Armor += WardBraceArmor;
        enemy.BraceArmor += WardBraceArmor;   // comes down when its next turn starts
        enemy.InterceptReady = enemy.FieldProfile != "engineer_shop_frame";
        NoteEnemyAction("braced");
        if (enemy.InterceptReady)
            ward.InterceptedBy = enemy;
        enemy.RefreshHealthBar();
        string msg = $"{enemy.Name} braces beside {ward.Name} (+{WardBraceArmor} armor).";
        if (enemy.InterceptReady)
            msg += $" It will take the first direct attack aimed at {ward.Name}.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
        await ToSignal(GetTree().CreateTimer(0.25f), "timeout");
        return true;
    }

    /// <summary>The free tile beside the ward that is nearest the party, then nearest the
    /// defender. Null when every tile beside the ward is taken.</summary>
    private Vector2I? InterposeTile(Unit enemy, Unit ward)
    {
        Vector2I? best = null;
        int bestScore = int.MaxValue;
        foreach (var coord in grid.GetNeighbors(ward.CurrentTile.Axial))
        {
            var tile = grid.GetTile(coord);
            if (tile == null || !tile.CanEnter(enemy))
                continue;
            int toParty = int.MaxValue;
            foreach (var player in FoesOf(enemy))
            {
                if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive
                    || player.CurrentTile == null || player.IsStructure)
                    continue;
                int d = grid.Distance(coord, player.CurrentTile.Axial);
                if (d < toParty)
                    toParty = d;
            }
            if (toParty == int.MaxValue)
                toParty = 0;
            int score = toParty * 100 + grid.Distance(enemy.CurrentTile.Axial, coord);
            if (score < bestScore)
            {
                bestScore = score;
                best = coord;
            }
        }
        return best;
    }

    /// <summary>From the top of RunEnemyTurn and RunRisenPhase: last round's braces come down. Each defender
    /// sets its own again when it acts.</summary>
    private void ClearWardGuards(List<Unit> side)
    {
        foreach (var unit in side)
        {
            if (unit == null || !IsInstanceValid(unit))
                continue;
            unit.InterceptedBy = null;
            if (!unit.InterceptReady && unit.BraceArmor <= 0)
                continue;
            unit.InterceptReady = false;
            if (unit.BraceArmor > 0)
            {
                unit.Stats.Armor = System.Math.Max(0, unit.Stats.Armor - unit.BraceArmor);
                unit.BraceArmor = 0;
                unit.RefreshHealthBar();
            }
        }
    }

    // ── The tether ───────────────────────────────────────────────────────────

    /// <summary>Builds the tether node. Called once from _Ready.</summary>
    private void EnsureGuardTethers()
    {
        if (_guardTethers != null && IsInstanceValid(_guardTethers))
            return;
        _guardMesh = new ImmediateMesh();
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RenderPriority = 1,
        };
        _guardTethers = new MeshInstance3D
        {
            Name = "GuardTethers",
            Mesh = _guardMesh,
            MaterialOverride = mat,
            TopLevel = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(_guardTethers);
    }

    /// <summary>Per frame: a line from each braced defender to the ward it will take a blow
    /// for. Redrawn only when a pair, a tile or a spent guard changed.</summary>
    private void RefreshGuardTethers()
    {
        if (grid == null || enemyUnits == null || _guardTethers == null || !IsInstanceValid(_guardTethers))
            return;
        if (DragPayloadManager.IsDragging || GetViewport().GuiIsDragging())
            return;

        var pairs = new List<(Vector3 from, Vector3 to)>();
        var sig = new StringBuilder();
        foreach (var ward in enemyUnits)
        {
            if (!IsValidActor(ward) || ward.CurrentTile == null)
                continue;
            var guard = ward.InterceptedBy;
            if (guard == null || !IsValidActor(guard) || guard.CurrentTile == null || !guard.InterceptReady)
                continue;
            if (grid.Distance(guard.CurrentTile.Axial, ward.CurrentTile.Axial) > 1)
                continue;   // parted: the guard is broken
            var a = grid.GetTileView(guard.CurrentTile.Axial);
            var b = grid.GetTileView(ward.CurrentTile.Axial);
            if (a == null || b == null)
                continue;
            pairs.Add((a.GlobalPosition + new Vector3(0f, GuardTetherLift, 0f),
                       b.GlobalPosition + new Vector3(0f, GuardTetherLift, 0f)));
            sig.Append(guard.CurrentTile.Axial).Append('>').Append(ward.CurrentTile.Axial).Append(';');
        }

        string s = sig.ToString();
        if (s == _guardSignature)
            return;
        _guardSignature = s;

        _guardMesh.ClearSurfaces();
        if (pairs.Count == 0)
        {
            _guardTethers.Visible = false;
            return;
        }

        _guardTethers.Visible = true;
        Color color = UITheme.ThreatProtect;   // the plan's table: protection is a blue connecting line
        color.A = 0.9f;
        _guardMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var (from, to) in pairs)
        {
            Vector3 along = to - from;
            Vector3 flat = new Vector3(along.X, 0f, along.Z);
            float length = flat.Length();
            if (length < 0.01f)
                continue;
            Vector3 side = new Vector3(-flat.Z, 0f, flat.X) / length * GuardTetherHalfWidth;
            GuardTri(from - side, from + side, to + side, color);
            GuardTri(from - side, to + side, to - side, color);
        }
        _guardMesh.SurfaceEnd();
    }

    private void GuardTri(Vector3 p0, Vector3 p1, Vector3 p2, Color color)
    {
        _guardMesh.SurfaceSetColor(color); _guardMesh.SurfaceAddVertex(p0);
        _guardMesh.SurfaceSetColor(color); _guardMesh.SurfaceAddVertex(p1);
        _guardMesh.SurfaceSetColor(color); _guardMesh.SurfaceAddVertex(p2);
    }
}
