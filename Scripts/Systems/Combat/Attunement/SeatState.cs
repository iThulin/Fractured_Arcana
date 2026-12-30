using System.Collections.Generic;

// ============================================================
// SeatState.cs
//
// Purpose:        What one wizard has of their school's seat in the
//                 fight now being fought: its tier, the doctrine in
//                 force, the choice made at home, what has been used up
//                 and whom they marked. Made when the fight starts
//                 (SchoolSeats.ApplyCombatStart) and gone with it. The
//                 mid-fight save carries it with the unit.
// Layer:          Combat
// Collaborators:  SchoolSeats.cs, CombatManager.SchoolSeats.cs
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

/// <summary>One wizard's share of their school's seat, for one fight.</summary>
public sealed class SeatState
{
    public string BuildingId = "";
    public int Tier;
    public string Doctrine = "";
    public string Choice = "";

    /// <summary>The construct, enemy or spirit they marked, or null.</summary>
    public Unit Marked;
    /// <summary>Tinker: a construct was lost, so the next one is due its share.</summary>
    public bool PartsOwed;
    /// <summary>Druid: leave a Sapling at the next big harvest.</summary>
    public bool Husbandry = true;

    /// <summary>Chronomancer: go back where the turn began. Arcanist: write the
    /// turn's first spell on the leaf.</summary>
    public bool Ready;
    /// <summary>Chronomancer: where this turn began.</summary>
    public TileData TurnStart;
    /// <summary>The spells paid for this turn, in order.</summary>
    public List<string> Paid = new();
    /// <summary>Arcanist: a Charge kept from an overflow, and whether a payment has made it due.</summary>
    public int Reserve;
    public bool ReserveDue;

    private readonly Dictionary<string, int> _spent = new();

    public bool Is(string buildingId) => BuildingId == buildingId;

    public bool Has(string doctrine) => Doctrine == doctrine;

    public int Left(string use, int limit = 1) => limit - _spent.GetValueOrDefault(use);

    /// <summary>Use one of <paramref name="limit"/> a fight. False when none is left, and in a damage
    /// preview, which must not use anything up.</summary>
    public bool Spend(string use, int limit = 1)
    {
        if (CombatSim.Active || Left(use, limit) <= 0)
        {
            return false;
        }
        _spent[use] = _spent.GetValueOrDefault(use) + 1;
        return true;
    }
}
