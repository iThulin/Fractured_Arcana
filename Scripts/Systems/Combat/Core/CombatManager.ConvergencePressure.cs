using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CombatManager.ConvergencePressure.cs  (partial)
//
// Purpose:        The finale's walls, pressure by order (siege spec
//                 S1 and section 5; defaults ruled 2026-12-14). The
//                 front fought first is fresh. The second has its
//                 barrier at half and one attacker already inside.
//                 The third has no barrier, and the companions posted
//                 there start wounded.
//                 The barrier is the gate's doors at the Long Stair
//                 and the rock cover inside the opening at the two
//                 breach fronts.
//                 Also the finale's attrition for companions: anyone
//                 who fights twice keeps their damage. The fight
//                 fields them at what they carry and reports who left
//                 it standing.
// Layer:          Combat / runtime (setup only: runs once, after both
//                 sides and the doors are placed)
// Collaborators:  ConvergenceState.cs (WallOrderNow, the wounded
//                 share), CombatManager.cs (the call, after
//                 SpawnGateDoors), CombatManager.SiegeDoors.cs (the
//                 doors, and the third front's skipped doors),
//                 HexGridManager (SiegeObjectiveZone, ClearObstacle)
// See:            docs/convergence_finale_v3_siege.md
// ============================================================

public partial class CombatManager
{
    private const string ConvergenceBreachCoverKind = "rock";

    /// <summary>The order this wall fight is fought in (0 first, 2 third), or -1 when this is
    /// not one of the finale's wall fights. A debug-launched fight is never one.</summary>
    private static int ConvergenceWallOrder()
    {
        if (PlayerSession.DebugCombat)
            return -1;
        ConvergenceState conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        return conv != null ? conv.WallOrderNow() : -1;
    }

    // ── Attrition: companions ────────────────────────────────────────────

    /// <summary>Companions who withdrew during this fight, by id, with the health they left at.</summary>
    private readonly Dictionary<string, int> _convergenceLeavers = new();

    private static ConvergenceState ConvergenceFightState()
    {
        if (PlayerSession.DebugCombat)
            return null;
        ConvergenceState conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        return conv != null && conv.PostingPlaceNow().Length > 0 ? conv : null;
    }

    /// <summary>At spawn: a companion who has already fought in the finale fields at the
    /// health they were left with.</summary>
    private void FieldConvergenceCompanion(Unit unit, Companion companion)
    {
        ConvergenceState conv = ConvergenceFightState();
        if (conv?.CompanionHealth == null || unit == null || companion == null)
            return;
        if (!conv.CompanionHealth.TryGetValue(companion.Id, out int carried))
            return;
        unit.Stats.Health = Mathf.Clamp(carried, 1, unit.Stats.MaxHealth);
        unit.RefreshHealthBar();
        GD.Print($"[Convergence] {companion.Name} fields at " +
                 $"{unit.Stats.Health}/{unit.Stats.MaxHealth} (carried through the finale).");
    }

    /// <summary>A unit is leaving by the exit. Called from WithdrawUnit before it is lifted.</summary>
    private void NoteConvergenceLeaver(Unit unit)
    {
        if (ConvergenceFightState() == null || unit == null)
            return;
        if (string.IsNullOrEmpty(unit.CompanionId) || unit.CompanionId == "wizard")
            return;
        _convergenceLeavers[unit.CompanionId] = unit.Stats.Health;
    }

    /// <summary>The fight is declaring its result: leave the director the list of companions
    /// still standing (on the board or withdrawn) with their health. Whoever was fielded and
    /// is not on it went down.</summary>
    private void RecordConvergenceParty()
    {
        ConvergenceState.LastFightParty = null;
        if (ConvergenceFightState() == null)
            return;
        var standing = new Dictionary<string, int>(_convergenceLeavers);
        foreach (Unit unit in playerUnits)
        {
            if (unit == null || !IsInstanceValid(unit) || unit.IsStructure || !unit.Stats.IsAlive)
                continue;
            if (string.IsNullOrEmpty(unit.CompanionId) || unit.CompanionId == "wizard")
                continue;
            standing[unit.CompanionId] = unit.Stats.Health;
        }
        ConvergenceState.LastFightParty = standing;
    }

    /// <summary>F-3 and CF3-12: without Aurel's annotation the Astrologer's spell finds the
    /// Anchor, which starts the Fracture at two thirds of its health (20 of 30).</summary>
    private void WoundConvergenceAnchor(Unit ward)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        if (ward == null || PlayerSession.DebugCombat || save == null || save.HasFlag("aurel_annotation"))
            return;
        ConvergenceState conv = save.Cycle?.Convergence;
        if (conv == null || !conv.InProgress || conv.Step != ConvergenceState.FractureFight)
            return;
        ward.Stats.Health = Math.Max(1, ward.Stats.MaxHealth * 2 / 3);
        ward.RefreshHealthBar();
        combatUI?.AppendActionLog($"The Astrologer's spell hit the Anchor before the fight. " +
                                  $"It starts at {ward.Stats.Health} of {ward.Stats.MaxHealth} health.");
    }

    /// <summary>Kassian changes form: the chronicle's line, then what the new form does.</summary>
    private void AnnounceConvergenceForm(UnitDefinition form)
    {
        ConvergenceState conv = ConvergenceFightState();
        if (conv == null || !form.IsBoss
            || conv.Step is not (ConvergenceState.ReckoningFight or ConvergenceState.ReckoningSecondFight))
            return;
        string line = ChronicleScheduler.Line("chronicle_finale", "reckoning_shift",
            new Dictionary<string, string> { ["path"] = (conv.Path ?? "").ToLowerInvariant() });
        if (!string.IsNullOrEmpty(line))
            combatUI?.AppendActionLog($"── {line} ──");
        combatUI?.AppendActionLog(form.IntelDescription);
    }

    // ── Pressure by order ────────────────────────────────────────────────

    /// <summary>The third front's gate is already down: SpawnGateDoors bars nothing.</summary>
    private static bool ConvergenceGateAlreadyBroken => ConvergenceWallOrder() >= 2;

    /// <summary>Apply the pressure of the order to a wall fight that has just been set up.
    /// Each change is said in the action log, so the player can read why the front looks
    /// the way it does.</summary>
    private void ApplyConvergencePressure()
    {
        ConvergenceState finale = ConvergenceFightState();
        if (finale?.Step == ConvergenceState.ThresholdFight && finale.Path == "Restoration")
            combatUI?.AppendActionLog($"── {StrategicView.ConvergenceFirstActivation(SaveManager.ActiveSave)} ──");
        // The second fight opens on the form that goes on unread: nothing changes mid-fight.
        if (finale?.Step == ConvergenceState.ReckoningSecondFight
            && enemyUnits.Find(u => UnitRegistry.Get(u.DefinitionId)?.IsBoss == true) is Unit kassian)
            AnnounceConvergenceForm(UnitRegistry.Get(kassian.DefinitionId));
        if (finale != null)
            ConvergencePowersBegin();
        int order = ConvergenceWallOrder();
        if (order <= 0 || grid == null)
            return;

        bool gate = grid.ActiveSiege != null && grid.ActiveSiege.Entry == "gate";
        if (gate)
        {
            if (order == 1)
            {
                int halved = 0;
                foreach (Unit door in playerUnits)
                {
                    if (door == null || !IsInstanceValid(door) || !door.IsStructure || door.DefinitionId != GateDoorUnitId)
                        continue;
                    door.Stats.Health = Math.Max(1, door.Stats.MaxHealth / 2);
                    door.RefreshHealthBar();
                    halved++;
                }
                if (halved > 0)
                    combatUI?.AppendActionLog("This front is fought second: the gate's doors are already at half strength.");
            }
            else
            {
                combatUI?.AppendActionLog("This front is fought third: the gate is already down.");
            }
        }
        else
        {
            // A breach has no doors. Its barrier is the rock cover inside the opening.
            var cover = new List<TileData>();
            foreach (Vector2I coord in grid.SiegeObjectiveZone)
            {
                TileData tile = grid.GetTile(coord);
                if (tile != null && tile.IsBlocked && tile.ObstacleKind == ConvergenceBreachCoverKind)
                    cover.Add(tile);
            }
            cover.Sort((a, b) => a.Axial.X != b.Axial.X ? a.Axial.X.CompareTo(b.Axial.X) : a.Axial.Y.CompareTo(b.Axial.Y));
            int remove = order == 1 ? (cover.Count + 1) / 2 : cover.Count;
            for (int i = 0; i < remove; i++)
                grid.ClearObstacle(cover[i]);
            if (remove > 0)
            {
                grid.RefreshObstacleVisuals();
                combatUI?.AppendActionLog(order == 1
                    ? "This front is fought second: half the cover in the breach is already gone."
                    : "This front is fought third: the cover in the breach is already gone.");
            }
        }

        if (order == 1)
            PlaceConvergenceAttackerInside();
        else
            WoundConvergenceDefenders();
        GD.Print($"[Convergence] Pressure applied for a front fought {(order == 1 ? "second" : "third")} " +
                 $"({(gate ? "gate" : "breach")}).");
    }

    /// <summary>The second front: one attacker starts inside the held zone, on the free zone
    /// tile nearest to where it was placed.</summary>
    private void PlaceConvergenceAttackerInside()
    {
        Unit mover = null;
        foreach (Unit enemy in enemyUnits)
        {
            if (enemy != null && IsInstanceValid(enemy) && enemy.Stats.IsAlive && enemy.CurrentTile != null
                && !enemy.IsStructure && enemy.AttackRange <= 1)
            {
                mover = enemy;
                break;
            }
        }
        if (mover == null)
            return;

        TileData best = null;
        int bestDist = int.MaxValue;
        foreach (Vector2I coord in grid.SiegeObjectiveZone)
        {
            TileData tile = grid.GetTile(coord);
            if (tile == null || tile.IsBlocked || !tile.IsWalkable || tile.IsOccupied)
                continue;
            int dist = grid.Distance(mover.CurrentTile, tile);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = tile;
            }
        }
        if (best == null)
            return;
        mover.PlaceOnTile(best);
        combatUI?.AppendActionLog($"{mover.Name} is already inside.");
    }

    /// <summary>The third front: the companions posted here start wounded. The wizard is not
    /// touched: the wizard's health is whatever the finale has left them.</summary>
    private void WoundConvergenceDefenders()
    {
        int wounded = 0;
        foreach (Unit unit in playerUnits)
        {
            if (unit == null || !IsInstanceValid(unit) || unit.IsStructure || !unit.Stats.IsAlive)
                continue;
            if (string.IsNullOrEmpty(unit.CompanionId) || unit.CompanionId == "wizard")
                continue;
            int to = Math.Max(1, unit.Stats.MaxHealth * ConvergenceState.WoundedDefenderPercent / 100);
            if (unit.Stats.Health > to)
            {
                unit.Stats.Health = to;
                unit.RefreshHealthBar();
                wounded++;
            }
        }
        if (wounded > 0)
            combatUI?.AppendActionLog($"Your companions here have been fighting already. They start at {ConvergenceState.WoundedDefenderPercent}% health.");
    }
}
