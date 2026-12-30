#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.Headless.cs
//
// Purpose:        Drive the actual turn loop and record player decisions.
// Layer:          Debug tools
// Collaborators:  HeadlessCombat, CombatManager.Playtest.cs
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class CombatManager
{
    private readonly List<object> _playActions = new();
    private readonly List<object> _playRounds = new();
    private List<Unit> _fieldDeployment;
    private int _playedRound;
    private int _idleRounds;
    private int _reflexAttempts;

    // Where the player of this file stands inside a round, so a reloaded fight goes on from there.
    private List<Unit> _playParty;
    private List<Unit> _playOrder;
    private HashSet<Vector2I> _playUsed;
    private int _playTurn, _playStep, _playBefore;
    private bool _playInRound;
    [NotSaved] private bool _playLeft;   // this scene was left for a reload, and its loop stops
    [NotSaved] private bool _playReopened;
    private string PlayStyle => HeadlessCombat.Case.Approach;
    private bool PlayFinished => HeadlessCombat.Result != null;
    private static Vector2I PlayPosition(Unit unit) => unit.CurrentTile.Axial;
    private int PlayDistance(Unit a, Unit b) => grid.Distance(PlayPosition(a), PlayPosition(b));
    private int PlayHealth(Unit unit) => IsValidActor(unit) ? unit.Stats.Health : 0;
    private List<Unit> PlayFoes() => enemyUnits.Where(u => IsValidActor(u) && !u.IsStructure).ToList();
    private List<Unit> PlayParty() => playerUnits.Where(u => IsValidActor(u) && IsPartyUnit(u)).ToList();
    private List<Unit> PlayObjects(string kind) => fieldObjects.Where(u => IsValidActor(u) && u.MapObjectKind == kind).ToList();

    private void PlayEvent(string action, Unit actor, Unit target = null, int value = 0, string detail = "")
    {
        _playActions.Add(new
        {
            round = _playedRound, action, actor = actor.CompanionId, at = actor.CurrentTile?.Axial.ToString(),
            target = target?.Name.ToString(), value, detail
        });
    }

    private async Task PlayFrame()
    {
        if (!PriorityWindowOpen)
            _reflexAttempts = 0;
        else if (!_priorityPassed && (++_reflexAttempts > 3 || !PlayReflex()))
            OnPriorityPassPressed();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    // A start of round effect can open priority before any hero acts.
    private async Task WaitForPlayStack()
    {
        int frames = 0;
        while (!PlayFinished && (_triggerDrainRunning || PriorityWindowOpen))
        {
            if (++frames > 1200)
                throw new TimeoutException($"The trigger stack stalled on round {roundNumber}.");
            await PlayFrame();
        }
    }

    private static object PlaySnapshot(Unit unit) => new
    {
        id = unit.CompanionId, type = unit.DefinitionId, name = unit.Name.ToString(),
        hp = unit.Stats.Health, at = unit.CurrentTile?.Axial.ToString(),
        hand = unit.DeckData?.Hand.Select(c => c.BlueprintId).ToArray()
    };

    /// <summary>With FA_MOMENTS set, save the fight here. With "reload", also close it and open it again: the
    /// new scene's player goes on from this point, and this one stops.</summary>
    private async Task PlayMoment()
    {
        if (PlayFinished)
            return;
        if (_setPiece?.CheckpointDue == true)
        {
            for (int i = 0; i < 30 && !FightIsQuiet; i++)
                await PlayFrame();
            KeepSetPieceGate();   // a set piece is kept at each gate in every run
        }
        if (HeadlessCombat.Moments.Length == 0)
            return;
        for (int i = 0; i < 30 && !FightIsQuiet; i++)
            await PlayFrame();
        if (!FightIsQuiet)
            return;
        RecordMoment();
        if (_momentFailed)
            throw new InvalidOperationException("The fight could not be recorded.");
        if (HeadlessCombat.Moments != "reload")
            return;
        _playLeft = true;
        HeadlessCombat.Reopen(GetTree());
    }

    /// <summary>A fight put back and recorded again must give the same record.</summary>
    private void CheckReopened()
    {
        SceneMoment was = SceneMoments.Current;
        RecordMoment();
        if (SceneMoments.Current != was)
            throw new InvalidOperationException("The reopened fight differs: "
                + HeadlessCombat.FirstDifference(was.State, SceneMoments.Current.State));
    }

    // Deliberate stress case. The standard sequence never moves deployed units.
    private void PlayCloseStart(List<Unit> party)
    {
        IEnumerable<Unit> enemies = PlayFoes().OrderBy(u => u.FieldProfile is "beast_direboar" or "frost_tusk" or
            "cinder_charger" or "bolt_sentry" or "basalt_spitter" or "archive_ward" or "joren_fires_argument" ? 0 : 1);
        List<Unit> units = party.Concat(enemies).ToList();
        Vector2I[] spots = { new(6, 0), new(7, 1), new(9, 0), new(9, -1), new(8, -1) };
        if (units.Count > spots.Length)
            throw new InvalidOperationException("Close start requires at most three enemies.");
        foreach (Unit unit in units)
            unit.LiftFromBoard();
        for (int i = 0; i < units.Count; i++)
        {
            TileData tile = grid.GetTile(spots[i]);
            if (tile == null || !tile.CanEnter(units[i]))
                throw new InvalidOperationException($"Blocked test tile {spots[i]}.");
            units[i].PlaceOnTile(tile);
            units[i].Visible = true;
        }
        PlanAllEnemyIntents();
    }

    // A map prop can occupy a spawn slot. Use the normal deployment zone
    // and leave the prop in place. Never move a delayed arrival onto the board.
    private void PlaceTestParty()
    {
        // Keep the deployed roster even if opening hazards kill a hero
        // before the first action. PlayParty still chooses only live actors.
        _fieldDeployment = playerUnits.Where(IsPartyUnit).ToList();
        foreach (Unit unit in _fieldDeployment)
        {
            if (unit.CurrentTile != null || unit.IsAwaitingArrival)
                continue;
            Vector2I start = originalDeployCoords[unit];
            TileData tile = playerDeployCoords.Select(p => grid.GetTile(p))
                .Where(t => t != null && t.CanEnter(unit))
                .OrderBy(t => t.IsHazardous).ThenBy(t => grid.Distance(t.Axial, start))
                .ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y)
                .FirstOrDefault();
            if (tile == null)
                throw new InvalidOperationException($"No deployment tile for {unit.CompanionId} at {start}.");
            unit.PlaceOnTile(tile);
            if (unit.Stats.IsAlive && unit.CurrentTile != tile)
                throw new InvalidOperationException($"Deployment failed for {unit.CompanionId} at {tile.Axial}.");
            HeadlessCombat.RecordFieldEvent("deploy", $"{unit.CompanionId} moved from {start} to {tile.Axial}");
        }
    }

    private async void RunHeadlessFight()
    {
        StartPlayLedger();
        try
        {
            CombatCase test = HeadlessCombat.Case;
            while (SceneTransition.IsTransitioning)
                await PlayFrame();
            Engine.TimeScale = 7;
            if (_activeChoice?.Source == "OpeningSculpt")
                OnChoiceCancelled();
            if (ReachActive || CaptureActive || _objective?.Kind == CombatObjectiveDef.KindHoldZone)
                EnsureObjectiveZone();

            if (_playReopened)
                CheckReopened();
            string encounter = EncounterContextCarrier.Current?.Id;
            bool campaign = HeadlessCombat.OnCampaign;
            if (!_playReopened)
                _playParty = campaign ? _fieldDeployment : PlayParty();
            List<Unit> party = _playParty;
            bool pool = test.Pool != null;
            if (!_playReopened && ((!campaign && !pool && (EncounterDirector.ActiveId != test.Map || grid.MapSeed != test.Seed)) ||
                (pool && (encounter != HeadlessCombat.PoolEncounterId || !string.IsNullOrEmpty(EncounterDirector.ActiveId) ||
                    grid.MapSeed != test.Seed)) ||
                party?.Count != 2 || party[0].CompanionId != "wizard" || party[0].School.ToString() != test.School ||
                party[1].CompanionId != (campaign ? HeadlessCombat.Ally.Id : test.Companion) ||
                !Mathf.IsEqualApprox(ScenarioEnemyMult(), test.Difficulty)))
                throw new InvalidOperationException("The actual deployment differs from the requested setup.");
            if (!_playReopened && test.Attrition && test.WizardStart > 0 &&
                (party[0].Stats.Health != test.WizardStart || party[1].Stats.Health != test.CompanionStart))
                throw new InvalidOperationException("Expedition HP did not carry into deployment.");
            if (PlayStyle == "close" && !_playReopened)
                PlayCloseStart(party);
            if (test.Drill == "necromancer" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunNecromancerDrill();
            }
            if (test.Drill == "adept" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunAdeptDrill();
            }
            if (test.Drill == "tinker" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunTinkerDrill();
            }
            if (test.Drill == "druid" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunDruidDrill();
            }
            if (test.Drill == "elementalist" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunElementalistDrill();
            }
            if (test.Drill == "seats" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunSeatDrill();
            }
            if (test.Drill == "set_piece")
            {
                await WaitForPlayStack();
                if (_playReopened)
                    await CheckSetPieceRestart();
                else
                    await RunSetPieceDrill();
                if (_playLeft)
                    return;
            }
            if (test.Drill is "arcanist" or "chronomancer" && !_playReopened)
            {
                await WaitForPlayStack();
                await RunArcaneTimeDrill();
            }

            while (!PlayFinished && roundNumber <= test.RoundLimit)
            {
                if (currentPhase != CombatPhase.PlayerTurn)
                    throw new InvalidOperationException($"Unexpected combat phase {currentPhase}.");
                if (!_playInRound)
                {
                    await WaitForPlayStack();
                    if (PlayFinished)
                        break;
                    _playedRound = roundNumber;
                    PlayLedgerRound();
                    _playRounds.Add(new
                    {
                        round = roundNumber, banner = ObjectiveBannerText(),
                        party = PlayParty().Select(PlaySnapshot).ToArray(),
                        foes = PlayFoes().Select(PlaySnapshot).ToArray(),
                        breaches = _breaches, capture = _captureRounds, caches = _cachesOut, stage = _placeStageNext
                    });
                    _playBefore = _playActions.Count;
                    _playInRound = true;
                    await PlayMoment();
                    if (_playLeft)
                        return;
                }
                await PlayRound();
                if (_playLeft)
                    return;
                await WaitForPlayStack();
                _playInRound = false;
                _idleRounds = _playActions.Count == _playBefore ? _idleRounds + 1 : 0;
                if (PlayFinished)
                    break;
                _playOpen.Clear();
                await PlayEndTurn();
            }
            await PlayFrame();
            PlayLedgerRound();
            CombatOutcome result = HeadlessCombat.Result;
            if (HeadlessCombat.Completions != (result == null ? 0 : 1))
                throw new InvalidOperationException($"Unexpected completion count {HeadlessCombat.Completions}.");

            if (test.Attrition && result?.Result == CombatResult.Victory &&
                PlayHealth(party[0]) > 0 && PlayHealth(party[1]) > 0)
            {
                Companion saved = SaveManager.ActiveSave.Companions.Single(c => c.Id == test.Companion);
                if (PlayerSession.WizardExpeditionHP != party[0].Stats.Health ||
                    saved.ExpeditionHP != party[1].Stats.Health)
                    throw new InvalidOperationException("Victory did not store expedition HP.");
            }

            var report = new
            {
                encounter, encounterName = EncounterContextCarrier.Current?.DisplayName, fieldCompanion = campaign ? HeadlessCombat.Ally.Id : test.Companion, recipe = grid.MapRecipeId, template = EncounterDirector.ActiveId,
                mapSeed = grid.MapSeed, shuffleSeed = HeadlessCombat.FieldShuffle,
                layout = grid.ActiveFightId, objective = result?.ObjectiveKind ?? _objective?.Kind ?? EncounterDirector.Active?.Objective.Kind,
                outcome = result?.Result.ToString() ?? "Limit", reason = result?.EndKind.ToString() ?? "RoundLimit",
                rounds = _playedRound, completions = HeadlessCombat.Completions, moves = _playtestMoves,
                wizardHp = PlayHealth(party[0]), companionHp = PlayHealth(party[1]),
                kills = _outcomeEnemiesKilled, left = CountEnemiesLeft(), breaches = _breaches,
                capture = _captureRounds, caches = _cachesOut, exits = _leftThrough.Count,
                actions = _playActions, turns = _playRounds, sources = PlaySourceRows(), enemies = PlayFoeRows()
            };
            if (campaign)
            {
                HeadlessCombat.NotePartyHealth(report.wizardHp, report.companionHp);
                HeadlessCombat.RecordBattle(report, result);
            }
            else
                HeadlessCombat.Finish(GetTree(), report);
        }
        catch (Exception error)
        {
            HeadlessCombat.Fail(GetTree(), error);
        }
        finally
        {
            StopPlayLedger();
        }
    }
}
#endif
