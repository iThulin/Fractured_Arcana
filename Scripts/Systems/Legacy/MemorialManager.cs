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

    /// <summary>Memorials consumed this fight. A card that raises it has cost its caster a
    /// loss, which pays Grief (NecroEffectUtil.PayCardLoss).</summary>
    public int SpentCount { get; private set; }

    public MemorialManager(HexGridManager grid)
    {
        _grid = grid;
    }

    // ── Called by unit death handler ─────────────────────────────────
    public void CreateMemorial(TileData tile, Unit deceased, int ownerTeamId)
    {
        if (tile == null) return;

        string name = deceased.DisplayName.Length > 0 ? deceased.DisplayName : deceased.Name;
        CreateMemorial(tile, name, deceased.TeamId == ownerTeamId, DetermineStrength(deceased), ownerTeamId);
    }

    // ── Overload for non-unit deaths (constructs, summons, etc.) ────
    public void CreateMemorial(TileData tile, string sourceName, bool wasAlly,
                               MemorialStrength strength, int ownerTeamId)
    {
        if (tile == null) return;

        // A death on an area of hallowed ground is a memorial of its own, still hallowed.
        var ground = tile.HasMemorial && tile.Memorial.Area != null ? tile.Memorial.Hallowing : null;
        if (tile.HasMemorial && ground == null)
        {
            // Overlap, so strengthen the existing memorial
            Strengthen(tile);
            return;
        }

        tile.Memorial = new MemorialData(sourceName, wasAlly, strength, ownerTeamId);
        if (ground != null)
            tile.Memorial.Hallow(ground);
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
        SpentCount++;
        var hallow = tile.Memorial.Hallowing;
        if (hallow is { ConsumeDamage: > 0 })
            foreach (var near in _grid.Tiles.Values.Where(t => _grid.Distance(tile.Axial, t.Axial) <= 1).ToList())
                if (near.Occupant is { } unit && unit.Stats.IsAlive && !unit.IsMapObject && unit.TeamId != hallow.OwnerTeam)
                    unit.ApplyDamage(hallow.ConsumeDamage);
        return true;
    }

    // ── Called by Congregation / The Flood (pull_memorials_and_merge) ──
    /// <summary>Relocates a memorial to another tile, firing removal/creation events so visuals track it.
    /// Fails if the destination already holds one. An area of hallowed ground is open to it.</summary>
    public bool MoveMemorial(TileData from, TileData to)
    {
        if (from?.Memorial == null || to == null || (to.HasMemorial && to.Memorial.Area == null))
            return false;

        var data = from.Memorial;
        if (data.Hallowing == null && to.HasMemorial)
            data.Hallow(to.Memorial.Hallowing);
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
        SpentCount++;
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
    // Ruling (Magos, 2026-12-27): an area of hallowed ground counts as one memorial.
    public List<TileData> GetAllMemorials()
        => OnePerArea(_grid.Tiles.Values.Where(t => t.HasMemorial));

    public List<TileData> GetMemorialsInRange(Vector2I origin, int range)
        => OnePerArea(_grid.Tiles.Values.Where(t => t.HasMemorial && _grid.Distance(origin, t.Axial) <= range));

    public int CountMemorials() => GetAllMemorials().Count;

    /// <summary>Every hallowed tile, each one of an area included.</summary>
    public List<TileData> GetHallowedTiles()
        => _grid.Tiles.Values.Where(t => t.IsHallowed).ToList();

    /// <summary>The memorials among these tiles, with each hallowed area given by the one of
    /// its tiles nearest its centre.</summary>
    private List<TileData> OnePerArea(IEnumerable<TileData> tiles)
    {
        var found = new List<TileData>();
        var areas = new Dictionary<HallowedArea, TileData>();
        foreach (var tile in tiles)
        {
            if (tile.Memorial.Area is not { } area)
                found.Add(tile);
            else if (!areas.TryGetValue(area, out var best)
                     || _grid.Distance(area.Centre, tile.Axial) < _grid.Distance(area.Centre, best.Axial))
                areas[area] = tile;
        }
        found.AddRange(areas.Values);
        return found;
    }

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