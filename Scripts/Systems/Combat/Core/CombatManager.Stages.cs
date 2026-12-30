using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;

// ============================================================
// CombatManager.Stages.cs  (partial of CombatManager)
//
// Purpose:        Advancing fights (docs/advancing_fights_v1.md). A fight
//                 cut from a place may have stages: the ground the party
//                 starts on, and ground behind one gate after another.
//                 All of it is on the board from the start; the ground
//                 behind a gate is sealed (HexGridManager.Places.cs) and
//                 this file decides when a gate opens and what happens
//                 then.
//
//                 A gate is a row of barricade_gate pieces with a
//                 gate_winch on the party's side, the C7 parts. A stage
//                 opens when (AF-R2):
//                   a unit works the winch, or
//                   any piece of the gate is broken, or
//                   no enemy is left alive on open ground.
//                 Opening takes the gate and its winch away for good
//                 (AF-R5), unseals the stage's ground, and places the
//                 stage's defenders at its post (AF-R3). They are drawn
//                 from the fight's own roster.
//
//                 Also here: the one measurement the advancing spec asks
//                 for first, how long the enemy takes to plan a round
//                 and on how big a board.
// Layer:          Combat / runtime
// Collaborators:  HexGridManager.Places.cs (which tile is in which stage;
//                   SealPlaceStages, OpenPlaceStage, ReassertPlaceSeals),
//                 CombatManager.cs (ConfigureAndGenerateMap calls
//                   InitPlaceStages; StartPlayerTurn and CheckCombatEnd
//                   call CheckPlaceStages),
//                 CombatManager.WorkObjects.cs (the winch calls
//                   CheckPlaceStages when it opens a gate),
//                 CombatManager.Reach.cs (a staged reach fight builds no
//                   barricade ring: the last gate stands in for it),
//                 CombatManager.EnemyIntents.cs (the end of the enemy's
//                   turn plans through PlanAllEnemyIntentsTimed)
// See:            docs/advancing_fights_v1.md
// ============================================================

public partial class CombatManager
{
    /// <summary>How many stages wait behind a gate in this fight. 0 in every ordinary fight.</summary>
    private int _placeStageCount;

    /// <summary>The next stage to open: 1 is the ground behind the first gate.</summary>
    private int _placeStageNext = 1;

    /// <summary>Each stage's gate pieces as they stood when the fight began (index = stage).</summary>
    private readonly List<List<Unit>> _placeGatePieces = new();
    private readonly List<Unit> _placeGateWinches = new();

    /// <summary>Set once an enemy has stood on the board. Enemies are placed after the
    /// player deploys, and "no enemy left" must not be true before any has arrived.</summary>
    private bool _placeStageSawEnemy;

    /// <summary>Guards CheckPlaceStages against itself: opening a stage removes units,
    /// and a unit leaving the board comes back through CheckCombatEnd.</summary>
    private bool _placeStageBusy;
    private bool _placeStageExplained;

    /// <summary>From ConfigureAndGenerateMap, after every map object stands and before
    /// the enemy is placed. Finds each gate's pieces and winch, then seals the
    /// ground behind the gates. Does nothing in an ordinary fight.</summary>
    private void InitPlaceStages()
    {
        _placeStageCount = grid?.PlaceGatedStages ?? 0;
        _placeStageNext = 1;
        _placeStageSawEnemy = false;
        _placeStageBusy = false;
        _placeStageExplained = false;
        _placeGatePieces.Clear();
        _placeGateWinches.Clear();
        if (_placeStageCount == 0)
            return;

        _placeGatePieces.Add(new List<Unit>());   // stage 0 has no gate
        _placeGateWinches.Add(null);
        for (int stage = 1; stage <= _placeStageCount; stage++)
        {
            var pieces = new List<Unit>();
            foreach (Vector2I coord in grid.PlaceStageGate(stage))
            {
                Unit occupant = grid.GetTile(coord)?.Occupant;
                if (occupant != null && IsInstanceValid(occupant) && occupant.IsMapObject && occupant.MapObjectKind == GateKind)
                    pieces.Add(occupant);
            }
            _placeGatePieces.Add(pieces);

            // Only the fight's own rule opens this gate: no winch, and it cannot be broken.
            if (!grid.PlaceStageHasWinch(stage))
            {
                foreach (Unit piece in pieces)
                    piece.IsInvulnerable = true;
                _placeGateWinches.Add(null);
                GD.Print($"[Stages] stage {stage + 1}: {pieces.Count} gate piece(s), held shut.");
                continue;
            }

            // The winch may have been stood on a neighbouring tile: the nearest one within two.
            Vector2I winchAt = grid.PlaceStageWinch(stage);
            Unit winch = null;
            int best = int.MaxValue;
            foreach (Unit o in fieldObjects)
            {
                if (o == null || !IsInstanceValid(o) || o.CurrentTile == null || o.MapObjectKind != WinchKind)
                    continue;
                int distance = grid.Distance(o.CurrentTile.Axial, winchAt);
                if (distance <= 2 && distance < best)
                {
                    best = distance;
                    winch = o;
                }
            }
            _placeGateWinches.Add(winch);
            GD.Print($"[Stages] stage {stage + 1}: {pieces.Count} gate piece(s), winch {(winch != null ? "standing" : "missing")}.");
        }

        grid.SealPlaceStages();
    }

    /// <summary>Opens the next stage if its time has come. Called at the start of each
    /// player turn, whenever the fight checks whether it is over, and when a winch
    /// opens a gate. Cheap when there is nothing to do.</summary>
    private void CheckPlaceStages()
    {
        if (_placeStageCount == 0 || _placeStageBusy || grid == null)
            return;
        if (currentPhase == CombatPhase.Victory || currentPhase == CombatPhase.Defeat)
            return;

        NoteWhatFell();   // an archmage's parts, wards and devices

        if (!_placeStageExplained && combatUI != null)
        {
            _placeStageExplained = true;
            if (_setPiece == null)   // a set piece explains each stage as it opens
                combatUI.AppendActionLog(_placeStageCount == 1
                ? "The way ahead is gated. Work its Gate Winch (Interact, beside it), break the gate, or defeat every enemy on this ground, and the gate opens."
                : $"The way ahead is gated {_placeStageCount} times. Work a gate's Gate Winch (Interact, beside it), break the gate, or defeat every enemy on open ground, and that gate opens.");
        }

        if (_placeStageNext > _placeStageCount)
            return;
        grid.ReassertPlaceSeals();

        int alive = 0;
        foreach (Unit enemy in enemyUnits)
            if (enemy != null && IsInstanceValid(enemy) && enemy.Stats != null && enemy.Stats.IsAlive && !enemy.IsDeathQueued)
                alive++;
        if (alive > 0)
            _placeStageSawEnemy = true;

        int stage = _placeStageNext;
        bool breached = false;
        foreach (Unit piece in _placeGatePieces[stage])
            if (piece == null || !IsInstanceValid(piece) || piece.IsDeathQueued || piece.Stats == null || !piece.Stats.IsAlive)
                breached = true;
        // A gate none of whose pieces could be stood is no gate: it opens with the ground cleared.
        bool cleared = _placeStageSawEnemy && alive == 0;
        bool held = GateIsHeld(stage);
        if (held ? !HeldGateIsDue() : !breached && !cleared)
            return;
        if (_setPiece != null && !playerUnits.Exists(IsPartyUnit))
            return;   // nobody is left to go through it

        _placeStageBusy = true;
        try
        {
            OpenNextPlaceStage(stage, breached, held);
        }
        finally
        {
            _placeStageBusy = false;
        }
    }

    private void OpenNextPlaceStage(int stage, bool breached, bool held)
    {
        _placeStageNext = stage + 1;

        // The gate and its winch go for good. A gate that is open stays open.
        foreach (Unit piece in _placeGatePieces[stage])
            RemoveFieldObjectQuietly(piece);
        Unit winch = _placeGateWinches[stage];
        if (winch != null)
        {
            _winchGateTiles.Remove(winch);
            RemoveFieldObjectQuietly(winch);
        }

        int opened = grid.OpenPlaceStage(stage);
        _zoneRenderer?.DrawPlaceEdges(grid);
        bool last = stage == _placeStageCount;
        combatUI?.AppendActionLog(held
            ? "The gate ahead opens, and the ground behind it is part of the fight now."
            : breached
            ? "The gate is down. The ground behind it is part of the fight now."
            : "No enemy is left on this ground. The gate ahead opens and the ground behind it is part of the fight now.");

        if (_setPiece != null)
        {
            OpenSetPieceStage(stage);
            return;
        }

        // The stage's defenders, from the fight's own roster, at its post. A middle
        // stage is held by a little over half the roster's number, the last by half.
        var roster = new List<string>();
        var cur = EncounterContextCarrier.Current;
        if (cur?.Enemies != null)
            foreach (var slot in cur.Enemies)
                if (!string.IsNullOrEmpty(slot.UnitId))
                    roster.Add(slot.UnitId);

        int placed = 0;
        if (roster.Count > 0)
        {
            int wanted = Mathf.Clamp(Mathf.RoundToInt(roster.Count * (last ? 0.5f : 0.6f)), 2, last ? 4 : 5);
            List<TileData> tiles = null;
            if (UsesPlaceDefence)
            {
                var group = new List<UnitDefinition>();
                for (int i = 0; i < wanted; i++)
                    group.Add(UnitRegistry.Get(roster[(i + stage) % roster.Count]));
                tiles = PlanEnemyPositions(group, stage: stage);
            }
            tiles ??= ArrivalTilesNear(grid.PlaceStagePost(stage), wanted);
            var arrived = new List<Unit>();
            for (int i = 0; i < wanted && i < tiles.Count; i++)
            {
                Unit u = SpawnRegistryUnit(roster[(i + stage) % roster.Count], tiles[i], teamId: 1,
                                           difficultyMult: cur.DifficultyMult, isMidFightSummon: false);
                if (u != null)
                    arrived.Add(u);
            }
            placed = arrived.Count;
            if (placed > 0)
            {
                PostPlaceGuard(arrived, stage);
                PlanArrivals(arrived);
                _placeStageSawEnemy = true;
            }
        }

        if (placed > 0)
            combatUI?.AppendActionLog(placed == 1
                ? "1 enemy holds it. It acts on the enemy's next turn."
                : $"{placed} enemies hold it. They act on the enemy's next turn.");
        if (last)
            combatUI?.AppendActionLog("That was the last gate. The way out is open.");

        GD.Print($"[Stages] stage {stage + 1} opened ({(breached ? "gate down" : "ground cleared")}): " +
                 $"{opened} tile(s) unsealed, {placed} defender(s) placed.");
    }

    /// <summary>A plan for each newcomer, as PlanAllEnemyIntents makes one. The plans the
    /// player has already read are left as they are.</summary>
    private void PlanArrivals(List<Unit> arrived)
    {
        RefreshEnemyRoster();
        foreach (Unit enemy in arrived)
        {
            if (!IsValidActor(enemy))
                continue;
            enemy.AttackTiming = IntentTiming.Normal;
            enemy.CurrentIntent = PlanIntent(enemy);
            if (enemy.CurrentIntent != null)
                enemy.CurrentIntent.Revealed = enemy.IntentPermanentlyRevealed
                    || AlwaysShowPlan(enemy);
            ForecastNextBeat(enemy);
            UpdateIntentDisplay(enemy);
        }
        RefreshThreatTiles();
    }

    // ── Measuring (place_first_maps_v1 section 7, advancing_fights_v1 AF0) ───

    [NotSaved] private double _planLongestMs;

    /// <summary>PlanAllEnemyIntents, timed. From the end of the enemy's turn. Writes how
    /// long the enemy took to plan the coming round, for how many enemies, on how
    /// big a board, and the longest it has taken this fight. This is the number
    /// that says whether a bigger board costs anything.</summary>
    private void PlanAllEnemyIntentsTimed()
    {
        var watch = Stopwatch.StartNew();
        PlanAllEnemyIntents();
        watch.Stop();

        double ms = watch.Elapsed.TotalMilliseconds;
        _planLongestMs = Math.Max(_planLongestMs, ms);

        int enemies = 0;
        foreach (Unit enemy in enemyUnits)
            if (IsValidActor(enemy))
                enemies++;
        int tiles = 0;
        int open = 0;
        if (grid != null)
        {
            tiles = grid.Tiles.Count;
            foreach (TileData tile in grid.Tiles.Values)
                if (tile != null && tile.IsWalkable && !tile.IsBlocked)
                    open++;
        }
        GD.Print($"[Measure] round {roundNumber}: the enemy planned in {ms:0.0} ms " +
                 $"({enemies} enemy unit(s), {tiles} tile(s) on the board, {open} open). Longest this fight: {_planLongestMs:0.0} ms.");
    }
}
