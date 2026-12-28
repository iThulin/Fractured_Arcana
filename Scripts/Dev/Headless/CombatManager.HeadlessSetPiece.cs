#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.HeadlessSetPiece.cs
//
// Purpose:        How the headless player plays a set piece, and a
//                 drill of its rules: recovery at a gate, the graves,
//                 the held gate, starting again after a defeat, the
//                 marked seat, and the archmage's fall. A case asks
//                 for the drill with "drill": "set_piece".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, CombatManager.SetPieces.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck),
//                 tools/combat_playtest (suite "set_piece")
// See:            docs/archmage_set_pieces_v1.md section 5
// ============================================================

public partial class CombatManager
{
    /// <summary>What the gate held, kept over the scene change the drill makes.</summary>
    private static string _drillGate;
    private static int _drillDead;
    private static int _drillPassed;

    private bool PlaySetPiece => _setPiece != null && !PlayClearing;

    /// <summary>Stage two: each party member goes to a grave of their own and stays on it.</summary>
    private IEnumerable<Vector2I> PlayGraves(Unit unit)
    {
        List<Vector2I> graves = GuestMarks().Select(m => m.At).ToList();
        foreach (Unit member in PlayParty())
        {
            if (graves.Count == 0)
            {
                break;
            }
            Vector2I nearest = graves.OrderBy(g => grid.Distance(g, PlayPosition(member))).ThenBy(g => g.X).First();
            if (member == unit)
            {
                return new[] { nearest };
            }
            graves.Remove(nearest);
        }
        return PlayFoes().Select(PlayPosition);
    }

    /// <summary>End the turn and wait for the next one, or for the fight to end.</summary>
    private async Task PlayEndTurn()
    {
        int was = roundNumber;
        OnEndTurnPressed();
        if (_endTurnConfirmPending)
            OnEndTurnPressed();
        int frames = 0;
        while (!PlayFinished && !_playLeft && (roundNumber == was || currentPhase != CombatPhase.PlayerTurn ||
            enemyPhaseRunning || _triggerDrainRunning || PriorityWindowOpen))
        {
            if (++frames > 1200)
                throw new TimeoutException($"Turn {was} stalled in {currentPhase}.");
            await PlayFrame();
        }
        await PlayFrame();
    }

    /// <summary>From OfferGateRestart. Only the drill starts again: every other case reports the defeat.</summary>
    private bool RestartHeadless()
    {
        if (HeadlessCombat.Case.Drill != "set_piece" || _playReopened)
            return false;
        _playLeft = true;
        return SceneMoments.RestartFromGate(GetTree());
    }

    private string SetPieceSummary() =>
        string.Join(" | ", playerUnits.Concat(enemyUnits).Where(IsValidActor).Select(u =>
            $"{ShownName(u)} {u.Stats.Health}/{u.Stats.MaxHealth} {u.CurrentTile.Axial} {u.DeckData?.Hand.Count}"))
        + $" round {roundNumber} stage {SetPieceStage} anchors {TimelineAnchors.Left(SaveManager.ActiveSave)}";

    private async Task SetPieceSettle()
    {
        for (int i = 0; i < 8; i++)
            await PlayFrame();
        await WaitForPlayStack();
    }

    private void SetPieceHeal()
    {
        foreach (Unit unit in PlayParty())
            unit.Stats.Health = unit.Stats.MaxHealth;
    }

    private void FinishSetPieceChecks()
    {
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException($"{_drillFailures.Count} drill checks failed: {string.Join("; ", _drillFailures)}");
        _drillPassed += _drillChecks;
        GD.Print($"[Drill] {_drillPassed} checks passed.");
    }

    private async Task RunSetPieceDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        await PlayMoment();
        DrillCheck("The fight's start is kept", SceneMoments.Gate != null, SceneMoments.Gate == null ? "nothing" : "a record");
        DrillEqual("Enemies at the porch", 4, PlayFoes().Count);
        DrillCheck("The gate to the choir is held shut", _placeGatePieces[2].Count > 0 && _placeGatePieces[2].TrueForAll(p => p.IsInvulnerable),
            $"{_placeGatePieces[2].Count} pieces");
        var names = new HashSet<string>(_setPiece.Named.Select(ShownName));
        DrillEqual("Different names at the porch", 3, names.Count);
        int dead = SaveManager.ActiveSave.HonoredDead.Count(r => r.CompanionId.Length > 0 || names.Contains(r.Name));

        // Recovery at the first gate.
        SelectUnit(hero);
        hero.DeckData.Discard(hero.DeckData.Hand[0]);
        hero.DeckData.Discard(hero.DeckData.Hand[0]);
        hero.Stats.Health = 1;
        friend.ApplyStatus("weakened", 3);
        friend.KillFromEffect();
        await SetPieceSettle();
        DrillCheck("The fallen companion is kept", _setPiece.Fallen.Contains(friend) && IsInstanceValid(friend), $"{_setPiece.Fallen.Count} fallen");
        foreach (Unit foe in PlayFoes())
            foe.KillFromEffect();
        await SetPieceSettle();
        DrillEqual("Clearing the porch opens stage", 2, SetPieceStage);
        DrillEqual("Wizard health after the gate", 1 + HalfHealth(hero), hero.Stats.Health);
        DrillCheck("The companion stands up at half health", IsValidActor(friend) && friend.Stats.Health == HalfHealth(friend)
            && playerUnits.Contains(friend) && State.UnitsInPlay.Contains(friend) && !friend.HasStatus("weakened") && friend.Visible,
            $"{friend.Stats.Health} health");
        DrillEqual("Cards left in the discard pile", 0, hero.DeckData.DiscardPile.Count);
        DrillEqual("Enemies at the long table", 4, PlayFoes().Count);
        names.UnionWith(_setPiece.Named.Where(IsValidActor).Select(ShownName));
        DrillEqual("Different names in two stages", 6, names.Count);
        DrillCheck("Every guest starts on a grave", _setPiece.Guests.Count == 3
            && _setPiece.Guests.TrueForAll(g => GuestStands(g) && g.Unit.CurrentTile.Axial == g.Site), $"{_setPiece.Guests.Count} guests");
        DrillEqual("Records of the archmage's dead and of anyone who stood up", dead,
            SaveManager.ActiveSave.HonoredDead.Count(r => r.CompanionId.Length > 0 || names.Contains(r.Name)));

        await PlayMoment();
        DrillEqual("Stage kept at the gate", 0, _setPiece.CheckpointDue ? 1 : 0);
        _drillGate = SetPieceSummary();
        _drillDead = SaveManager.ActiveSave.HonoredDead.Count;

        // The held gate, and a guest who will not stay down.
        Unit piece = _placeGatePieces[2][0];
        int health = piece.Stats.Health;
        piece.ApplyDamage(99);
        DrillEqual("Health of the held gate after 99 damage", health, piece.Stats.Health);
        SetPieceHeal();
        foreach (Unit foe in PlayFoes())
            foe.KillFromEffect();
        await SetPieceSettle();
        DrillEqual("With every enemy down the held gate leaves the stage at", 2, SetPieceStage);
        DrillCheck("and the fight is not won", !PlayFinished && currentPhase == CombatPhase.PlayerTurn, currentPhase.ToString());
        hero.PlaceOnTile(grid.GetTile(_setPiece.Guests[0].Site));
        await PlayEndTurn();
        DrillCheck("Ending the round on a grave settles that guest", _setPiece.Guests[0].Settled && !GuestStands(_setPiece.Guests[0]),
            $"{_setPiece.Guests.Count(g => g.Settled)} settled");
        DrillCheck("The other two rise at full health with their names", _setPiece.Guests.Skip(1).All(g => GuestStands(g)
            && g.Unit.Stats.Health == g.Unit.Stats.MaxHealth && ShownName(g.Unit).StartsWith(g.Name)), $"{PlayFoes().Count} stand");
        FinishSetPieceChecks();

        // Defeat. The fight must open again as it stood at the gate (CheckSetPieceRestart).
        foreach (Unit unit in playerUnits.Where(IsValidActor).ToList())
            unit.KillFromEffect();
        for (int i = 0; i < 600 && !_playLeft; i++)
            await PlayFrame();
        if (!_playLeft)
            throw new InvalidOperationException("The defeat did not offer the gate.");
    }

    /// <summary>In the scene that opened again.</summary>
    private async Task CheckSetPieceRestart()
    {
        string now = SetPieceSummary();
        DrillCheck("The fight starts again as it stood at the gate", now == _drillGate, now == _drillGate ? "the same" : $"{_drillGate} became {now}");
        DrillEqual("Honored dead after starting again", _drillDead, SaveManager.ActiveSave.HonoredDead.Count);
        DrillCheck("The gate is still kept", SceneMoments.Gate != null, "kept");
        await SetPieceSettle();

        // Five rounds with one guest settled.
        List<Unit> party = PlayParty();
        for (int round = 1; round <= 5; round++)
        {
            DrillEqual($"Stage in round {round} of the long table", 2, SetPieceStage);
            foreach (Unit foe in PlayFoes())
                foe.KillFromEffect();
            await SetPieceSettle();
            SetPieceHeal();
            if (round == 1)
                party[0].PlaceOnTile(grid.GetTile(_setPiece.Guests[0].Site));
            await PlayEndTurn();
        }
        DrillEqual("Stage after five rounds", 3, SetPieceStage);
        DrillEqual("Enemies in the choir", 3, PlayFoes().Count);
        DrillCheck("Ondria is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        DrillEqual("Guest marked as the choir opens", 1, _setPiece.Marked);
        DrillCheck("The seat is marked on the ground", grid.TelegraphedTiles.Contains(SeatOf(1)), $"{grid.TelegraphedTiles.Count} tiles");

        SetPieceHeal();
        Vector2I seat = SeatOf(1);
        foreach (Unit unit in PlayParty().Where(u => PlayPosition(u) == seat))
            unit.PlaceOnTile(FreeTileNear(seat));
        int stood = PlayFoes().Count;
        bool blocked = false;
        await PlayEndTurn();
        blocked = grid.GetTile(seat).Occupant is Unit on && on != _setPiece.Guests[1].Unit;
        DrillCheck("The guest nobody settled rises at half health", blocked || GuestStands(_setPiece.Guests[1])
            && _setPiece.Guests[1].Unit.Stats.Health <= HalfHealth(_setPiece.Guests[1].Unit) && PlayFoes().Count == stood + 1,
            blocked ? "someone stood there" : $"{PlayHealth(_setPiece.Guests[1].Unit)} health");
        SetPieceHeal();
        await PlayEndTurn();
        DrillEqual("Guest marked two rounds later", 2, _setPiece.Marked);
        SetPieceHeal();
        Vector2I next = SeatOf(2);
        TileData chair = grid.GetTile(next);
        if (chair.Occupant is Unit there && !playerUnits.Contains(there))
            there.PlaceOnTile(FreeTileNear(next));
        Unit guard = PlayParty().First();
        guard.PlaceOnTile(chair);
        guard.IsInvulnerable = true;
        await PlayEndTurn();
        guard.IsInvulnerable = false;
        DrillCheck("Nobody rises on a tile someone stands on", !GuestStands(_setPiece.Guests[2]), $"{PlayFoes().Count} stand");
        FinishSetPieceChecks();
        // The player of this file ends it, so the case also reports a fight won by her fall.
        SetPieceHeal();
        _slayTarget.Stats.Health = 1;
    }
}
#endif
