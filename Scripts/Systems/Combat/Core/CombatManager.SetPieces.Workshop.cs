using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.Workshop.cs  (partial of CombatManager)
//
// Purpose:        Bram's own rule, the test. In stage two his crew
//                 puts a Grand Turret together from three parts. In
//                 stage three it stands with whatever parts were not
//                 destroyed, and every second round the device nearest
//                 the party misfires on everyone beside it.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (calls every method here),
//                 CombatManager.Field.cs (how the turrets shoot)
// See:            docs/archmage_set_pieces_v1.md section 3.2
// ============================================================

public partial class CombatManager
{
    private const string GrandTurretUnit = "engineer_grand_turret";
    private const string BenchTurretUnit = "engineer_bench_turret";

    /// <summary>The parts, in the order of Data/SetPieces/engineer.json.</summary>
    private const int FramePart = 0;
    private const int BarrelPart = 1;
    private const int BoilerPart = 2;

    /// <summary>What a missing part takes off a finished Grand Turret. The frame is all of its armor.</summary>
    private const int BarrelRange = 2;
    private const int BoilerDamage = 3;

    private const int MisfireDamage = 4;

    private bool PartLeft(int part) => !_setPiece.Tasks[part].Done;
    private bool TurretWasBuilt => _setPiece.Tasks.Exists(t => !t.Done);

    /// <summary>The finished turret is the game's ordinary Grand Turret. Each part destroyed takes its share away.</summary>
    private Unit StandGrandTurret()
    {
        Vector2I pad = grid.PlaceStageSites(_placeStageCount)[0];
        TileData tile = grid.GetTile(pad).IsOccupied ? FreeTileNear(pad) : grid.GetTile(pad);
        Unit turret = SpawnRegistryUnit(GrandTurretUnit, tile, teamId: 1,
            difficultyMult: EncounterContextCarrier.Current.DifficultyMult, isMidFightSummon: false);
        if (!PartLeft(FramePart))
        {
            turret.Stats.Armor = 0;
        }
        if (!PartLeft(BarrelPart))
        {
            turret.AttackRange -= BarrelRange;
        }
        if (!PartLeft(BoilerPart))
        {
            turret.AttackDamage -= BoilerDamage;
        }
        turret.RefreshHealthBar();
        return turret;
    }

    private string GrandTurretStats()
    {
        Unit turret = enemyUnits.Find(u => IsValidActor(u) && u.DefinitionId == GrandTurretUnit);
        return turret == null ? ""
            : $"His Grand Turret stands beside him: {turret.AttackDamage} damage, range {turret.AttackRange}, {turret.Stats.Armor} armor.";
    }

    /// <summary>A device is anything of his that shoots and stands still.</summary>
    private bool IsDevice(Unit unit) => IsValidActor(unit) && unit.DefinitionId is GrandTurretUnit or BenchTurretUnit;

    /// <summary>The device nearest the party is the one that misfires when this round ends.</summary>
    private void MarkNextDevice()
    {
        _setPiece.MarkedDevice = null;
        List<Vector2I> party = PartyPositions();
        if (party.Count == 0 || !IsValidActor(_slayTarget))
        {
            return;
        }
        Unit device = enemyUnits.Where(IsDevice)
            .OrderBy(u => party.Min(p => grid.Distance(p, u.CurrentTile.Axial)))
            .ThenBy(u => u.CurrentTile.Axial.X).ThenBy(u => u.CurrentTile.Axial.Y).FirstOrDefault();
        if (device == null)
        {
            return;
        }
        _setPiece.MarkedDevice = device;
        foreach (Vector2I at in MisfireTiles(device))
        {
            grid.TelegraphedTiles.Add(at);
            grid.GetTileView(at)?.SetTelegraphHighlight(true);
        }
        SetPieceNews($"{ShownName(device)} is marked. It misfires when this round ends: {MisfireDamage} damage to it and to everyone within 1 tile, on both sides. Destroy it first to stop that.");
    }

    private List<Vector2I> MisfireTiles(Unit device)
    {
        Vector2I at = device.CurrentTile.Axial;
        return grid.GetNeighbors(at).Where(n => grid.GetTile(n) != null).Prepend(at).ToList();
    }

    /// <summary>One round a device is marked, and at the end of that round it misfires. Then a round of rest.</summary>
    private void TurnDevices()
    {
        Unit device = _setPiece.MarkedDevice;
        if (device == null || !IsDevice(device))
        {
            MarkNextDevice();
            return;
        }
        _setPiece.MarkedDevice = null;
        List<Unit> hit = MisfireTiles(device).Select(at => grid.GetTile(at).Occupant)
            .Where(u => IsValidActor(u) && !u.IsMapObject).ToList();
        SetPieceNews($"{ShownName(device)} misfires: {MisfireDamage} damage to {string.Join(", ", hit.Select(ShownName))}.");
        foreach (Unit unit in hit)
        {
            unit.ApplyDamage(MisfireDamage);
        }
    }

    private IEnumerable<(Vector2I At, string Label, string Note)> DeviceMarks()
    {
        Unit device = _setPiece.MarkedDevice;
        if (device == null || !IsDevice(device))
        {
            yield break;
        }
        string note = $"{ShownName(device)} misfires when this round ends: {MisfireDamage} damage to everyone on the marked tiles, on both sides.";
        foreach (Vector2I at in MisfireTiles(device))
        {
            yield return (at, at == device.CurrentTile.Axial ? "Misfires" : "", note);
        }
    }
}
