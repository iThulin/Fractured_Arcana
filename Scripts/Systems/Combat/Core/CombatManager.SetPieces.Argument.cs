using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.Argument.cs  (partial of CombatManager)
//
// Purpose:        Joren's own rule, the argument. Stage one is crossed
//                 in a storm whose lightning is marked a round ahead.
//                 From stage two the ground changes every round in a
//                 fixed order. Three stones speak for fire, storm and
//                 earth. A stone worked in stage two is quiet for
//                 good. When Joren falls, each voice still speaking
//                 rises there and the fight goes on.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (calls every method here),
//                 CombatManager.WorkObjects.cs (working a stone),
//                 CombatManager.Outcome.cs (Joren's fall),
//                 ElementReactions.cs (the element of a tile)
// See:            docs/archmage_set_pieces_v1.md section 3.6
// ============================================================

public partial class CombatManager
{
    private const string VoiceStoneKind = "voice_stone";
    private const int StormDamage = 4;

    /// <summary>What the ground turns to, in order, and the stone that speaks for it (-1: none does).</summary>
    private static readonly (TileElementType Element, string Name, int Stone)[] VoiceOrder =
    {
        (TileElementType.Fire, "fire", 0),
        (TileElementType.Frost, "frost", -1),
        (TileElementType.Lightning, "lightning", 1),
        (TileElementType.Earth, "earth", 2),
    };

    /// <summary>Who rises for each stone, in the order of Data/SetPieces/joren.json.</summary>
    private static readonly string[] VoiceUnits = { "joren_fires_argument", "joren_storms_argument", "joren_earths_argument" };
    private static readonly string[] VoiceNames = { "The Voice of Fire", "The Voice of Storm", "The Voice of Earth" };

    // ── Stage one: the storm ─────────────────────────────────────────────

    /// <summary>From the start of the first round.</summary>
    private void BeginStorm()
    {
        if (Argument)
        {
            MarkStorm();
            DrawSetPieceMarks();
        }
    }

    /// <summary>Marks a party member's tile and those around it. The storm goes from one member to the next.</summary>
    private void MarkStorm()
    {
        _setPiece.Storm.Clear();
        List<Vector2I> party = PartyPositions();
        if (party.Count == 0)
        {
            return;
        }
        Vector2I at = party[roundNumber % party.Count];
        _setPiece.Storm.AddRange(grid.GetNeighbors(at).Where(n => grid.GetTile(n) != null).Prepend(at));
        foreach (Vector2I tile in _setPiece.Storm)
        {
            grid.TelegraphedTiles.Add(tile);
            grid.GetTileView(tile)?.SetTelegraphHighlight(true);
        }
        SetPieceNews($"Lightning strikes the marked tiles when this round ends: {StormDamage} damage to everyone on them, on both sides.");
    }

    private void StrikeStorm()
    {
        List<Unit> hit = _setPiece.Storm.Select(at => grid.GetTile(at)?.Occupant)
            .Where(u => IsValidActor(u) && !u.IsMapObject).ToList();
        _setPiece.Storm.Clear();
        SetPieceNews(hit.Count == 0 ? "Lightning strikes the marked tiles and hits nobody."
            : $"Lightning strikes: {StormDamage} damage to {string.Join(", ", hit.Select(ShownName))}.");
        foreach (Unit unit in hit)
        {
            unit.ApplyDamage(StormDamage);
        }
    }

    /// <summary>The gate opens and the party leaves the storm behind.</summary>
    private void EndStorm()
    {
        if (_setPiece.Storm.Count > 0)
        {
            _setPiece.Storm.Clear();
            ClearTelegraph();
        }
    }

    private IEnumerable<(Vector2I At, string Label, string Note)> StormMarks() =>
        _setPiece.Storm.Select((at, i) => (at, i == 0 ? "Lightning" : $"-{StormDamage}",
            $"Lightning strikes here when this round ends: {StormDamage} damage to anyone on this tile."));

    // ── Stages two and three: the ground ─────────────────────────────────

    private static (TileElementType Element, string Name, int Stone) VoiceAt(int turn) => VoiceOrder[turn % VoiceOrder.Length];
    private bool VoiceIsQuiet(int stone) => stone >= 0 && _setPiece.Tasks[stone].Done;

    /// <summary>One open tile in three belongs to the voices, always the same ones, so a way between them is
    /// always left. A tile with a unit on it, with a reaction, or with an element from elsewhere is left alone.</summary>
    private void ChangeGround()
    {
        if (_setPiece.Voice > 0)
        {
            TileElementType last = VoiceAt(_setPiece.Voice - 1).Element;
            foreach (Vector2I at in _setPiece.Ground)
            {
                TileData tile = grid.GetTile(at);
                if (tile?.ElementType == last && tile.Reaction == ElementReaction.None)
                {
                    ElementReactions.WriteRaw(tile, TileElementType.None);
                }
            }
        }
        _setPiece.Ground.Clear();

        var (element, name, stone) = VoiceAt(_setPiece.Voice);
        _setPiece.Voice++;
        if (VoiceIsQuiet(stone))
        {
            SetPieceNews($"{SetPieceDefinition.Tasks[stone].Name} is quiet, so the ground stays calm this round.");
            return;
        }
        foreach (var (at, tile) in grid.Tiles)
        {
            if (tile != null && Mathf.PosMod(at.X - at.Y, 3) == 0 && tile.IsWalkable && !tile.IsBlocked && !tile.IsOccupied
                && tile.TerrainType != TileTerrainType.Water && tile.ElementType == TileElementType.None
                && tile.Reaction == ElementReaction.None)
            {
                ElementReactions.WriteRaw(tile, element);
                _setPiece.Ground.Add(at);
            }
        }
        SetPieceNews($"The ground changes: {_setPiece.Ground.Count} tiles turn to {name}.");
    }

    /// <summary>For the objective line: what the ground is now, and what comes next.</summary>
    private string GroundLine()
    {
        string Says(int turn)
        {
            var (_, name, stone) = VoiceAt(turn);
            return VoiceIsQuiet(stone) ? "calm" : name;
        }
        return (_setPiece.Ground.Count > 0 ? $"Ground now: {VoiceAt(_setPiece.Voice - 1).Name}, next round: " : "Ground next round: ")
            + Says(_setPiece.Voice);
    }

    // ── The stones ───────────────────────────────────────────────────────

    private void RaiseStones()
    {
        IReadOnlyList<Vector2I> sites = grid.PlaceStageSites(1);
        for (int i = 0; i < _setPiece.Tasks.Count; i++)
        {
            SetPieceTask task = _setPiece.Tasks[i];
            TileData tile = grid.GetTile(sites[i]).IsOccupied ? FreeTileNear(sites[i]) : grid.GetTile(sites[i]);
            task.Site = tile.Axial;
            task.Unit = SpawnMapObject(VoiceStoneKind, tile);
            task.Unit.IsInvulnerable = true;
            task.Unit.DisplayName = task.Name;
            task.Unit.RefreshNameLabel();
            MarkMissionTarget(task.Unit);
        }
    }

    /// <summary>Who rises when Joren falls, as things stand.</summary>
    private string VoicesLeft()
    {
        List<string> voices = VoiceNames.Where((_, i) => !_setPiece.Tasks[i].Done).ToList();
        return voices.Count == 0 ? "" : $"When Joren falls, {string.Join(" and ", voices)} {(voices.Count == 1 ? "rises" : "rise")} there to fight on.";
    }

    private SetPieceTask StoneTask(Unit stone) => _setPiece?.Tasks.Find(t => t.Unit == stone);

    private string StoneWorkText(Unit stone) => StoneTask(stone) is not { Done: false } task
        ? $"{stone.DisplayName} is already quiet"
        : SetPieceLastStage ? $"{task.Name} can no longer be quieted: Joren is on the field"
        : $"quiet {task.Name}: its voice stops changing the ground and does not rise when Joren falls";

    /// <summary>From TryWorkObject. False when there is nothing to do, and then nothing is spent.</summary>
    private bool StoneCanBeWorked(Unit stone)
    {
        if (StoneTask(stone) is { Done: false } && !SetPieceLastStage)
        {
            return true;
        }
        string why = StoneWorkText(stone);
        combatUI?.AppendActionLog($"{char.ToUpperInvariant(why[0])}{why[1..]}.");
        return false;
    }

    private void QuietStone(Unit stone)
    {
        SetPieceTask task = StoneTask(stone);
        task.Done = true;
        SetPieceNews(SetPieceDefinition.Tasks[_setPiece.Tasks.IndexOf(task)].Broken);
        DrawSetPieceMarks();
        RefreshObjectiveBanner();
        CheckPlaceStages();   // the third stone opens the gate
    }

    // ── Joren's fall ─────────────────────────────────────────────────────

    /// <summary>From NoteOutcomeDeath, while Joren still stands on the tile.</summary>
    private void NoteHostFell(Unit joren)
    {
        _setPiece.VoicesDue = true;
        _setPiece.FellAt = joren.CurrentTile.Axial;
        // The archmage's fall does not win this one. Nobody is left to slay: everyone is.
        _objective = null;
        _slayTarget = null;
        _slayTargetDown = false;
    }

    /// <summary>From CheckPlaceStages, once the death itself is settled.</summary>
    private void RaiseVoices()
    {
        _setPiece.VoicesDue = false;
        List<int> speaking = Enumerable.Range(0, _setPiece.Tasks.Count).Where(i => !_setPiece.Tasks[i].Done).ToList();
        if (speaking.Count == 0)
        {
            SetPieceNews("Joren falls. All 3 stones are quiet, so nobody rises. Defeat everyone left.");
            RefreshObjectiveBanner();
            return;
        }
        MakeRoomFor(speaking.Count);
        var risen = new List<Unit>();
        foreach (int i in speaking)
        {
            TileData tile = FreeTileNear(_setPiece.FellAt);
            Unit voice = tile == null ? null : SpawnRegistryUnit(VoiceUnits[i], tile, teamId: 1,
                difficultyMult: EncounterContextCarrier.Current.DifficultyMult, isMidFightSummon: true);
            if (voice == null)
            {
                GD.PushError($"[SetPiece] {VoiceUnits[i]} found no ground to rise on.");
                continue;
            }
            voice.DisplayName = VoiceNames[i];
            voice.Name = VoiceNames[i].ValidateNodeName();
            voice.RefreshNameLabel();
            risen.Add(voice);
        }
        PlanArrivals(risen);
        SetPieceNews($"Joren falls, and {string.Join(" and ", risen.Select(ShownName))} {(risen.Count == 1 ? "rises" : "rise")} there. Defeat everyone left.");
        RefreshObjectiveBanner();
    }

    /// <summary>True once Joren has fallen and whoever rises has risen: an empty board is then a victory.</summary>
    private bool HostIsGone => Argument && SetPieceLastStage && _slayTarget == null && !_setPiece.VoicesDue;
}
