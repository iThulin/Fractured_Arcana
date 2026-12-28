using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.LongTable.cs  (partial of CombatManager)
//
// Purpose:        Ondria's own rule, the Long Table. Her dead have
//                 names. In stage two three guests rise again each
//                 time they fall until a unit ends a round on their
//                 grave. In stage three she raises the ones nobody
//                 settled, one marked tile at a time.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (calls every method here),
//                 HonoredDeadService.cs (the guild's own fallen)
// See:            docs/archmage_set_pieces_v1.md section 3.1
// ============================================================

public partial class CombatManager
{
    // ── Names ────────────────────────────────────────────────────────────

    /// <summary>The guild's own fallen, newest first, then the names in the file. Nobody still living is on it:
    /// the honored dead also hold companions who were only knocked out.</summary>
    private static List<string> SetPieceNames(SetPieceDef def)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        var names = new List<string>();
        if (save?.HonoredDead != null)
        {
            var living = new HashSet<string>();
            foreach (Companion companion in save.Companions)
            {
                if (!companion.IsPermadead)
                {
                    living.Add(companion.Id);
                    living.Add(companion.Name);
                }
            }
            for (int i = save.HonoredDead.Count - 1; i >= 0; i--)
            {
                HonoredDeadRecord dead = save.HonoredDead[i];
                if (dead.WasAlly && dead.CompanionId.Length > 0 && dead.CompanionId != "wizard" && dead.Name.Length > 0
                    && !living.Contains(dead.CompanionId) && !living.Contains(dead.Name) && !names.Contains(dead.Name))
                {
                    names.Add(dead.Name);
                }
            }
        }
        names.AddRange(def.Names.Where(n => !names.Contains(n)));
        return names;
    }

    private string TakeName()
    {
        if (_setPiece.Names.Count == 0)
        {
            return "";
        }
        string name = _setPiece.Names[0];
        _setPiece.Names.RemoveAt(0);
        return name;
    }

    /// <summary>Gives a name to every Honored Dead among them that has none.</summary>
    private void NameHonoredDead(List<Unit> units)
    {
        string kind = SetPieceDefinition.GuestUnit;
        if (kind.Length == 0)
        {
            return;
        }
        foreach (Unit unit in units)
        {
            if (unit.DefinitionId == kind && !_setPiece.Named.Contains(unit))
            {
                GiveName(unit, TakeName());
            }
        }
    }

    private void GiveName(Unit unit, string name)
    {
        _setPiece.Named.Add(unit);
        if (name.Length > 0)
        {
            unit.Name = name.ValidateNodeName();
            unit.DisplayName = $"{name}, {UnitRegistry.Get(unit.DefinitionId).ThreatLabel}";
            unit.RefreshNameLabel();
        }
    }

    // ── Stage two: the graves ────────────────────────────────────────────

    private List<Unit> SeatGuests(int stage)
    {
        var seated = new List<Unit>();
        foreach (Vector2I site in grid.PlaceStageSites(stage))
        {
            var guest = new SetPieceGuest { Name = TakeName(), Site = site };
            _setPiece.Guests.Add(guest);
            TileData tile = grid.GetTile(site);
            if (tile == null || tile.IsOccupied)
            {
                continue;   // it rises on a later round, like any guest who has fallen
            }
            seated.Add(RaiseGuest(guest, tile, again: false));
        }
        return seated;
    }

    private Unit RaiseGuest(SetPieceGuest guest, TileData tile, bool again)
    {
        if (guest.Unit != null && IsInstanceValid(guest.Unit))
        {
            _setPiece.Named.Remove(guest.Unit);
            guest.Unit.Name = $"{guest.Unit.Name}_fallen";   // its body may still be on screen
        }
        Unit unit = SpawnRegistryUnit(SetPieceDefinition.GuestUnit, tile, teamId: 1,
            difficultyMult: EncounterContextCarrier.Current.DifficultyMult, isMidFightSummon: again);
        guest.Unit = unit;
        GiveName(unit, guest.Name);
        return unit;
    }

    private bool GuestStands(SetPieceGuest guest) => guest.Unit != null && IsValidActor(guest.Unit);

    /// <summary>A round has ended. A guest whose grave one of your units stands on is settled for good.</summary>
    private void SettleGuests()
    {
        foreach (SetPieceGuest guest in _setPiece.Guests)
        {
            Unit by = grid.GetTile(guest.Site)?.Occupant;
            if (guest.Settled || by == null || !playerUnits.Contains(by) || !IsValidActor(by))
            {
                continue;
            }
            guest.Settled = true;
            combatUI?.AppendActionLog($"{ShownName(by)} ends the round on {guest.Name}'s grave. {guest.Name} is settled and will not rise again.");
            if (GuestStands(guest))
            {
                EnemyLeaves(guest.Unit);
            }
        }
    }

    private void RaiseFallenGuests()
    {
        var risen = new List<Unit>();
        foreach (SetPieceGuest guest in _setPiece.Guests)
        {
            if (guest.Settled || GuestStands(guest))
            {
                continue;
            }
            TileData grave = grid.GetTile(guest.Site);
            if (grave.IsOccupied)
            {
                combatUI?.AppendActionLog($"{guest.Name} cannot rise this round: {ShownName(grave.Occupant)} stands on the grave.");
                continue;
            }
            risen.Add(RaiseGuest(guest, grave, again: true));
            combatUI?.AppendActionLog($"{guest.Name} rises again from the grave at full health.");
        }
        PlanArrivals(risen);
    }

    /// <summary>The last gate opens: the guests nobody settled leave the cloister and wait for Ondria's call.</summary>
    private void DismissGuests()
    {
        var waiting = new List<string>();
        foreach (SetPieceGuest guest in _setPiece.Guests)
        {
            if (guest.Settled)
            {
                continue;
            }
            waiting.Add(guest.Name);
            if (GuestStands(guest))
            {
                EnemyLeaves(guest.Unit);
            }
        }
        if (waiting.Count > 0)
        {
            combatUI?.AppendActionLog($"Not settled: {string.Join(", ", waiting)}. Ondria can raise " +
                (waiting.Count == 1 ? "this guest" : "these guests") + " against you.");
        }
    }

    // ── Stage three: she calls them ──────────────────────────────────────

    private Vector2I SeatOf(int guest)
    {
        IReadOnlyList<Vector2I> seats = grid.PlaceStageSites(_placeStageCount);
        return seats[guest % seats.Count];
    }

    /// <summary>Marks where the next guest rises when this round ends. Nobody is marked while Ondria is down or
    /// every unsettled guest already stands.</summary>
    private void MarkNextGuest()
    {
        _setPiece.Marked = -1;
        if (!IsValidActor(_slayTarget))
        {
            return;
        }
        int count = _setPiece.Guests.Count;
        for (int i = 0; i < count; i++)
        {
            int next = (_setPiece.NextGuest + i) % count;
            SetPieceGuest guest = _setPiece.Guests[next];
            if (guest.Settled || GuestStands(guest))
            {
                continue;
            }
            _setPiece.Marked = next;
            _setPiece.NextGuest = (next + 1) % count;
            combatUI?.AppendActionLog($"Ondria calls {guest.Name}, who rises on the marked tile when this round ends. Stand on it to stop that.");
            MarkSeat();
            return;
        }
    }

    /// <summary>The marked tile is telegraphed like any event's, so enemies step off it too.</summary>
    private void MarkSeat()
    {
        Vector2I seat = SeatOf(_setPiece.Marked);
        grid.TelegraphedTiles.Add(seat);
        grid.GetTileView(seat)?.SetTelegraphHighlight(true);
    }

    private void RaiseMarkedGuest()
    {
        if (_setPiece.Marked < 0)
        {
            MarkNextGuest();
            return;
        }
        SetPieceGuest guest = _setPiece.Guests[_setPiece.Marked];
        TileData seat = grid.GetTile(SeatOf(_setPiece.Marked));
        if (!IsValidActor(_slayTarget))
        {
            _setPiece.Marked = -1;
            return;
        }
        if (seat.IsOccupied)
        {
            combatUI?.AppendActionLog($"{ShownName(seat.Occupant)} stands on the marked tile, so {guest.Name} does not rise.");
            _setPiece.Marked = -1;
            return;
        }
        if (enemyUnits.Count(IsValidActor) >= SetPieceRegistry.MostEnemies)
        {
            combatUI?.AppendActionLog($"{SetPieceRegistry.MostEnemies} enemies already stand, so {guest.Name} waits. The tile stays marked.");
            MarkSeat();   // the round's turn cleared it
            return;
        }
        Unit unit = RaiseGuest(guest, seat, again: true);
        unit.Stats.Health = HalfHealth(unit);
        unit.RefreshHealthBar();
        _setPiece.Marked = -1;
        combatUI?.AppendActionLog($"{guest.Name} rises at half health to fight beside Ondria.");
        PlanArrivals(new List<Unit> { unit });
    }

    /// <summary>Every tile this rule marks now: where, the label over it, and the hover text.</summary>
    private IEnumerable<(Vector2I At, string Label, string Note)> GuestMarks()
    {
        if (SetPieceStage == 2)
        {
            foreach (SetPieceGuest guest in _setPiece.Guests)
            {
                if (!guest.Settled)
                {
                    yield return (guest.Site, "Grave",
                        $"{guest.Name}'s grave. End a round with one of your units here and {guest.Name} is settled for good.");
                }
            }
        }
        else if (SetPieceLastStage && _setPiece.Marked >= 0)
        {
            string name = _setPiece.Guests[_setPiece.Marked].Name;
            yield return (SeatOf(_setPiece.Marked), "Rises here",
                $"{name} rises here when this round ends. If anyone stands on this tile, nobody rises.");
        }
    }
}
