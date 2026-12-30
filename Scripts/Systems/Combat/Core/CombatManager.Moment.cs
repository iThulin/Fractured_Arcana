using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.Moment.cs
//
// Purpose:        Save this fight where it stands, and put it back.
//                 A click or a key marks the fight as possibly changed;
//                 the next quiet frame records it when it differs from
//                 the last record. End Turn records first, so the enemy
//                 turn always starts from a saved fight.
//
//                 A saved fight is put back into a freshly built scene:
//                 the board builds itself from the same dice, the units
//                 are made again, the record is laid over both, and the
//                 board, the bodies and the panels are drawn from it.
// Layer:          Combat
// Collaborators:  SceneMoment.cs (the file, the statics, the dice),
//                 StateGraph.cs (what a record holds)
// Notes:          A new static that a fight changes belongs in Statics.
//                 A new field that only says what is drawn is
//                 [NotSaved], and is drawn again in RedrawFight.
// See:            docs/scene_moment_v1.md
// ============================================================

/// <summary>Names for what a fight's record points at and does not copy.</summary>
internal sealed class FightNames : SaveNames
{
    private readonly CombatManager _fight;
    private readonly HexGridManager _grid;
    private readonly DeckManager _deck;
    private readonly Dictionary<object, string> _names = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, object> _named = new();   // its own copy: a restore refills the grid's lists

    public FightNames(CombatManager fight, HexGridManager grid, DeckManager deck, List<Unit> units)
    {
        _fight = fight;
        _grid = grid;
        _deck = deck;
        for (int i = 0; i < units.Count; i++)
        {
            Give(units[i], $"u:{i}");
        }
        NameTiles(grid.Tiles.Values, "t");
        NameTiles(grid.VistaTiles.Values, "v");
    }

    private void NameTiles(IEnumerable<TileData> tiles, string kind)
    {
        foreach (TileData tile in tiles)
        {
            Give(tile, $"{kind}:{tile.Axial.X},{tile.Axial.Y}");
            if (tile.TileView != null)
            {
                Give(tile.TileView, $"{kind}h:{tile.Axial.X},{tile.Axial.Y}");
            }
        }
    }

    private void Give(object value, string name)
    {
        _names[value] = name;
        _named[name] = value;
    }

    public override string NameOf(object value) => value switch
    {
        CombatManager fight when fight == _fight => "combat",
        HexGridManager grid when grid == _grid => "grid",
        DeckManager deck when deck == _deck => "deck",
        Unit or TileData or HexTile => _names.GetValueOrDefault(value),
        _ => base.NameOf(value),
    };

    public override object Named(string name) => name switch
    {
        "combat" => _fight,
        "grid" => _grid,
        "deck" => _deck,
        _ => _named.GetValueOrDefault(name) ?? base.Named(name),
    };

    /// <summary>The scene connects its own managers as it opens. The units are made for the record, so their
    /// listeners come from it.</summary>
    public override bool IsWired(Type type) => type != typeof(Unit)
        && (base.IsWired(type) || type == typeof(GameState) || type == typeof(EventBus) || type == typeof(GameStack)
            || type == typeof(Resolver) || type == typeof(MemorialManager)
            || type == typeof(GlyphManager) || type == typeof(GrowthManager));
}

public partial class CombatManager
{
    /// <summary>What a fight keeps in statics. The ones it is handed are in SceneMoments.</summary>
    private static readonly StaticRoot[] FightStatics =
    {
        new(typeof(ConduitLinkSystem), "ActiveLinks"),
        new(typeof(ElementReactions), "FormedCount"),
        new(typeof(HumaneClause), "ActiveCaster"),
        new(typeof(Names), "Round", "LastBreakRound", "CompoundGrowth", "DrawOnBreak", "SeventhName"),
        new(typeof(LongArgument), "_holders"),
        new(typeof(ArcaneStructures), "All", "Circles"),
        new(typeof(CombatTelemetry), "_martialTurns", "_martialChoices", "_maneuvers", "_reactionArms", "_reactionFires",
            "_fightId", "_startedUtc", "_encounterId", "_regionId", "_tier", "_school", "_enemies", "_enemyCount",
            "_casts", "_castThisFight", "_castsPerBlueprint"),
        new(typeof(HonoredDeadService), "_claimedThisCombat", "_currentRegionName"),
        new(typeof(HexGridManager), "PlaceSealedTiles"),
        new(typeof(CombatManager), "_troopsHost", "_momentListener"),
        new(typeof(Unit), "AmbientDamageSource", "CardDamageCut"),
        new(typeof(GlyphManager), "ResolvingHalf"),
    };

    /// <summary>Quiet frames before a record, so what an action queued for the end of the frame is done.</summary>
    private const int StillFrames = 3;

    /// <summary>How long a reopened fight keeps a body its record still names.</summary>
    private const float FallenBodySeconds = 1f;

    [NotSaved] private bool _momentDue = true;
    [NotSaved] private int _momentStill;
    [NotSaved] private bool _momentFailed;

    /// <summary>This scene is being built to put a saved fight back into it.</summary>
    [NotSaved] private bool _reopening;
    [NotSaved] private CanvasLayer _reopenCurtain;

    // ═══════════════════════════════════════════════════════════════════
    // Recording
    // ═══════════════════════════════════════════════════════════════════

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton or InputEventKey { Echo: false })
        {
            _momentDue = true;
        }
    }

    /// <summary>Nothing is resolving, waiting for an answer, being aimed or being dragged.</summary>
    private bool FightIsQuiet =>
        !_reopening
        && (PlayerMayAct || isInDeploymentPhase && currentPhase == CombatPhase.Deployment
                            && !(ScriptedFight && !ScriptedPlayerDeploys))
        && !TriggersOutstanding && !_triggerDrainRunning && !_priorityWindowOpen
        && _activeChoice == null && _choiceQueue.Count == 0
        && !TwoStepPending && !AnyCardArmed && _armedAction == UnitAction.None
        && !_isDraggingUnit && !_isCardBeingDragged
        && !State.UnitsInPlay.Exists(HasFallen) && !_placeStageBusy && !CombatSim.Active
        && !SunderingArmed && !DrillArmed;   // a drill left half way is simply run again

    /// <summary>Dead, with its body still in play until the next prune. A unit waiting to arrive has no tile
    /// and is not.</summary>
    private static bool HasFallen(Unit unit) => unit != null && IsInstanceValid(unit) && !unit.Stats.IsAlive;

    /// <summary>Every frame: record once the fight has stood still after an input.</summary>
    private void KeepMoment()
    {
        if (!_momentDue && _setPiece?.CheckpointDue != true || !SceneMoments.Keeps)
        {
            return;
        }
#if DEBUG
        if (HeadlessCombat.Active)
        {
            return;   // the headless player records at its own fixed points
        }
#endif
        if (!FightIsQuiet)
        {
            _momentStill = 0;
            return;
        }
        if (++_momentStill >= StillFrames)
        {
            if (SceneMoments.Keeping)
            {
                RecordMoment();
            }
            KeepSetPieceGate();   // a debug fight keeps only this one, in memory
        }
    }

    /// <summary>Record now if the fight is quiet (End Turn, and closing the game). Otherwise the last record
    /// stands, which is the fight before the action that is still resolving. False when the fight as it stands
    /// is not the last record.</summary>
    internal bool RecordMoment()
    {
        if (_momentFailed || !FightIsQuiet || combatUI?.IsBuilt != true || deckManager == null)
        {
            return false;
        }
        _momentDue = false;
        _momentStill = 0;
        foreach (Unit guard in _bulwarkWards.Keys.Where(IsValidActor).ToList())
        {
            GetBulwarkWard(guard);   // a fallen ward is only noticed when asked for
        }
        try
        {
            List<Unit> units = MomentUnits();
            SceneMoments.Record(SceneMoment.Fight, GetTree().CurrentScene.SceneFilePath,
                new FightNames(this, grid, deckManager, units), MomentRoots(units), FightStatics, moment =>
                {
                    foreach (Unit unit in units)
                    {
                        moment.UnitScenes.Add(unit.SceneFilePath);
                        moment.UnitNames.Add(unit.Name);
                        moment.UnitsHidden.Add(!unit.Visible);
                    }
                });
            return true;
        }
        catch (StateGraphException e)
        {
            // The record before this one stands. Trying again after every click would fail the same way.
            _momentFailed = true;
            GD.PushError($"CombatManager: This fight cannot be saved where it stands: {e.Message}.");
            return false;
        }
    }

    private List<Unit> MomentUnits() =>
        GetChildren().OfType<Unit>().Where(u => !u.IsQueuedForDeletion()).ToList();

    private List<object> MomentRoots(List<Unit> units)
    {
        var roots = new List<object> { this, deckManager, grid };
        roots.AddRange(units);
        roots.AddRange(grid.Tiles.Values);
        return roots;
    }

    // ═══════════════════════════════════════════════════════════════════
    // Putting a fight back
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>First thing in _Ready: note what the fight was handed, or take the saved one that waits.</summary>
    private void OpenMoment()
    {
        SceneMoments.Opening();
        _reopening = SceneMoments.Waiting && SceneMoments.Current.Kind == SceneMoment.Fight;
        if (!_reopening)
        {
            return;
        }
        _reopenCurtain = new CanvasLayer { Name = "ReopenCurtain", Layer = 125 };
        var cover = new ColorRect { Color = UITheme.BgDeep, MouseFilter = Control.MouseFilterEnum.Stop };
        cover.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var label = new Label
        {
            Text = "Opening your fight where you stopped...",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        label.AddThemeColorOverride("font_color", UITheme.TextSecondary);
        cover.AddChild(label);
        _reopenCurtain.AddChild(cover);
        AddChild(_reopenCurtain);
    }

    /// <summary>The scene and its decks exist: wait for the panels, then lay the record over it.</summary>
    private async Task ReopenAsync()
    {
        try
        {
            for (int i = 0; combatUI?.IsBuilt != true; i++)
            {
                if (i >= 120)
                {
                    throw new StateGraphException("the combat panels were not built");
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);   // the attunement panel is wired just after them
            RestoreMoment();
        }
        catch (Exception e)
        {
            GD.PushError($"CombatManager: The saved fight could not be put back: {e}");
#if DEBUG
            if (HeadlessCombat.Active)
            {
                HeadlessCombat.Fail(GetTree(), e);
                return;
            }
#endif
            SceneMoments.StartAgain(GetTree());
            return;
        }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _reopenCurtain?.QueueFree();
        _reopenCurtain = null;
#if DEBUG
        if (HeadlessCombat.Active)
        {
            _playReopened = true;
            Callable.From(RunHeadlessFight).CallDeferred();
        }
#endif
    }

    private void RestoreMoment()
    {
        SceneMoment moment = SceneMoments.Current;
        var ground = new Dictionary<Vector2I, (int, TileTerrainType)>();
        foreach (var (coord, tile) in grid.Tiles)
        {
            ground[coord] = (tile.Height, tile.TerrainType);
        }

        foreach (Unit built in MomentUnits())
        {
            RemoveChild(built);
            built.QueueFree();
        }
        var units = new List<Unit>();
        for (int i = 0; i < moment.UnitScenes.Count; i++)
        {
            var unit = GD.Load<PackedScene>(moment.UnitScenes[i]).Instantiate<Unit>();
            unit.Name = moment.UnitNames[i];
            AddChild(unit);
            unit.Visible = !moment.UnitsHidden[i];
            units.Add(unit);
        }

        SceneMoments.Restore(new FightNames(this, grid, deckManager, units), MomentRoots(units));
        _reopening = false;
        _momentDue = false;

        foreach (Unit unit in originalDeployCoords.Keys)
        {
            if (unit != null && IsInstanceValid(unit))
            {
                WireAttunement(unit);
            }
        }
        LongArgument.Listen();
        RedrawFight(units, ground);
        foreach (Unit unit in units)
        {
            if (!unit.Stats.IsAlive)
            {
                unit.Visible = false;   // its fall may have been still on screen
                if (!playerUnits.Contains(unit) && !enemyUnits.Contains(unit) && _setPiece?.Fallen.Contains(unit) != true)
                {
                    GetTree().CreateTimer(FallenBodySeconds).Timeout += () =>
                    {
                        if (IsInstanceValid(unit))
                        {
                            unit.QueueFree();   // the prune that would have freed it is behind this fight
                        }
                    };
                }
            }
        }
    }

    /// <summary>Draw the whole fight from its state.</summary>
    private void RedrawFight(List<Unit> units, Dictionary<Vector2I, (int Height, TileTerrainType Terrain)> ground)
    {
        // The ground first: a unit stands on it.
        grid.RedrawWaterline();
        bool wet = false;
        foreach (var (coord, tile) in grid.Tiles)
        {
            tile.TileView?.SetTerrainScar(tile.Scar);
            if (ground[coord] != (tile.Height, tile.TerrainType))
            {
                wet |= tile.TerrainType == TileTerrainType.Water || ground[coord].Terrain == TileTerrainType.Water;
                grid.ApplyVisualToTile(tile);
                grid.RebuildTileAndNeighbors(coord);
            }
        }
        if (wet)
        {
            grid.SpawnWaterPlane();
        }
        grid.RefreshObstacleVisuals();
        foreach (TileData tile in grid.Tiles.Values)
        {
            RedrawMarks(tile);
        }

        foreach (Unit unit in units)
        {
            unit.Redraw();
            if (unit.IsMapObject && grid.ActiveFightId.Length > 0
                && unit.MapObjectKind is RitualAnchorKind or StoresKind or CacheKind or WinchKind)
            {
                MarkMissionTarget(unit);
            }
        }
        foreach (Unit enemy in enemyUnits)
        {
            UpdateIntentDisplay(enemy);
        }
        foreach (FieldedLine line in _fieldedLines)
        {
            if (IsValidActor(line.Unit))
            {
                ShowTroopIntent(line);
            }
        }
        RefreshThreatTiles();
        RefreshAllReactionZones();
        QueueGrowthPreview();
        _zoneRenderer?.DrawPlaceEdges(grid);
        DrawSetPieceMarks();
        if (_setPiece != null && _slayTarget != null)
        {
            MarkMissionTarget(_slayTarget);
        }

        Unit was = selectedUnit;
        selectedUnit = null;
        RefreshAllUI();
        if (isInDeploymentPhase)
        {
            HighlightDeploymentTiles(true);
            selectedDeployUnit?.SetSelected(true);
            ShowDeploymentIntel();
            OrientCameraForCombat();
        }
        else if (IsValidActor(was))
        {
            SelectUnit(was);
            deckManager.DrawCards(0);   // the hand panel
        }
        combatUI?.AppendActionLog("You are back where you stopped. The dice are the same.");
        if (!isInDeploymentPhase)
        {
            FrameOpeningView();
        }
    }

    private void RedrawMarks(TileData tile)
    {
        HexTile view = tile.TileView;
        if (view == null)
        {
            return;
        }
        view.SetElement(tile.ElementType);
        if (tile.Reaction != ElementReaction.None)
        {
            view.SetReaction(tile.Reaction, tile.ReactionRounds);
        }
        view.SetGrowth(tile.IsDeadwood ? 4 : tile.GrowthStage);
        if (tile.Memorial != null)
        {
            view.SetMemorial(tile.Memorial);
        }
        if (tile.Glyph != null)
        {
            view.ShowGlyph(tile.Glyph);
        }
        view.SetTelegraphHighlight(grid.TelegraphedTiles.Contains(tile.Axial));
        if (ArcaneStructures.CircleAt(tile.Axial) != null)
        {
            view.SetCastingCircle(true);
        }
    }
}
