using Godot;
using System.Collections.Generic;

// ============================================================
// CombatManager.SiegeDoors.cs  (partial)
//
// Purpose:        The gate DOOR: a destructible structure unit
//                 spawned on the siege recipe's gate-gap tiles in
//                 defense fights. No open/close verb exists anywhere:
//                 the door blocks by OCCUPANCY (existing rules), takes
//                 damage from existing attacks, and enemy targeting
//                 needs no changes because a team-0 unit in the
//                 doorway IS the nearest player unit
//                 (FindNearestPlayerUnit). Sally-port open/close via a
//                 winch tile is a possible later pass, deliberately
//                 not built (no card-verb integration exists for it).
// Layer:          Combat / runtime
// Collaborators:  Data/Units/gate_door.json (def), SpawnRegistryUnit
//                 (spawner, the Necromancer-risen team-0 path),
//                 Unit.IsStructure (exclusion flag),
//                 HexGridManager.SiegeGateGap + MapRecipe.SiegeSpec
// ============================================================

public partial class CombatManager
{
    private const string GateDoorUnitId = "gate_door";

    /// <summary>Spawns one door panel per gate-gap tile. Defense fights only.
    /// When attacking, the door belongs to the OTHER side, and enemy-team
    /// structures need AI exclusions this build doesn't have yet (attackers
    /// currently find the gap open; fiction: the breach was forced before the
    /// fight). No-op unless the active recipe is a defending siege.</summary>
    private void SpawnGateDoors()
    {
        var siege = grid?.ActiveSiege;
        if (siege == null || !siege.Defending || siege.GateGap.Count == 0)
            return;
        if (siege.Entry != "gate")
            return;   // a BREACH has no doors. The opening is rubble-choked
        if (ConvergenceGateAlreadyBroken)
            return;   // the finale's third front: the gate is down before the fight

        int spawned = 0;
        foreach (var coord in siege.GateGap)
        {
            var tile = grid.GetTile(coord);
            if (tile == null || tile.IsBlocked || !tile.IsWalkable)
                continue;
            if (tile.IsOccupied)
            {
                // The spawn-zone flood treats the doorway as impassable, so
                // nothing should ever stand here at door time. If this fires,
                // a placer leaked through the gap again. Fix THAT, the door
                // spanning the full gate is a design requirement.
                GD.PrintErr($"[SiegeDoors] gap tile {coord} occupied at door spawn: " +
                            "a spawn placer leaked through the doorway.");
                continue;
            }

            var door = SpawnRegistryUnit(GateDoorUnitId, tile, teamId: 0);
            if (door == null)
                continue;
            door.IsStructure = true;
            door.IsPlayerControlled = false;   // commandable by nobody
            ApplyDoorPanelVisual(door, coord, siege);
            spawned++;
        }

        if (spawned > 0)
            GD.Print($"[SiegeDoors] {spawned} gate door panel(s) barred. " +
                     "They do not fight back; they simply refuse.");
    }

    /// <summary>Who an attacker may pick while a gate stands (ruled 2026-12-14, from play: with
    /// one panel down the attackers stood outside breaking the others, and the defenders were
    /// never in danger). First, the defenders it can walk to: the ones now viable beyond the
    /// broken gate. Only when there are none, the gate's own door panels. Null when no gate
    /// door stands in this fight, and every planner then picks as it always has. A defender
    /// behind an unbroken gate, or behind a gap its own side is standing in, is not viable to
    /// a melee attacker, so it goes back to the doors. An attacker with reach also counts a
    /// defender it can shoot.</summary>
    private List<Unit> GateTargets(Unit enemy)
    {
        if (enemy?.CurrentTile == null || enemy.IsRisen)
            return null;

        List<Unit> doors = null;
        foreach (var player in playerUnits)
        {
            if (player == null || !IsInstanceValid(player))
                continue;
            if (!player.Stats.IsAlive || player.CurrentTile == null)
                continue;
            if (player.IsStructure && player.DefinitionId == GateDoorUnitId)
                (doors ??= new List<Unit>()).Add(player);
        }
        if (doors == null)
            return null;

        List<Unit> open = null;
        foreach (var player in playerUnits)
        {
            if (player == null || !IsInstanceValid(player))
                continue;
            if (!player.Stats.IsAlive || player.CurrentTile == null || player.IsStructure)
                continue;
            // Viable two ways: by walking to it, or, for an attacker with reach, by a shot from
            // within a step of where it stands. Sight is traced over tiles, so door panels and
            // the attacker's own front line never block it; walls and buildings do.
            bool inShot = enemy.AttackRange > 1
                && grid.Distance(enemy.CurrentTile, player.CurrentTile) <= enemy.AttackRange + 1
                && grid.HasLineOfSight(enemy.CurrentTile.Axial, player.CurrentTile.Axial);
            if (!inShot && grid.GetPathTo(enemy, player.CurrentTile) == null)
                continue;   // still walled off from this one
            (open ??= new List<Unit>()).Add(player);
        }
        return open ?? doors;
    }

    /// <summary>The nearest-target pick under the gate rule: kept when the gate allows it,
    /// otherwise the nearest target the gate does allow.</summary>
    private Unit PastTheDoor(Unit enemy, Unit pick)
    {
        List<Unit> allowed = GateTargets(enemy);
        if (allowed == null || (pick != null && allowed.Contains(pick)))
            return pick;

        Unit best = null;
        int bestDist = int.MaxValue;
        foreach (var unit in allowed)
        {
            if (unit.HasStatus("untargetable"))
                continue;
            int dist = grid.Distance(enemy.CurrentTile, unit.CurrentTile);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = unit;
            }
        }
        return best ?? pick;
    }

    /// <summary>Swaps the unit capsule for a tall thin door slab, rotated so
    /// its wide face spans the doorway (long axis toward the ADJACENT gap
    /// tile; the gap is contiguous by compiler assert, so every panel has a
    /// neighbor to align to; an isolated panel keeps default orientation).
    /// Only the BODY mesh rotates. The unit node, labels, and HP bar keep
    /// their orientation. Placeholder; real door model in the art pass.</summary>
    private void ApplyDoorPanelVisual(Unit door, Vector2I coord, SiegeSpec siege)
    {
        var body = door.GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (body == null)
            return;

        body.Mesh = new BoxMesh { Size = new Vector3(1.7f, 2.6f, 0.45f) };
        body.Position = new Vector3(0f, 1.3f, 0f);   // slab base at the feet;
        // shorter than the 3.2 wall: a door fills the arch, not the parapet

        foreach (var g in siege.GateGap)
        {
            if (g == coord || grid.Distance(coord, g) != 1)
                continue;
            var dir = grid.AxialToWorld(g) - grid.AxialToWorld(coord);
            if (dir.LengthSquared() < 0.001f)
                break;
            body.Rotation = new Vector3(0f, Mathf.Atan2(-dir.Z, dir.X), 0f);
            break;
        }
    }
}
