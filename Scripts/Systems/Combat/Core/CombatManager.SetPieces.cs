using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.cs  (partial of CombatManager)
//
// Purpose:        An archmage's set piece: three stages on one board.
//                 This file has what all of them share: what happens
//                 when a stage opens, the recovery at a gate, starting
//                 again from a gate, the limit on enemies, and what
//                 the player is told. Each archmage's own rule is in
//                 its own partial file.
//
//                 The gates themselves are the advancing fight's
//                 (CombatManager.Stages.cs), and the gate record is a
//                 scene moment (SceneMoments.Gate).
// Layer:          Combat / runtime
// Collaborators:  SetPieceDefinition.cs (the authored stages),
//                 CombatManager.Stages.cs (opens a gate, then calls
//                   OpenSetPieceStage),
//                 CombatManager.cs (the round end, the round's turn,
//                   the fallen, the defeat),
//                 CombatManager.Moment.cs (records, and redraws),
//                 CombatManager.SetPieces.LongTable.cs (Ondria),
//                 CombatManager.SetPieces.Workshop.cs (Bram),
//                 CombatManager.SetPieces.Layers.cs (Cael),
//                 CombatManager.SetPieces.Practical.cs (Wenna),
//                 CombatManager.SetPieces.Argument.cs (Joren),
//                 CombatManager.SetPieces.Notes.cs (Aurel),
//                 CombatManager.SetPieces.HeartRoots.cs (Hess)
// See:            docs/archmage_set_pieces_v1.md
// ============================================================

/// <summary>One of stage two's three tasks, which stage three remembers: a guest to settle (Ondria), a part or
/// a ward to destroy (Bram, Cael), a paper to pass (Wenna), a stone to quiet (Joren), a lens or a root to
/// destroy (Aurel, Hess).</summary>
public sealed class SetPieceTask
{
    public string Name = "";
    /// <summary>Where it stands. For a guest, the grave: ending a round with a unit here settles it.</summary>
    public Vector2I Site;
    /// <summary>The body on the board, or null.</summary>
    public Unit Unit;
    public bool Done;
}

/// <summary>Where a set piece stands. Part of the fight's record like every other field.</summary>
public sealed class SetPieceState
{
    /// <summary>The archmage's id (SetPieceRegistry). The definition itself is never saved.</summary>
    public string Id = "";
    /// <summary>Rounds ended since the stage opened.</summary>
    public int StageRounds;
    /// <summary>The next quiet moment is where a lost fight starts again.</summary>
    public bool CheckpointDue = true;
    /// <summary>Names not given out yet, in order.</summary>
    public List<string> Names = new();
    /// <summary>Party members who fell. They stand up at the next gate.</summary>
    public List<Unit> Fallen = new();
    /// <summary>The archmage's own named dead. They are not written into the guild's honored dead.</summary>
    public List<Unit> Named = new();
    public List<SetPieceTask> Tasks = new();
    /// <summary>Ondria: the guest who rises when this round ends, or -1.</summary>
    public int Marked = -1;
    /// <summary>The guest to look at first for the next mark.</summary>
    public int NextTask;
    /// <summary>Bram: the device that misfires when this round ends, or null.</summary>
    public Unit MarkedDevice;
    /// <summary>Wenna: the different cards cast this turn, while that paper is open.</summary>
    public List<string> CardsCast = new();
    /// <summary>Wenna: how much her damage has risen in the viva.</summary>
    public int Raised;
    /// <summary>Joren: the tiles lightning strikes when this round ends. The first is the middle one.</summary>
    public List<Vector2I> Storm = new();
    /// <summary>Joren: the tiles the voices changed this round.</summary>
    public List<Vector2I> Ground = new();
    /// <summary>Joren: how many voices have had their round. The next one's place in the order follows from it.</summary>
    public int Voice;
    /// <summary>Joren has fallen, and the voices still speaking have not risen yet.</summary>
    public bool VoicesDue;
    public Vector2I FellAt;
    /// <summary>Aurel: the cards he has marked, by Card.InstanceId, until they are cast.</summary>
    public List<Guid> Noted = new();
    /// <summary>Hess: how far the living ground reaches from each root.</summary>
    public int Ring;
    /// <summary>Hess has been damaged, so she no longer waits.</summary>
    public bool Awake;
}

public partial class CombatManager
{
    private const float StagePanelSeconds = 14f;

    private SetPieceState _setPiece;

    /// <summary>The enemy's turn is over and the round is turning.</summary>
    [NotSaved] private bool _setPieceTurning;
    [NotSaved] private Control _stagePanel;
    [NotSaved] private readonly List<Label3D> _setPieceLabels = new();

    /// <summary>True from the moment the map is made, before there is any state.</summary>
    private static bool SetPieceFight => !string.IsNullOrEmpty(EncounterContextCarrier.Current?.SetPieceId);

    private SetPieceDef SetPieceDefinition => SetPieceRegistry.Get(_setPiece?.Id);

    /// <summary>1 to 3: the stage being fought.</summary>
    private int SetPieceStage => _placeStageNext;
    private bool SetPieceLastStage => _placeStageNext > _placeStageCount;
    private SetPieceStageDef SetPieceStageNow => SetPieceDefinition.Stages[Math.Min(SetPieceStage, 3) - 1];

    /// <summary>A gate that nobody can work or break: the stage's own rule opens it.</summary>
    private bool GateIsHeld(int stage) => _setPiece != null && !grid.PlaceStageHasWinch(stage);

    // ── Setting it up ────────────────────────────────────────────────────

    /// <summary>From InitObjectiveState: a fresh state, or none in an ordinary fight.</summary>
    private void InitSetPiece(EncounterDefinition encounter)
    {
        _setPiece = null;
        _setPieceTurning = false;
        Unit.CardDamageCut = 0;
        SetPieceDef def = SetPieceRegistry.Get(encounter?.SetPieceId);
        if (def == null)
        {
            return;
        }
        _setPiece = new SetPieceState { Id = def.Id, Names = SetPieceNames(def) };
        GD.Print($"[SetPiece] {def.DisplayName}: {_placeStageCount + 1} stages at strength {encounter.DifficultyMult:0.0}.");
    }

    /// <summary>From SpawnAndPlaceEnemies, once the first stage's troops stand.</summary>
    private void BeginSetPiece()
    {
        if (_setPiece == null)
        {
            return;
        }
        NameHonoredDead(enemyUnits);
        ListTasks();
        TellFirstStage();
    }

    /// <summary>With deployment skipped the troops stand before the panels are built.</summary>
    private async void TellFirstStage()
    {
        while (combatUI?.IsBuilt != true)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }
        }
        if (SetPieceStage == 1)
        {
            TellStage(moveCamera: false);
        }
    }

    // ── A gate opens ─────────────────────────────────────────────────────

    /// <summary>True when the stage's own rule says its gate opens now.</summary>
    private bool HeldGateIsDue()
    {
        SetPieceStageDef stage = SetPieceStageNow;
        return _setPiece.Tasks.TrueForAll(g => g.Done) || PapersAreOver()
            || stage.Rounds > 0 && _setPiece.StageRounds >= stage.Rounds;
    }

    /// <summary>From OpenNextPlaceStage: the gate is gone and the ground is open. <paramref name="stage"/> is
    /// the place's stage: 1 is the ground behind the first gate.</summary>
    private void OpenSetPieceStage(int stage)
    {
        SetPieceDef def = SetPieceDefinition;
        // A stage that opens during the enemy's turn does not count what is left of that turn as a round.
        _setPiece.StageRounds = currentPhase == CombatPhase.EnemyTurn && !_setPieceTurning ? -1 : 0;
        _setPiece.CheckpointDue = true;
        EndStorm();
        RecoverAtGate();

        bool last = stage == _placeStageCount;
        if (last && LongTable)
        {
            DismissGuests();
        }
        else if (last)
        {
            RemoveTasks();
        }
        List<string> ids = def.Stages[stage].Units;
        int more = stage == 1 && !Examiner && !Argument ? grid.PlaceStageSites(stage).Count
            : Workshop && TurretWasBuilt ? 2   // the Grand Turret, and room for the second of the two it leaves behind
            : 0;
        MakeRoomFor(ids.Count + more);

        var arrived = new List<Unit>();
        if (stage == 1 && Argument)
        {
            RaiseStones();
        }
        else if (stage == 1 && !Examiner)
        {
            arrived.AddRange(LongTable ? SeatGuests(stage) : SeatTasks());
        }
        else if (Workshop && TurretWasBuilt)
        {
            arrived.Add(StandGrandTurret());
        }
        List<TileData> tiles = PlanEnemyPositions(ids.ConvertAll(UnitRegistry.Get), stage: stage,
            leader: ids.IndexOf(def.ArchmageUnit)) ?? new List<TileData>();
        for (int i = 0; i < ids.Count; i++)
        {
            TileData tile = i < tiles.Count && !tiles[i].IsOccupied ? tiles[i] : FreeTileNear(grid.PlaceStagePost(stage));
            Unit unit = tile == null ? null : SpawnRegistryUnit(ids[i], tile, teamId: 1,
                difficultyMult: EncounterContextCarrier.Current.DifficultyMult, isMidFightSummon: false);
            if (unit == null)
            {
                GD.PushError($"[SetPiece] {ids[i]} found no ground in stage {stage + 1}.");
                continue;
            }
            arrived.Add(unit);
            if (ids[i] == def.ArchmageUnit)
            {
                FaceArchmage(unit);
            }
        }
        NameHonoredDead(arrived);
        PlanArrivals(arrived);
        _placeStageSawEnemy = true;

        if (last && LongTable)
        {
            MarkNextGuest();
        }
        else if (last && Workshop)
        {
            MarkNextDevice();
        }
        else if (!last && HeartRoots)
        {
            PlantRoots();
        }
        ApplyNotes();
        DrawSetPieceMarks();
        RefreshAllUI();
        TellStage(moveCamera: true);
        GD.Print($"[SetPiece] stage {stage + 1} opened on round {roundNumber}: {arrived.Count} arrived, " +
                 $"{enemyUnits.Count(IsValidActor)} enemies stand.");
    }

    /// <summary>The archmage is here: killing them wins, and that is now the fight's objective.</summary>
    private void FaceArchmage(Unit unit)
    {
        SetPieceDef def = SetPieceDefinition;
        unit.Name = def.ArchmageName.ValidateNodeName();
        unit.DisplayName = def.ArchmageName;
        unit.RefreshNameLabel();
        MarkMissionTarget(unit);
        _objective = new CombatObjectiveDef { Kind = CombatObjectiveDef.KindSlay };
        _slayTarget = unit;
        _slayTargetName = def.ArchmageName;
        _slayTargetDown = false;
    }

    /// <summary>AF-4. Those furthest from the party leave first.</summary>
    private void MakeRoomFor(int arriving)
    {
        List<Vector2I> party = PartyPositions();
        List<Unit> standing = enemyUnits.FindAll(IsValidActor);
        int over = standing.Count + arriving - SetPieceRegistry.MostEnemies;
        if (over <= 0)
        {
            return;
        }
        foreach (Unit unit in standing
            .OrderByDescending(u => party.Count == 0 ? 0 : party.Min(p => grid.Distance(p, u.CurrentTile.Axial))).Take(over))
        {
            combatUI?.AppendActionLog($"{ShownName(unit)} falls back and leaves the fight.");
            EnemyLeaves(unit);
        }
    }

    /// <summary>An enemy leaves the board alive: no death, no kill, no trigger.</summary>
    private void EnemyLeaves(Unit unit)
    {
        DropReactionOnDeath(unit);
        ConduitLinkSystem.OnUnitDied(unit);
        if (inspectedEnemyUnit == unit)
        {
            unit.SetSelected(false);
            inspectedEnemyUnit = null;
        }
        if (_hoveredUnit == unit)
        {
            _hoveredUnit = null;
        }
        _posts.Remove(unit);
        _guardedObjects.Remove(unit);
        _setPiece.Named.Remove(unit);
        foreach (SetPieceTask guest in _setPiece.Tasks)
        {
            if (guest.Unit == unit)
            {
                guest.Unit = null;
            }
        }
        unit.CurrentIntent = null;
        unit.LiftFromBoard();
        enemyUnits.Remove(unit);
        State.UnitsInPlay.Remove(unit);
        CombatPresenter.FreeAfterVisuals(unit);
        ApplyEnemyAuras();
        RefreshThreatTiles();
        RefreshEnemyRoster();
    }

    private static string ShownName(Unit unit) =>
        string.IsNullOrEmpty(unit.DisplayName) ? unit.Name.ToString() : unit.DisplayName;

    private TileData FreeTileNear(Vector2I at)
    {
        foreach (var (coord, _) in grid.WalkField(at).OrderBy(p => p.Value).ThenBy(p => p.Key.X).ThenBy(p => p.Key.Y))
        {
            TileData tile = grid.GetTile(coord);
            if (tile.CanEnter(null) && !tile.IsHazardous && tile.TerrainType != TileTerrainType.Water)
            {
                return tile;
            }
        }
        return null;
    }

    // ── Recovery (AF-2) ──────────────────────────────────────────────────

    private static bool IsSetPieceFighter(Unit unit) =>
        !string.IsNullOrEmpty(unit.CompanionId) && !unit.IsStructure && !unit.IsObjectiveWard;

    /// <summary>From PruneList: a party member who fell is kept for the next gate, not freed.</summary>
    private bool KeepFallen(Unit unit)
    {
        if (_setPiece == null || !IsSetPieceFighter(unit))
        {
            return false;
        }
        if (!_setPiece.Fallen.Contains(unit))
        {
            _setPiece.Fallen.Add(unit);
        }
        return true;
    }

    private void RecoverAtGate()
    {
        foreach (Unit unit in playerUnits.ToList())
        {
            if (unit == null || !IsInstanceValid(unit) || unit.IsStructure)
            {
                continue;
            }
            if (!unit.Stats.IsAlive)
            {
                if (KeepFallen(unit))
                {
                    playerUnits.Remove(unit);
                    State.UnitsInPlay.Remove(unit);
                }
                continue;
            }
            unit.Stats.Health = Math.Min(unit.Stats.MaxHealth, unit.Stats.Health + HalfHealth(unit));
            unit.RefreshHealthBar();
        }

        Unit beside = playerUnits.Find(IsPartyUnit);
        var stood = new List<string>();
        foreach (Unit unit in _setPiece.Fallen.ToList())
        {
            TileData tile = FreeTileNear(beside.CurrentTile.Axial);
            if (tile == null)
            {
                GD.PushError($"[SetPiece] no free ground for {unit.Name} to stand up on.");
                continue;
            }
            _setPiece.Fallen.Remove(unit);
            unit.StandUp(tile, HalfHealth(unit));
            HonoredDeadService.Forget(unit);
            if (unit.CompanionId == "wizard")
            {
                playerUnits.Insert(0, unit);
            }
            else
            {
                playerUnits.Add(unit);
            }
            State.UnitsInPlay.Add(unit);
            stood.Add(ShownName(unit));
        }

        foreach (Unit unit in playerUnits)
        {
            if (unit.DeckData != null)
            {
                unit.DeckData.Reshuffle();
            }
        }
        combatUI?.AppendActionLog("The party recovers: everyone standing regains half their full health, and discarded cards go back into the deck."
            + (stood.Count == 0 ? "" : $" {string.Join(" and ", stood)} {(stood.Count == 1 ? "stands" : "stand")} up at half health."));
        RefreshPlayerUnitBar();
        RefreshDeckCounts();
    }

    private static int HalfHealth(Unit unit) => Mathf.CeilToInt(unit.Stats.MaxHealth * 0.5f);

    // ── The round ────────────────────────────────────────────────────────

    /// <summary>The enemy's turn is over: what stands on the board now is how the round ended.</summary>
    private void EndSetPieceRound()
    {
        if (_setPiece == null)
        {
            return;
        }
        _setPieceTurning = true;
        _setPiece.StageRounds++;
        if (SetPieceStage == 2 && LongTable)
        {
            SettleGuests();
        }
    }

    /// <summary>The new round is about to start: a held gate opens, or the archmage's rule takes its step.</summary>
    private void TurnSetPieceRound()
    {
        if (_setPiece == null)
        {
            return;
        }
        CheckPlaceStages();
        if (Argument && SetPieceStage > 1 && (_setPiece.StageRounds > 0 || SetPieceLastStage))
        {
            ChangeGround();   // the landing opens as the round turns, and the ground does not wait for it
        }
        else if (_setPiece.StageRounds > 0)   // not a stage that has just opened
        {
            if (SetPieceStage == 2 && LongTable)
            {
                RaiseFallenGuests();
            }
            else if (SetPieceLastStage && LongTable)
            {
                RaiseMarkedGuest();
            }
            else if (SetPieceLastStage && Workshop)
            {
                TurnDevices();
            }
            else if (SetPieceStage == 2 && HeartRoots)
            {
                TurnLivingGround();
            }
            else if (SetPieceLastStage && HeartRoots)
            {
                FeedHess();
            }
            else if (SetPieceStage == 1 && Argument)
            {
                StrikeStorm();
                if (SetPieceStage == 1)   // the strike may have cleared the ground and opened the gate
                {
                    MarkStorm();
                }
            }
        }
        _setPiece.CardsCast.Clear();
        DrawSetPieceMarks();
        RefreshObjectiveBanner();
        _setPieceTurning = false;
    }

    // ── Tasks that are things to destroy (Bram, Cael, Aurel, Hess) ────────

    private bool LongTable => _setPiece?.Id == "conductor";
    private bool Workshop => _setPiece?.Id == "engineer";
    private bool Layers => _setPiece?.Id == "namer";
    private bool Examiner => _setPiece?.Id == "wenna";
    private bool Argument => _setPiece?.Id == "joren";
    private bool Lenses => _setPiece?.Id == "aurel";
    private bool HeartRoots => _setPiece?.Id == "hess";

    private void ListTasks()
    {
        foreach (SetPieceTaskDef task in SetPieceDefinition.Tasks)
        {
            _setPiece.Tasks.Add(new SetPieceTask { Name = task.Name });
        }
    }

    private List<Unit> SeatTasks()
    {
        var seated = new List<Unit>();
        IReadOnlyList<Vector2I> sites = grid.PlaceStageSites(1);
        for (int i = 0; i < _setPiece.Tasks.Count; i++)
        {
            SetPieceTask task = _setPiece.Tasks[i];
            TileData tile = grid.GetTile(sites[i]).IsOccupied ? FreeTileNear(sites[i]) : grid.GetTile(sites[i]);
            task.Site = tile.Axial;
            task.Unit = SpawnRegistryUnit(SetPieceDefinition.Tasks[i].Unit, tile, teamId: 1,
                difficultyMult: EncounterContextCarrier.Current.DifficultyMult, isMidFightSummon: false);
            task.Unit.Name = task.Name.ValidateNodeName();   // three roots of one kind have to be told apart
            task.Unit.DisplayName = task.Name;
            task.Unit.RefreshNameLabel();
            seated.Add(task.Unit);
        }
        return seated;
    }

    /// <summary>A line about the set piece's own rule: for the player's log, and for a headless run's console.</summary>
    private void SetPieceNews(string line)
    {
        combatUI?.AppendActionLog(line);
        GD.Print($"[SetPiece] round {roundNumber}: {line}");
    }

    /// <summary>From CheckPlaceStages, which runs whenever the fight checks whether it is over. What was destroyed
    /// since is noted, and a rule that hung on it ends.</summary>
    private void NoteWhatFell()
    {
        if (_setPiece == null || LongTable)
        {
            return;
        }
        if (_setPiece.VoicesDue)
        {
            RaiseVoices();
            return;
        }
        if (Argument)   // a stone is worked, never destroyed
        {
            return;
        }
        bool changed = false;
        for (int i = 0; i < _setPiece.Tasks.Count; i++)
        {
            SetPieceTask task = _setPiece.Tasks[i];
            if (task.Done || task.Unit == null || TaskStands(task))
            {
                continue;
            }
            task.Done = true;
            State.Growth?.Wither(task.Unit);   // only a heart-root owns living ground
            task.Unit = null;
            SetPieceNews(SetPieceDefinition.Tasks[i].Broken);
            changed = true;
        }
        if (_setPiece.MarkedDevice != null && !IsValidActor(_setPiece.MarkedDevice))
        {
            _setPiece.MarkedDevice = null;
            ClearTelegraph();
            SetPieceNews("The marked device is destroyed, so nothing misfires this round.");
            changed = true;
        }
        if (changed)
        {
            ApplyNotes();
            DrawSetPieceMarks();
            RefreshObjectiveBanner();
        }
    }

    /// <summary>The last gate opens: what still stands leaves the ground. Its effect stays with the archmage.</summary>
    private void RemoveTasks()
    {
        foreach (SetPieceTask task in _setPiece.Tasks)
        {
            if (TaskStands(task) && !task.Unit.IsMapObject)
            {
                State.Growth?.Wither(task.Unit);
                EnemyLeaves(task.Unit);
            }
        }
    }

    private IEnumerable<(Vector2I At, string Label, string Note)> TaskMarks()
    {
        for (int i = 0; i < _setPiece.Tasks.Count; i++)
        {
            if (!_setPiece.Tasks[i].Done)
            {
                yield return (_setPiece.Tasks[i].Site, "", $"{_setPiece.Tasks[i].Name}. {SetPieceDefinition.Tasks[i].Rule}");
            }
        }
    }

    /// <summary>What "{left}" in a stage's rule becomes: the effect of every task left undone.</summary>
    private string WhatWasLeft()
    {
        if (Workshop && SetPieceLastStage)
        {
            return GrandTurretStats();
        }
        if (Examiner && SetPieceLastStage)
        {
            return VivaRule();
        }
        if (Argument)
        {
            return VoicesLeft();
        }
        if (HeartRoots)
        {
            return RootsLeftRule();
        }
        if (LongTable)   // the guests carry no rule of their own
        {
            return "";
        }
        return string.Join(" ", _setPiece.Tasks.Select((t, i) => t.Done ? "" : SetPieceDefinition.Tasks[i].Rule).Where(t => t.Length > 0));
    }

    // ── What the player is told ──────────────────────────────────────────

    private string SetPieceBanner()
    {
        SetPieceStageDef stage = SetPieceStageNow;
        string line = $"Stage {SetPieceStage} of 3: {stage.Title} · {stage.Goal}";
        if (SetPieceStage == 2)
        {
            int left = stage.Rounds - Math.Max(0, _setPiece.StageRounds);
            line += $" · {_setPiece.Tasks.Count(g => g.Done)} of {_setPiece.Tasks.Count} {SetPieceDefinition.TaskDone} · " +
                (left <= 1 ? "The gate opens when this round ends" : $"The gate opens in {left} rounds");
        }
        else if (SetPieceLastStage)
        {
            if (HostIsGone)
            {
                line += $" · Joren has fallen, {enemyUnits.Count(IsValidActor)} left";
            }
            else if (IsInstanceValid(_slayTarget) && _slayTarget.Stats != null)
            {
                line += $" · {Mathf.Max(0, _slayTarget.Stats.Health)} of {_slayTarget.Stats.MaxHealth} health";
            }
            if (_setPiece.Marked >= 0)
            {
                line += $" · Stand on the marked tile to stop {_setPiece.Tasks[_setPiece.Marked].Name} from rising";
            }
            if (_setPiece.MarkedDevice != null)
            {
                line += $" · The marked {ShownName(_setPiece.MarkedDevice)} misfires when this round ends";
            }
        }
        if (Examiner && SetPieceLastStage)
        {
            line += $" · Her damage has risen by {_setPiece.Raised} of {VivaLimit}";
        }
        if (Argument && _setPiece.Storm.Count > 0)
        {
            line += " · Lightning strikes the marked tiles when this round ends";
        }
        if (Argument && SetPieceStage > 1)
        {
            line += $" · {GroundLine()}";
        }
        if (Lenses && SetPieceLastStage)
        {
            line += MarkedCardsLine();
        }
        if (HeartRoots && SetPieceLastStage)
        {
            line += (!HessWaits(_slayTarget) ? "" : " · Hess does nothing until you damage her")
                + (RootsLeft == 0 ? "" : $" · Roots left: {RootsLeft}, healing her {RootHeal * RootsLeft} each round");
        }
        if (LayerHolds(LayerSpeech))
        {
            line += $" · Cards cast this turn: {State.SpellsCastThisTurn} of {SpeechLimit}";
        }
        return line;
    }

    private void TellStage(bool moveCamera)
    {
        SetPieceDef def = SetPieceDefinition;
        SetPieceStageDef stage = SetPieceStageNow;
        bool allDone = SetPieceLastStage && _setPiece.Tasks.TrueForAll(g => g.Done);
        string line = allDone && stage.LineDone.Length > 0 ? stage.LineDone : stage.Line;
        string rule = allDone && stage.RuleDone.Length > 0 ? stage.RuleDone : stage.Rule;
        rule = rule.Replace("{left}", WhatWasLeft());
        string title = $"Stage {SetPieceStage} of 3: {stage.Title}";
        combatUI?.AppendActionLog($"── {title} ──");
        combatUI?.AppendActionLog($"{def.ArchmageName}: \"{line}\"");
        combatUI?.AppendActionLog(rule);
        RefreshObjectiveBanner();
        if (combatUI == null)
        {
            return;
        }
        ShowStagePanel(title, $"{def.ArchmageName}: \"{line}\"", rule);
        if (moveCamera && grid.GetTileView(grid.PlaceStagePost(SetPieceStage - 1)) is HexTile view)
        {
            // After the turn has moved the camera to the first unit.
            GetTree().CreateTimer(0.5).Timeout += () =>
            {
                if (IsInstanceValid(this) && IsInstanceValid(view))
                {
                    CombatCamera?.FocusOn(view.GlobalPosition);
                }
            };
        }
    }

    /// <summary>The opening panel. It never blocks the board, and goes on a click or after a while.</summary>
    private void ShowStagePanel(string title, string line, string rule)
    {
        CloseStagePanel();
        var panel = new PanelContainer
        {
            Name = "StagePanel",
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.16f,
            AnchorBottom = 0.16f,
            GrowHorizontal = Control.GrowDirection.Both,
            GrowVertical = Control.GrowDirection.End,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        panel.AddThemeStyleboxOverride("panel", UITheme.MakeNoticeStyle(UITheme.Gold));
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);
        void Say(string text, int size, Color color)
        {
            Label label = DialogFit.Wrap(new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore });
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            box.AddChild(label);
        }
        Say(title, UITheme.FontSizeMedium, UITheme.Gold);
        Say(line, UITheme.FontSizeNormal, UITheme.TextSecondary);
        Say(rule, UITheme.FontSizeNormal, UITheme.TextPrimary);
        Say("Click to close", UITheme.FontSizeSmall, UITheme.TextSecondary);
        panel.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true })
            {
                panel.AcceptEvent();
                panel.QueueFree();
            }
        };
        _stagePanel = panel;
        combatUI.AddChild(panel);   // not deferred: the next stage may close it within the same frame
        GetTree().CreateTimer(StagePanelSeconds).Timeout += () =>
        {
            if (IsInstanceValid(panel))
            {
                panel.QueueFree();
            }
        };
    }

    private void CloseStagePanel()
    {
        if (_stagePanel != null && IsInstanceValid(_stagePanel))
        {
            _stagePanel.QueueFree();
        }
        _stagePanel = null;
    }

    /// <summary>Every tile the archmage's rule marks now: where, the label over it (may be empty), and the hover
    /// text.</summary>
    private IEnumerable<(Vector2I At, string Label, string Note)> SetPieceMarks() =>
        LongTable ? GuestMarks() : Examiner ? PaperMarks()
        : Argument && SetPieceStage == 1 ? StormMarks() : SetPieceStage == 2 ? TaskMarks() : Workshop ? DeviceMarks()
        : Enumerable.Empty<(Vector2I, string, string)>();

    /// <summary>Marks on the ground: the graves in stage two, the seat about to be filled in stage three.
    /// Drawn from the state, here and when a saved fight opens.</summary>
    private void DrawSetPieceMarks()
    {
        if (_setPiece == null || grid == null)
        {
            return;
        }
        foreach (Label3D label in _setPieceLabels)
        {
            if (IsInstanceValid(label))
            {
                label.QueueFree();
            }
        }
        _setPieceLabels.Clear();
        HexGridManager.PlaceMarkNotes.Clear();
        _zoneRenderer?.ClearObjectiveZone();

        var marks = new HashSet<Vector2I>();
        foreach (var (at, text, note) in LivingGroundMarks().Concat(SetPieceMarks()))
        {
            marks.Add(at);
            if (grid.GetTile(at) is TileData tile)
            {
                HexGridManager.PlaceMarkNotes[tile] = note;
            }
            if (text.Length > 0 && grid.GetTileView(at) is HexTile view)
            {
                var label = new Label3D
                {
                    Name = "SetPieceMark",
                    Text = text,
                    FontSize = UITheme.Label3DPoi,
                    OutlineSize = UITheme.Label3DOutlineSize,
                    OutlineModulate = UITheme.Label3DOutline,
                    Modulate = UITheme.Gold,
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true,
                    PixelSize = 0.02f,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                    Position = new Vector3(0f, 0.7f, 0f),
                };
                view.AddChild(label);   // not deferred: a mark can be drawn and cleared within one frame
                _setPieceLabels.Add(label);
            }
        }
        _zoneRenderer?.ShowObjectiveZone(marks, grid);
    }

    // ── Starting again (AF-3) ────────────────────────────────────────────

    /// <summary>After a record: the first one a stage gives is where a lost fight starts again.</summary>
    private void KeepSetPieceGate()
    {
        if (_setPiece?.CheckpointDue != true || !FightIsQuiet)
        {
            return;
        }
        _setPiece.CheckpointDue = false;   // the record itself must not ask for another
        if (!RecordMoment())
        {
            _setPiece.CheckpointDue = true;
            return;
        }
        SceneMoments.KeepGate();
        GD.Print($"[SetPiece] stage {SetPieceStage} kept: a lost fight starts again here.");
    }

    /// <summary>From DeclareDefeat, before anything is settled. False when there is nowhere to start again.</summary>
    private bool OfferGateRestart()
    {
        if (_setPiece == null || SceneMoments.Gate == null || combatUI == null)
        {
            return false;
        }
#if DEBUG
        if (HeadlessCombat.Active)
        {
            return RestartHeadless();
        }
#endif
        CloseStagePanel();
        var dialog = new AcceptDialog
        {
            Title = "Your party has fallen",
            OkButtonText = SetPieceStage == 1 ? "Start the fight again" : "Start again from the gate",
            DialogCloseOnEscape = false,
        };
        dialog.AddChild(DialogFit.Wrap(new Label
        {
            Text = (SetPieceStage == 1
                    ? "You can start this fight again. "
                    : "You can start again from the last gate. Everyone will be as they were when it opened. ")
                + "It costs nothing, as often as you like.\n\n"
                + "If you leave, the fight is lost and you gain no rewards. No Anchor is spent. Next time you fight it from the beginning.",
        }));
        Button leave = dialog.AddButton("Leave the fight");
        leave.Pressed += () =>
        {
            dialog.QueueFree();
            SettleDefeat();
        };
        dialog.Confirmed += () =>
        {
            dialog.QueueFree();
            SceneMoments.RestartFromGate(GetTree());
        };
        dialog.Canceled += () => dialog.CallDeferred(Window.MethodName.PopupCentered);   // it must be answered
        DialogFit.Popup(this, dialog);
        return true;
    }
}
