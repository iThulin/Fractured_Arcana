using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.Spirits.cs  (partial of CombatManager)
//
// Purpose:        The combat side of the Necromancer's lasting rules:
//                 • What a death leaves: memorials, Grief, what a slain
//                   spirit or a spirit's kill pays.
//                 • SettleFallen tells every persistent effect who fell,
//                   one frame after the blow, so an effect may summon.
//                 • The board's share of a unit's attack damage: spirit
//                   auras, spirit walls, hallowed ground.
//                 • Hallowed ground: what it does to an enemy that steps
//                   on it, and what it raises and heals each turn.
//                 • A spirit wall that strikes back.
// Layer:          Combat
// Collaborators:  NecromancerEffects.cs (NecromancyEffect, HallowTerms,
//                 SpiritTraits), MemorialManager, GriefAttunement,
//                 Unit.AttackShift
// See:            docs/class_identity_necromancer_v1.md
// ============================================================

public partial class CombatManager
{
    private readonly List<(Unit unit, TileData tile)> _fallen = new();

    private void InstallSpiritHooks()
    {
        UninstallSpiritHooks();
        Unit.AttackShift = AttackShiftFor;
        InstallDruidHooks();   // CombatManager.Druid.cs
        State.RaiseFallen = RaiseFallen;
        State.SpiritRaised = SeatSpiritRaised;   // CombatManager.SchoolSeats.cs
        Unit.LethalStandIn = unit => (State != null && StandInEffect.TrySave(State, unit)) || ConvergenceSaves(unit);
        Unit.OnUnitEnteredTile += EnterHallowedGround;
        Unit.DamageResolved += NoteConvergenceDamage;   // CombatManager.ConvergencePowers.cs
    }

    private void UninstallSpiritHooks()
    {
        Unit.AttackShift = null;
        Unit.BorrowedTag = null;
        Unit.LethalStandIn = null;
        Unit.OnUnitEnteredTile -= EnterHallowedGround;
        Unit.DamageResolved -= NoteConvergenceDamage;
    }

    /// <summary>Damage the board adds to or takes from this unit's attacks. Elders do not
    /// stack with each other. The Memorial Seat stacks with them.</summary>
    private int AttackShiftFor(Unit unit)
    {
        if (State == null || grid == null || unit?.CurrentTile == null)
            return 0;

        int shift = 0;
        if (unit.IsSpirit)
        {
            int elder = 0;
            foreach (var aura in State.ActiveEffects.OfType<NecromancyEffect>())
            {
                if (aura.IsExpired || aura.OwnerUnit?.TeamId != unit.SummonerTeamId)
                    continue;
                int bonus = aura.DamageBonus(State, unit);
                if (aura is ElderAuraEffect)
                    elder = Mathf.Max(elder, bonus);
                else
                    shift += bonus;
            }
            shift += elder;
            shift += NecroEffectUtil.GriefOf(State, unit.SummonerTeamId)?.SpiritDamage ?? 0;
        }

        if (unit.CurrentTile.HasMemorial && unit.CurrentTile.Memorial.Hallowing is { } hallow
            && hallow.OwnerTeam != unit.TeamId)
            shift -= hallow.EnemyWeaken;

        int wall = 0;
        foreach (var n in grid.GetNeighbors(unit.CurrentTile.Axial))
            if (grid.GetTile(n)?.Occupant is { Traits: { AdjacentWeaken: > 0 } traits } occ
                && occ.Stats.IsAlive && occ.TeamId != unit.TeamId)
                wall = Mathf.Max(wall, traits.AdjacentWeaken);
        return shift - wall;
    }

    /// <summary>Everything a death leaves behind, while the corpse still has its tile.</summary>
    private void LeaveMemorials(Unit unit)
    {
        var tile = unit.CurrentTile;
        if (State?.Memorials == null || tile == null)
            return;
        if (!unit.IsDismissed && !unit.IsStructure)
        {
            var fell = new GameState.FallenRecord(CanRise(unit) ? unit.DefinitionId : "",
                unit.DisplayName?.Length > 0 ? unit.DisplayName : unit.Name, unit.TeamId, unit.Stats.MaxHealth, tile);
            State.FallenThisTurn.Add(fell);
            NoteConvergenceFallen(unit, fell);   // the finale's Conductor raises from the whole fight
        }
        if (unit.HasStatus("exiled"))
        {
            State.Log($"[Exile] {unit.Name} leaves nothing behind. No memorial.");
            return;
        }

        var necromancer = playerUnits.FirstOrDefault(u => u != null && IsInstanceValid(u) && u.School == CardSchool.Necromancer);
        int team = necromancer?.TeamId ?? 0;
        var killer = unit.LastStruckBy;
        bool spiritKill = killer != null && IsInstanceValid(killer) && killer.IsSpirit && killer.TeamId != unit.TeamId;
        bool left = true;

        if (unit.LeaveMemorialOnDeath.HasValue)
            // Explicit card mark (Last Words), which overrides everything else.
            State.Memorials.CreateMemorial(tile, unit.Name, wasAlly: false, unit.LeaveMemorialOnDeath.Value, team);
        else if (unit.HasStatus("haunted"))
            // Haunted always leaves a Strong memorial, whatever the unit's HP and with or
            // without a Necromancer in the party.
            State.Memorials.CreateMemorial(tile, unit.Name, wasAlly: false, MemorialStrength.Strong, team);
        else if (unit.Traits is { DeathMemorials: > 0 } traits)
        {
            State.Memorials.CreateMemorial(tile, unit.Name, wasAlly: true, traits.DeathMemorialStrength, team);
            foreach (var beside in grid.GetNeighbors(tile.Axial).Select(n => grid.GetTile(n))
                .Where(t => t != null && t.IsWalkable && !t.IsBlocked && !t.HasMemorial).Take(traits.DeathMemorials - 1).ToList())
                State.Memorials.CreateMemorial(beside, unit.Name, wasAlly: true, traits.DeathMemorialStrength, team);
        }
        else if (necromancer != null && (!unit.IsCardSummon || unit.IsConstruct || unit.TeamId != 0))
            // Normal Necromancer memorial, strength based on unit HP tier
            State.Memorials.CreateMemorial(tile, unit, team);
        else
            left = false;

        if (spiritKill && killer.CreateMemorialOnKill)
        {
            State.Memorials.CreateMemorial(tile, unit.Name, wasAlly: false, MemorialStrength.Solid, team);
            left = true;
        }

        // Grief comes from loss: a death that leaves a memorial moves every Necromancer. A
        // spirit's fall pays its own Necromancer instead (SettleFallen).
        if (left && tile.HasMemorial && !unit.IsSpirit)
            foreach (var u in playerUnits)
                if (u?.Attunement is GriefAttunement grief && u.Stats.IsAlive)
                    grief.OnDeath(tile.Memorial, wasAlly: unit.TeamId == u.TeamId);

        if (spiritKill && killer.DrawOnKillCount > 0 && necromancer?.DeckData != null)
        {
            necromancer.DeckData.Draw(killer.DrawOnKillCount);
            State.OnDrawCards?.Invoke(necromancer);
            State.Log($"[SpiritKill] {killer.Name}'s kill draws {killer.DrawOnKillCount} card(s).");
        }
        schoolAttunementUI?.Refresh();
    }

    private void QueueFallen(Unit unit, TileData tile)
    {
        if (State == null || tile == null)
            return;
        _fallen.Add((unit, tile));
        if (_fallen.Count == 1)
            CallDeferred(nameof(SettleFallen));
    }

    /// <summary>Tells the persistent effects about each death. Deferred, because a death can
    /// happen while an effect walks the unit list, and these answers summon units.</summary>
    private void SettleFallen()
    {
        var batch = _fallen.ToList();
        _fallen.Clear();
        if (State == null || grid == null || currentPhase is CombatPhase.Victory or CombatPhase.Defeat)
            return;

        foreach (var (unit, tile) in batch)
        {
            int mourned = !unit.IsSpirit ? 0
                : unit.Traits is { DeathGrief: > 0 } traits ? traits.DeathGrief : unit.IsDismissed ? 0 : 1;
            if (mourned > 0)
                foreach (var u in playerUnits)
                    if (u?.Attunement is GriefAttunement grief && u.TeamId == unit.SummonerTeamId && u.Stats.IsAlive)
                        grief.GainCharges(mourned);

            // He Still Owes Me: a marked enemy rises for the player.
            if (unit.HasStatus("owed") && CanRise(unit)
                && State.FallenThisTurn.LastOrDefault(f => f.Tile == tile && f.DefinitionId == unit.DefinitionId) is { } owed)
                RaiseFallen(owed, unit.OwedHp, 0);

            foreach (var effect in State.ActiveEffects.ToList())
                if (!effect.IsExpired)
                    effect.OnUnitDied(State, unit, tile);

            if (unit.Traits?.RisesAgain == true)
                State.ActiveEffects.Add(new RiseAgainEffect
                {
                    TurnsRemaining = 99, Owner = Me, Fallen = unit, Tile = tile,
                    OwnerUnit = playerUnits.FirstOrDefault(u => u?.Attunement is GriefAttunement && u.TeamId == unit.SummonerTeamId)
                });
        }
        ReplanRisenWithoutMark();
        RefreshPlayerUnitBar();
        RefreshEnemyRoster();
    }

    private void EnterHallowedGround(Unit unit, TileData tile, MovementKind kind)
    {
        if (CombatSim.Active || unit == null || !unit.Stats.IsAlive || tile?.HasMemorial != true)
            return;
        if (tile.Memorial.Hallowing is { EnterStatus.Length: > 0 } hallow && hallow.OwnerTeam != unit.TeamId)
            unit.ApplyStatus(hallow.EnterStatus, hallow.EnterTurns);
    }

    /// <summary>The start of the player's turn, before memorials age: hallowed ground raises
    /// and heals.</summary>
    private void TickHallowedGround()
    {
        if (State?.Memorials == null || grid == null)
            return;
        foreach (var tile in State.Memorials.GetHallowedTiles())
        {
            if (!tile.HasMemorial || tile.Memorial.Hallowing is not { } hallow)
                continue;
            if (hallow.SpiritRegen > 0 && tile.Occupant is { IsSpirit: true } spirit && spirit.SummonerTeamId == hallow.OwnerTeam)
                NecroEffectUtil.Heal(State, spirit, hallow.SpiritRegen, hallow.OwnerTeam);
            if (hallow.AutoRiseRange > 0)
                NecroEffectUtil.RaiseNear(State, tile.Axial, hallow.AutoRiseRange, hallow.OwnerTeam);
            if (hallow.RiseSelf && NecroEffectUtil.SpawnSpirit(State, "Spirit", tile, hallow.OwnerTeam, 8, 4, 1, tile.Memorial.SourceName) != null)
                State.Memorials.ConsumeMemorial(tile);
        }
    }

    /// <summary>A spirit wall answers the blow it just took.</summary>
    private void SpiritRetaliation(Unit defender, Unit attacker)
    {
        if (defender.Traits is not { } traits || !attacker.Stats.IsAlive || attacker.IsDeathQueued)
            return;
        if (traits.Retaliate > 0)
        {
            combatUI?.AppendActionLog($"{defender.Name} strikes back at {attacker.Name} for {traits.Retaliate}.");
            attacker.ApplyDamage(traits.Retaliate);
        }
    }
}
