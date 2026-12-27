using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class MemorialManager
{
    // Fires when a memorial is created. HexTile listens to refresh visuals
    public event Action<TileData> OnMemorialCreated;
    // Fires when a memorial's state changes (Fresh→Established, Hallowed)
    public event Action<TileData> OnMemorialChanged;
    // Fires when a memorial is removed
    public event Action<TileData> OnMemorialRemoved;

    private readonly HexGridManager _grid;

    /// <summary>Memorial tiles created since the last Tick (i.e. "this turn").
    /// Read by summon_spirit_from_new_memorials; cleared each Tick.</summary>
    public readonly List<TileData> CreatedSinceLastTick = new();

    public MemorialManager(HexGridManager grid)
    {
        _grid = grid;
    }

    // ── Called by unit death handler ─────────────────────────────────
    public void CreateMemorial(TileData tile, Unit deceased, int ownerTeamId)
    {
        if (tile == null) return;

        if (tile.HasMemorial)
        {
            // Overlap, so strengthen the existing memorial
            Strengthen(tile);
            return;
        }

        bool wasAlly = deceased.TeamId == ownerTeamId;
        string name = deceased.DisplayName.Length > 0 ? deceased.DisplayName : deceased.Name;
        var strength = DetermineStrength(deceased);

        tile.Memorial = new MemorialData(name, wasAlly, strength, ownerTeamId);
        CreatedSinceLastTick.Add(tile);
        OnMemorialCreated?.Invoke(tile);
        if (!CombatSim.Active)
            RegisterManager.Fire("necro.first_memorial");   // C4
    }

    // ── Overload for non-unit deaths (constructs, summons, etc.) ────
    public void CreateMemorial(TileData tile, string sourceName, bool wasAlly,
                               MemorialStrength strength, int ownerTeamId)
    {
        if (tile == null) return;

        if (tile.HasMemorial)
        {
            Strengthen(tile);
            return;
        }

        tile.Memorial = new MemorialData(sourceName, wasAlly, strength, ownerTeamId);
        CreatedSinceLastTick.Add(tile);
        OnMemorialCreated?.Invoke(tile);
        if (!CombatSim.Active)
            RegisterManager.Fire("necro.first_memorial");   // C4
    }

    /// <summary>Public strengthening for card effects (strengthen_all_memorials). Same rule as overlap-strengthening: caps at Strong.</summary>
    public void StrengthenMemorial(TileData tile)
    {
        if (tile?.Memorial == null) return;
        Strengthen(tile);
    }

    // ── Called by Hallowed Ground / Memorial Garden card effects ────
    public void HallowTile(TileData tile, HallowTerms terms)
    {
        if (tile == null) return;

        // Ground with no memorial gets one to carry the hallowing, and loses it with it
        if (!tile.HasMemorial)
            tile.Memorial = new MemorialData("Hallowed Ground", false,
                                             MemorialStrength.Faint, terms.OwnerTeam) { IsGround = true };

        tile.Memorial.Hallow(terms);
        OnMemorialChanged?.Invoke(tile);
    }

    // ── Called by cards that consume memorials (Release, Revenant, etc.) ──
    public bool ConsumeMemorial(TileData tile)
    {
        if (!tile.HasMemorial) return false;

        tile.Memorial.ConsumedThisTurn = true;
        var hallow = tile.Memorial.Hallowing;
        if (hallow is { ConsumeDamage: > 0 })
            foreach (var near in _grid.Tiles.Values.Where(t => _grid.Distance(tile.Axial, t.Axial) <= 1).ToList())
                if (near.Occupant is { } unit && unit.Stats.IsAlive && !unit.IsMapObject && unit.TeamId != hallow.OwnerTeam)
                    unit.ApplyDamage(hallow.ConsumeDamage);
        return true;
    }

    // ── Called by Congregation / The Flood (pull_memorials_and_merge) ──
    /// <summary>Relocates a memorial to another tile, firing removal/creation events so visuals track it. Fails if the destination already holds one.</summary>
    public bool MoveMemorial(TileData from, TileData to)
    {
        if (from?.Memorial == null || to == null || to.HasMemorial)
            return false;

        var data = from.Memorial;
        from.Memorial = null;
        OnMemorialRemoved?.Invoke(from);
        to.Memorial = data;
        OnMemorialCreated?.Invoke(to);
        return true;
    }

    /// <summary>Removes a memorial immediately (not the deferred ConsumedThisTurn path). Used when memorials are spent to summon units.</summary>
    public bool RemoveMemorial(TileData tile)
    {
        if (tile?.Memorial == null)
            return false;
        tile.Memorial = null;
        OnMemorialRemoved?.Invoke(tile);
        return true;
    }

    // ── Called at start of each turn ────────────────────────────────
    public void Tick()
    {
        CreatedSinceLastTick.Clear();

        // Grid may not be assigned yet at first tick, so skip silently
        if (_grid?.Tiles == null) return;

        var allTiles = _grid.Tiles.Values.ToList();

        foreach (var tile in allTiles)
        {
            if (tile.Memorial == null) continue;

            if (tile.Memorial.ConsumedThisTurn)
            {
                tile.Memorial = null;
                OnMemorialRemoved?.Invoke(tile);
                continue;
            }

            if (tile.Memorial.Hallowing is { Turns: < 99 } hallow && --hallow.Turns <= 0)
            {
                if (tile.Memorial.IsGround)
                {
                    tile.Memorial = null;
                    OnMemorialRemoved?.Invoke(tile);
                    continue;
                }
                tile.Memorial.Unhallow();
                OnMemorialChanged?.Invoke(tile);
            }

            bool wasChanged = tile.Memorial.State == MemorialState.Fresh;
            tile.Memorial.Tick();

            if (wasChanged)
                OnMemorialChanged?.Invoke(tile);
        }
    }

    // ── Queries used by card effects and targeter validation ─────────
    public List<TileData> GetAllMemorials()
        => _grid.Tiles.Values.Where(t => t.HasMemorial).ToList();

    public List<TileData> GetMemorialsInRange(Vector2I origin, int range)
        => _grid.Tiles.Values
                .Where(t => t.HasMemorial && _grid.Distance(origin, t.Axial) <= range)
                .ToList();

    public int CountMemorials()
        => _grid.Tiles.Values.Count(t => t.HasMemorial);

    // ── Private helpers ──────────────────────────────────────────────
    private void Strengthen(TileData tile)
    {
        if (tile.Memorial.Strength < MemorialStrength.Strong)
        {
            tile.Memorial.Strength++;
            OnMemorialChanged?.Invoke(tile);
        }
    }

    private static MemorialStrength DetermineStrength(Unit deceased)
    {
        // Placeholder logic. Expand when unit rarity/tier exists
        if (deceased.StartMaxHealth >= 20) return MemorialStrength.Strong;
        if (deceased.StartMaxHealth >= 10) return MemorialStrength.Solid;
        return MemorialStrength.Faint;
    }
}