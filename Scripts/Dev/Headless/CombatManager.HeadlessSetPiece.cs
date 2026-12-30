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

    /// <summary>Stage two: each party member goes to a marked tile of their own: a grave to stand on, or a part or a
    /// ward to destroy.</summary>
    private IEnumerable<Vector2I> PlayGraves(Unit unit)
    {
        List<Vector2I> graves = SetPieceMarks().Select(m => m.At).ToList();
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
        if (!LongTable)
        {
            await PlayMoment();
            if (Workshop)
                await RunWorkshopDrill();
            else if (Examiner)
                await RunPracticalDrill();
            else if (Argument)
                await RunArgumentDrill();
            else if (Lenses)
                await RunNotesDrill();
            else if (HeartRoots)
                await RunHeartRootsDrill();
            else
                await RunLayersDrill();
            FinishSetPieceChecks();
            // The player of this file ends it, so the case also reports a fight won by the archmage's fall.
            SetPieceHeal();
            if (Argument)
            {
                foreach (Unit foe in PlayFoes())
                {
                    foe.Stats.Health = 1;
                    foe.Stats.Armor = 0;
                }
                return;
            }
            _slayTarget.Stats.Health = 1;
            return;
        }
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
        DrillCheck("Every guest starts on a grave", _setPiece.Tasks.Count == 3
            && _setPiece.Tasks.TrueForAll(g => TaskStands(g) && g.Unit.CurrentTile.Axial == g.Site), $"{_setPiece.Tasks.Count} guests");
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
        hero.PlaceOnTile(grid.GetTile(_setPiece.Tasks[0].Site));
        await PlayEndTurn();
        DrillCheck("Ending the round on a grave settles that guest", _setPiece.Tasks[0].Done && !TaskStands(_setPiece.Tasks[0]),
            $"{_setPiece.Tasks.Count(g => g.Done)} settled");
        DrillCheck("The other two rise at full health with their names", _setPiece.Tasks.Skip(1).All(g => TaskStands(g)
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

    private async Task SetPieceFell(params Unit[] units)
    {
        foreach (Unit unit in units)
            unit.KillFromEffect();
        await SetPieceSettle();
    }

    /// <summary>Ends stage two with whatever is still standing: the fifth round ends.</summary>
    private async Task SetPieceTimeRunsOut()
    {
        _setPiece.StageRounds = SetPieceStageNow.Rounds - 1;
        SetPieceHeal();
        DrillEqual("Stage before the fifth round ends", 2, SetPieceStage);
        await PlayEndTurn();
        DrillEqual("Stage after the fifth round", 3, SetPieceStage);
    }

    private async Task OpenStageTwo()
    {
        await SetPieceFell(PlayFoes().ToArray());
        DrillEqual("Clearing the approach opens stage", 2, SetPieceStage);
        DrillCheck("Three tasks stand on the marked ground", _setPiece.Tasks.Count == 3 && _setPiece.Tasks.TrueForAll(t => TaskStands(t)
            && t.Unit.CurrentTile.Axial == t.Site && t.Unit.AttackDamage == 0), $"{_setPiece.Tasks.Count} tasks");
        DrillCheck("The last gate is held shut", _placeGatePieces[2].Count > 0 && _placeGatePieces[2].TrueForAll(p => p.IsInvulnerable),
            $"{_placeGatePieces[2].Count} pieces");
        await SetPieceFell(PlayFoes().Where(u => !_setPiece.Tasks.Exists(t => t.Unit == u)).ToArray());
        DrillEqual("With only the tasks standing the stage is", 2, SetPieceStage);
    }

    /// <summary>Bram: a destroyed barrel, the turret that stands without it, and one misfire.</summary>
    private async Task RunWorkshopDrill()
    {
        await OpenStageTwo();
        await SetPieceFell(_setPiece.Tasks[BarrelPart].Unit);
        DrillCheck("Only the barrel is destroyed", !PartLeft(BarrelPart) && PartLeft(FramePart) && PartLeft(BoilerPart), $"{_setPiece.Tasks.Count(t => t.Done)} destroyed");
        await SetPieceTimeRunsOut();
        UnitDefinition whole = UnitRegistry.Get(GrandTurretUnit);
        Unit turret = enemyUnits.Find(u => IsValidActor(u) && u.DefinitionId == GrandTurretUnit);
        DrillCheck("The Grand Turret stands on its pad", turret != null && turret.CurrentTile.Axial == grid.PlaceStageSites(2)[0], turret?.Name ?? "nothing");
        DrillEqual("Its range without the barrel", whole.AttackRange - BarrelRange, turret.AttackRange);
        DrillEqual("Its armor with the frame", whole.Armor, turret.Stats.Armor);
        DrillEqual("Its damage with the boiler", whole.AttackDamage, turret.AttackDamage);
        DrillCheck("No part is left on the board", _setPiece.Tasks.TrueForAll(t => !TaskStands(t)), $"{PlayFoes().Count} enemies");
        DrillCheck("Bram is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);

        Unit device = _setPiece.MarkedDevice;
        DrillCheck("A device is marked as the stage opens", IsDevice(device) && MisfireTiles(device).TrueForAll(grid.TelegraphedTiles.Contains), device?.Name ?? "nothing");
        SetPieceHeal();
        int health = device.Stats.Health + device.Stats.Armor + device.Stats.Shield;
        await PlayEndTurn();
        DrillCheck("It misfires on itself too", device.Stats.Health + device.Stats.Armor + device.Stats.Shield < health, $"{health} before, {device.Stats.Health} health now");
        DrillCheck("The round after has no mark", _setPiece.MarkedDevice == null && grid.TelegraphedTiles.Count == 0, $"{grid.TelegraphedTiles.Count} tiles");
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("The next round has one", IsDevice(_setPiece.MarkedDevice), _setPiece.MarkedDevice?.Name ?? "nothing");
        await SetPieceFell(_setPiece.MarkedDevice);
        DrillCheck("Destroying the marked device stops the misfire", _setPiece.MarkedDevice == null && grid.TelegraphedTiles.Count == 0, $"{grid.TelegraphedTiles.Count} tiles");
    }

    /// <summary>One real move, through the same call a click makes. Returns the health it cost.</summary>
    private int LayerMoveCost(Unit unit)
    {
        SelectUnit(unit);
        unit.Stats.Health = unit.Stats.MaxHealth;
        unit.CurrentActionPoints = unit.MaxActionPoints;
        Vector2I at = PlayPosition(unit);
        Vector2I to = grid.GetReachableTilesWithCost(unit).Keys.Where(t => t != at && !grid.GetTile(t).IsHazardous && ZoneOfControlCostTo(unit, t) == 0)
            .OrderBy(t => grid.Distance(at, t)).First();
        TryMoveSelectedUnit(grid.GetTileView(to));
        if (PlayPosition(unit) == at)
            throw new InvalidOperationException("The drill's move was refused.");
        return unit.Stats.MaxHealth - unit.Stats.Health;
    }

    /// <summary>Cael: each ward's rule from the first round, and which of them the duel keeps.</summary>
    private async Task RunLayersDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        DrillEqual("Health a move costs in stage one", MotionDamage, LayerMoveCost(hero));

        var (foe, beside) = PlayFoes().SelectMany(f => grid.GetNeighbors(PlayPosition(f)).Select(n => (f, grid.GetTile(n))))
            .First(p => p.Item2 != null && p.Item2.IsWalkable && !p.Item2.IsBlocked && !p.Item2.IsOccupied);
        friend.PlaceOnTile(beside);
        friend.Stats.Health = friend.Stats.MaxHealth;
        friend.Stats.Armor = 0;
        foe.ApplyDamage(1, friend);
        foe.ApplyDamage(1, friend);
        DrillEqual("Health one adjacent attack costs", TouchDamage, friend.Stats.MaxHealth - friend.Stats.Health);
        hero.Stats.Health = hero.Stats.MaxHealth;
        if (grid.Distance(PlayPosition(hero), PlayPosition(foe)) > 1)
        {
            foe.ApplyDamage(1, hero);
            DrillEqual("Health an attack from further away costs", 0, hero.Stats.MaxHealth - hero.Stats.Health);
        }

        State.SpellsCastThisTurn = SpeechLimit - 1;
        WakeStrongestEnemy();
        DrillCheck("Two cards wake nobody", !enemyUnits.Exists(u => u.ExtraActivationPending), "nobody");
        State.SpellsCastThisTurn = SpeechLimit;
        WakeStrongestEnemy();
        Unit woken = enemyUnits.Find(u => u.ExtraActivationPending);
        DrillCheck("Three cards wake the strongest enemy", woken != null && PlayFoes().TrueForAll(u => u.AttackDamage <= woken.AttackDamage), woken?.Name ?? "nobody");
        woken.ExtraActivationPending = false;
        State.SpellsCastThisTurn = 0;

        await OpenStageTwo();
        await SetPieceFell(_setPiece.Tasks[LayerMotion].Unit, _setPiece.Tasks[LayerTouch].Unit);
        DrillEqual("Wards broken", 2, _setPiece.Tasks.Count(t => t.Done));
        DrillEqual("Health a move costs with its ward broken", 0, LayerMoveCost(hero));
        DrillCheck("Only the Ward of Speech still holds", LayerHolds(LayerSpeech) && !LayerHolds(LayerMotion) && !LayerHolds(LayerTouch), SetPieceBanner());
        await SetPieceTimeRunsOut();
        DrillCheck("Cael is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        DrillCheck("Cael keeps the ward left standing, and always punishes an adjacent attack",
            LayerHolds(LayerSpeech) && LayerHolds(LayerTouch) && !LayerHolds(LayerMotion), SetPieceBanner());
        DrillCheck("No ward is left on the board", _setPiece.Tasks.TrueForAll(t => !TaskStands(t)), $"{PlayFoes().Count} enemies");
    }

    /// <summary>Wenna: each paper passed and not passed, and how far the viva raises her damage.</summary>
    private async Task RunPracticalDrill()
    {
        List<Unit> party = PlayParty();
        await SetPieceFell(PlayFoes().ToArray());
        DrillEqual("Clearing the approach opens stage", 2, SetPieceStage);
        DrillEqual("Enemies at the practical", 3, PlayFoes().Count);
        IReadOnlyList<Vector2I> marked = grid.PlaceStageSites(1);
        DrillCheck("Three tiles are marked", marked.Count == 3 && SetPieceMarks().Select(m => m.At).SequenceEqual(marked), $"{SetPieceMarks().Count()} marks");

        NotePaperCast("spark");
        NotePaperCast("spark");
        DrillCheck("The same card twice does not pass paper 3", PaperOpen(TwoCardsPaper), $"{_setPiece.CardsCast.Count} cards");
        party[0].PlaceOnTile(grid.GetTile(marked[0]));
        NotePaperGround();
        DrillCheck("One unit on the ground does not pass paper 2", PaperOpen(GroundPaper), "open");
        party[1].PlaceOnTile(grid.GetTile(marked[2]));
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("Two units on the ground pass it", !PaperOpen(GroundPaper), SetPieceBanner());
        DrillEqual("Marks left once it is passed", 0, SetPieceMarks().Count());
        DrillEqual("Cards remembered in the next turn", 0, _setPiece.CardsCast.Count);

        await SetPieceFell(PlayFoes()[0]);
        DrillCheck("A death without a card does not pass paper 1", PaperOpen(CardKillPaper), "open");
        State.ResolvingCard = party.Find(u => u.CompanionId == "wizard").DeckData.Hand[0];
        await SetPieceFell(PlayFoes()[0]);
        State.ResolvingCard = null;
        DrillCheck("A death while a card resolves passes it", !PaperOpen(CardKillPaper), SetPieceBanner());
        await SetPieceTimeRunsOut();
        DrillCheck("Wenna is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        DrillEqual("Damage the viva can add with one paper failed", VivaRaises + 1, VivaLimit);
        DrillCheck("and the player is told", VivaRule().Contains($"up to {VivaLimit}") && VivaRule().Contains("Failed papers: 1"), VivaRule());

        int damage = _slayTarget.AttackDamage;
        Unit caster = party.Find(u => u.CompanionId == "wizard");
        var own = new CardHalf { Name = "Own", School = caster.School };
        var other = new CardHalf { Name = "Other", School = caster.School == CardSchool.Druid ? CardSchool.Tinker : CardSchool.Druid };
        NoteVivaCast(new StackItem { Ability = other, CasterUnit = caster });
        DrillEqual("Her damage after a card from another school", damage, _slayTarget.AttackDamage);
        for (int i = 0; i < 6; i++)
            NoteVivaCast(new StackItem { Ability = own, CasterUnit = caster });
        DrillEqual("Her damage after six own-school cards", damage + VivaLimit, _slayTarget.AttackDamage);

        // Her three attacks, with both of the party in plain sight.
        Vector2I at = PlayPosition(_slayTarget);
        List<TileData> near = grid.Tiles.Values.Where(t => grid.Distance(at, t.Axial) is 2 or 3 && t.CanEnter(null) && !t.IsHazardous
            && RangedShotAvailable(_slayTarget, t.Axial)).OrderBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).Take(2).ToList();
        DrillEqual("Open tiles in her sight", 2, near.Count);
        party[0].PlaceOnTile(near[0]);
        party[1].PlaceOnTile(near[1]);
        _slayTarget.FieldCooldown = 0;
        _slayTarget.FieldActions = 0;
        DrillCheck("First comes the ordinary shot", PlanField(_slayTarget) == null, "planned like anyone's");
        _slayTarget.FieldActions = 1;
        EnemyIntent split = PlanField(_slayTarget);
        DrillCheck("Second, a split shot at both", split?.FieldMove == FieldAction.SplitFire && split.ThreatTiles.Count == 2
            && split.Value == _slayTarget.AttackDamage - 2, split?.WorkNote ?? "nothing");
        _slayTarget.FieldActions = 2;
        EnemyIntent stone = PlanField(_slayTarget);
        DrillCheck("Third, a stone over cover", stone?.FieldMove == FieldAction.Stonefall && stone.Value == _slayTarget.AttackDamage - 1, stone?.WorkNote ?? "nothing");
        _slayTarget.FieldActions = 0;
    }

    /// <summary>Joren: one strike of the storm, the order of the ground, one stone quieted, and who rises.</summary>
    private async Task RunArgumentDrill()
    {
        List<Unit> party = PlayParty();
        DrillCheck("The storm is marked as the fight begins", _setPiece.Storm.Count > 1 && _setPiece.Storm.TrueForAll(grid.TelegraphedTiles.Contains)
            && party.Exists(u => PlayPosition(u) == _setPiece.Storm[0]), $"{_setPiece.Storm.Count} tiles");
        Unit under = party.Find(u => PlayPosition(u) == _setPiece.Storm[0]);
        SetPieceHeal();
        int before = under.Stats.Health + under.Stats.Shield + under.Stats.Armor;
        StrikeStorm();
        DrillCheck("The lightning hurts whoever stands under it", under.Stats.Health + under.Stats.Shield + under.Stats.Armor < before, $"{before} before, {under.Stats.Health} health now");
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("The next round is marked again", _setPiece.Storm.Count > 1 && _setPiece.Storm.TrueForAll(grid.TelegraphedTiles.Contains), $"{_setPiece.Storm.Count} tiles");

        await SetPieceFell(PlayFoes().ToArray());
        DrillEqual("Clearing the approach opens stage", 2, SetPieceStage);
        DrillCheck("The storm is left behind", _setPiece.Storm.Count == 0 && grid.TelegraphedTiles.Count == 0, $"{grid.TelegraphedTiles.Count} tiles");
        DrillCheck("Three stones stand and cannot be broken", _setPiece.Tasks.TrueForAll(t => IsWorkObject(t.Unit) && t.Unit.IsInvulnerable
            && t.Unit.CurrentTile.Axial == t.Site), $"{_setPiece.Tasks.Count} stones");

        Unit worker = party[0];
        Unit stone = _setPiece.Tasks[0].Unit;
        TileData beside = grid.GetNeighbors(PlayPosition(stone)).Select(grid.GetTile).First(t => t != null && t.CanEnter(null));
        worker.PlaceOnTile(beside);
        worker.CurrentActionPoints = worker.MaxActionPoints;
        TryWorkObject(worker, stone);
        int left = worker.CurrentActionPoints;
        DrillCheck("Working the Stone of Fire quiets it", _setPiece.Tasks[0].Done && left < worker.MaxActionPoints && IsValidActor(stone), SetPieceBanner());
        TryWorkObject(worker, stone);
        DrillEqual("Action points after working it again", left, worker.CurrentActionPoints);

        var seen = new List<string>();
        for (int round = 0; round < 4; round++)
        {
            SetPieceHeal();
            foreach (Unit foe in PlayFoes())
                foe.ApplyStatus("stunned", 2);
            await PlayEndTurn();
            TileElementType now = VoiceAt(_setPiece.Voice - 1).Element;
            seen.Add(_setPiece.Ground.Count == 0 ? "calm" : now.ToString());
            DrillCheck($"Every changed tile carries it in round {round + 1}", _setPiece.Ground.TrueForAll(t => grid.GetTile(t).ElementType == now), $"{_setPiece.Ground.Count} tiles of {now}");
        }
        string order = string.Join(", ", seen);
        DrillCheck("The order of the ground with fire quiet", order == "calm, Frost, Lightning, Earth", order);
        var earth = _setPiece.Ground.ToList();
        await SetPieceTimeRunsOut();
        DrillCheck("Joren is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        DrillCheck("The last round's ground is gone", earth.TrueForAll(t => grid.GetTile(t).ElementType != TileElementType.Earth), $"{earth.Count} tiles");
        DrillCheck("A stone cannot be worked any more", !StoneCanBeWorked(_setPiece.Tasks[1].Unit), StoneWorkText(_setPiece.Tasks[1].Unit));

        int stood = PlayFoes().Count;
        Vector2I at = PlayPosition(_slayTarget);
        await SetPieceFell(_slayTarget);
        DrillCheck("His fall does not end the fight", !PlayFinished && HostIsGone, SetPieceBanner());
        DrillEqual("Enemies once two voices have risen", stood - 1 + 2, PlayFoes().Count);
        DrillCheck("They are the storm and the earth, beside where he stood", new[] { 1, 2 }.All(i => PlayFoes().Exists(u =>
            u.DefinitionId == VoiceUnits[i] && grid.Distance(PlayPosition(u), at) <= 2)), string.Join(", ", PlayFoes().Select(ShownName)));
    }

    /// <summary>Aurel: each lens's effect while it stands and after it breaks, and the card he marks.</summary>
    private async Task RunNotesDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        int CardHit()
        {
            Unit foe = PlayFoes().Last();
            foe.Stats.Health = foe.Stats.MaxHealth;
            (foe.Stats.Armor, foe.Stats.Shield) = (0, 0);
            Unit before = Unit.AmbientDamageSource;
            Unit.AmbientDamageSource = hero;   // what RulesManager sets while a card resolves
            foe.ApplyDamage(5);
            Unit.AmbientDamageSource = before;
            int hit = foe.Stats.MaxHealth - foe.Stats.Health;
            foe.Stats.Health = foe.Stats.MaxHealth;
            return hit;
        }
        void Notes(string when, int cost, int hit, int reach)
        {
            SelectUnit(hero);
            DrillEqual($"Mana a card costs on top {when}", cost, State.PlayerSpellCostIncrease);
            DrillEqual($"Damage a 5 damage card deals {when}", hit, CardHit());
            DrillEqual($"Range a card of range 4 gains {when}", reach, ReachBonus(4));
        }
        Notes("in stage one", 0, 5, 0);
        await OpenStageTwo();
        Notes("with 3 lenses", 1, 3, -1);
        DrillEqual("Range a card of range 1 gains", 0, ReachBonus(1));
        SelectUnit(friend);
        DrillEqual("Range a martial's technique gains", 0, ReachBonus(4));
        await SetPieceFell(_setPiece.Tasks[DamageNote].Unit);
        Notes("without the Lens of Force", 1, 5, -1);
        await SetPieceFell(_setPiece.Tasks[CostNote].Unit);
        Notes("without the Lens of Cost", 0, 5, -1);
        await SetPieceTimeRunsOut();
        DrillCheck("Aurel is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        Notes("in the high archive", 0, 5, -1);

        List<Card> Marked() => hero.DeckData.Hand.Where(c => _setPiece.Noted.Contains(c.InstanceId)).ToList();
        DrillEqual("Cards marked as his first turn starts", 1, Marked().Count);
        Card card = Marked()[0];
        CardHalf dear = new[] { card.TopHalf, card.BottomHalf }.Where(h => h != null && h.ManaCost < hero.Stats.MaxMana).OrderByDescending(h => h.ManaCost).First();
        int marked = PriceOf(card, dear, hero);
        State.CardCostDeltas.Remove(card.InstanceId);
        DrillEqual("What the mark adds to its price", 1, marked - PriceOf(card, dear, hero));
        DrillCheck("No other card can rise from a higher price", hero.DeckData.Hand.TrueForAll(c => new[] { c.TopHalf, c.BottomHalf }
            .Where(h => h != null).Select(h => PriceOf(c, h, hero)).Where(p => p < hero.Stats.MaxMana).DefaultIfEmpty(0).Max() <= marked - 1), CardTitle(card));
        State.AddCardSurcharge(card, NoteCost);
        DrillCheck("The player is told", SetPieceBanner().Contains(CardTitle(card)), SetPieceBanner());
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("The mark stays in the next turn", State.GetCardDiscount(card) == -NoteCost, $"{_setPiece.Noted.Count} marked");
        State.CardCostDeltas.Remove(card.InstanceId);   // what casting it does
        MarkDearestCard();
        DrillCheck("A cast card can be marked again", _setPiece.Noted.All(State.CardCostDeltas.ContainsKey), $"{_setPiece.Noted.Count} marked");
    }

    /// <summary>Hess: the ground's rings, its healing, fire and a fallen root, then the wait and the roots left.</summary>
    private async Task RunHeartRootsDrill()
    {
        int Living(Unit root) => grid.Tiles.Values.Count(t => t?.GrowthOwner == root && t.GrowthStage > 0);
        int Reach(SetPieceTask root) => grid.Tiles.Values.Where(t => t?.GrowthOwner == root.Unit && t.GrowthStage > 0)
            .Max(t => grid.Distance(t.Axial, root.Site));
        await OpenStageTwo();
        SetPieceTask hill = _setPiece.Tasks[0], creek = _setPiece.Tasks[1];
        DrillEqual("How far the ground reaches as the valley opens", 1, Reach(hill));
        TileData burned = grid.GetNeighbors(hill.Site).Select(grid.GetTile).First(t => t?.GrowthOwner == hill.Unit);
        ElementReactions.Imbue(burned, TileElementType.Fire, source: PlayParty()[0]);
        DrillEqual("Living ground on a tile set on fire", 0, burned.GrowthStage);
        creek.Unit.Stats.Health = 5;
        SetPieceHeal();
        await PlayEndTurn();
        DrillEqual("How far it reaches a round later", 2, Reach(hill));
        DrillEqual("Health the ground gave a hurt enemy on it", LivingGroundHeal, creek.Unit.Stats.Health - 5);
        DrillCheck("It stays Saplings", grid.Tiles.Values.All(t => t.GrowthStage <= 1), $"{Living(creek.Unit)} tiles");
        DrillEqual("The burned tile stays clear", 0, burned.GrowthStage);
        SetPieceHeal();
        await PlayEndTurn();
        DrillEqual("How far it reaches after two rounds", 3, Reach(creek));
        DrillCheck("It is still Saplings", grid.Tiles.Values.All(t => t.GrowthStage <= 1), $"{Living(creek.Unit)} tiles");
        Unit root = hill.Unit;
        await SetPieceFell(root);
        DrillCheck("A destroyed root takes its ground with it", hill.Done && Living(root) == 0 && Living(creek.Unit) > 0, $"{Living(creek.Unit)} tiles left");
        await SetPieceTimeRunsOut();
        DrillCheck("Hess is the target", IsValidActor(_slayTarget) && _slayTarget.DefinitionId == SetPieceDefinition.ArchmageUnit, _slayTargetName);
        DrillEqual("Living ground in the hollow", 0, grid.Tiles.Values.Count(t => t.GrowthStage > 0));

        Unit hess = _slayTarget;
        Vector2I at = PlayPosition(hess);
        await SetPieceFell(PlayFoes().Where(u => u != hess).ToArray());
        DrillCheck("Her plan is to do nothing", hess.CurrentIntent?.FieldMove == FieldAction.Observe, hess.CurrentIntent?.WorkNote ?? "none");
        TileData beside = grid.GetNeighbors(at).Select(grid.GetTile).First(t => t != null && t.CanEnter(null));
        Unit friend = PlayParty()[0];
        friend.PlaceOnTile(beside);
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("She lets a unit stand beside her", PlayPosition(hess) == at && friend.Stats.Health == friend.Stats.MaxHealth && !_setPiece.Awake, SetPieceBanner());
        hess.ApplyDamage(20, friend);
        await SetPieceSettle();
        DrillCheck("Damage wakes her, and her plan changes at once", _setPiece.Awake && hess.CurrentIntent != null
            && hess.CurrentIntent.FieldMove != FieldAction.Observe, hess.CurrentIntent?.Kind.ToString() ?? "none");
        int health = hess.Stats.Health;
        FeedHess();
        DrillEqual("Health two roots give her in a round", 2 * RootHeal, hess.Stats.Health - health);
        SetPieceHeal();
        await PlayEndTurn();
        DrillCheck("She has struck", friend.Stats.Health < friend.Stats.MaxHealth || PlayParty().Exists(u => u.Stats.Health < u.Stats.MaxHealth), $"{friend.Stats.Health} health");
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
                party[0].PlaceOnTile(grid.GetTile(_setPiece.Tasks[0].Site));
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
        blocked = grid.GetTile(seat).Occupant is Unit on && on != _setPiece.Tasks[1].Unit;
        DrillCheck("The guest nobody settled rises at half health", blocked || TaskStands(_setPiece.Tasks[1])
            && _setPiece.Tasks[1].Unit.Stats.Health <= HalfHealth(_setPiece.Tasks[1].Unit) && PlayFoes().Count == stood + 1,
            blocked ? "someone stood there" : $"{PlayHealth(_setPiece.Tasks[1].Unit)} health");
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
        DrillCheck("Nobody rises on a tile someone stands on", !TaskStands(_setPiece.Tasks[2]), $"{PlayFoes().Count} stand");
        FinishSetPieceChecks();
        // The player of this file ends it, so the case also reports a fight won by her fall.
        SetPieceHeal();
        _slayTarget.Stats.Health = 1;
    }
}
#endif
