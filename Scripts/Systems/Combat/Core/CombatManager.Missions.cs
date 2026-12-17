using Godot;
using System.Collections.Generic;

// ============================================================
// CombatManager.Missions.cs  (partial of CombatManager)
//
// Purpose:        Combat overhaul stage C11: two objectives that are won
//                 by doing something to the board while the enemy lives.
//
//                   destroy   Break the enemy's Supply Stores. Three stand
//                             near where the enemy starts. Two broken wins.
//                   seize     Take the enemy's Caches and get out. Three
//                             stand near where the enemy starts. A unit
//                             beside one picks it up with Interact, one
//                             cache a unit, and carries it out by the exit
//                             with Withdraw. Two carried out wins.
//
//                 Both are built from parts that exist: field objects with
//                 health (E3), the Interact action and work objects (C7),
//                 Withdraw by the exit (C5), the objective latch that
//                 CheckCombatEnd declares.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.cs (ConfigureAndGenerateMap places the
//                   objects),
//                 CombatManager.MapObjects.cs (HandleMapObjectDeath counts
//                   a broken store),
//                 CombatManager.WorkObjects.cs (picking a cache up),
//                 CombatManager.Outcome.cs (a carrier leaving, a carrier
//                   falling, the Withdraw button's line),
//                 CombatManager.Objectives.cs (the banner),
//                 CombatManager.Posts.cs (the start line),
//                 CombatObjectiveDef.cs (KindDestroy, KindSeize)
// See:            docs/combat_c11_destroy_seize_v1.md
// ============================================================

public partial class CombatManager
{
    private const string RitualAnchorKind = "ritual_anchor";
    private const string StoresKind = "supply_stores";
    private const string CacheKind = "cache";

    /// <summary>Objects placed for either mission, and how many win it. Starting values.</summary>
    private const int MissionObjectCount = 3;
    private const int MissionObjectsNeeded = 2;

    private bool DestroyActive =>
        _objective != null && _objective.Kind == CombatObjectiveDef.KindDestroy;
    private bool SeizeActive =>
        _objective != null && _objective.Kind == CombatObjectiveDef.KindSeize;

    private int _missionObjectsPlaced;
    private int _storesBroken;
    private int _cachesOut;

    /// <summary>Party units carrying a cache, by CompanionId. One cache a unit.</summary>
    private readonly HashSet<string> _cacheCarriers = new();

    /// <summary>Tiles where a fallen carrier dropped its cache, waiting for the
    /// tile to be free so the cache can be put back on the board.</summary>
    private readonly List<Vector2I> _droppedCaches = new();

    private int MissionNeeded => Mathf.Min(MissionObjectsNeeded, Mathf.Max(1, _missionObjectsPlaced));

    // ── Placement ────────────────────────────────────────────────────────────

    /// <summary>From ConfigureAndGenerateMap, after the map's own objects and
    /// before enemies deploy. Places the mission's objects round the enemy's
    /// start: two to four tiles from it, as far from each other as that allows.
    /// The objective is read from the carrier because _objective is not set yet.</summary>
    private void SpawnMissionObjects()
    {
        _missionObjectsPlaced = 0;
        _storesBroken = 0;
        var obj = EncounterContextCarrier.Current?.Objective;
        if (grid == null || obj == null)
            return;
        string kind = obj.Kind == CombatObjectiveDef.KindRitual ? RitualAnchorKind
                    : obj.Kind == CombatObjectiveDef.KindDestroy ? StoresKind
                    : obj.Kind == CombatObjectiveDef.KindSeize ? CacheKind
                    : null;
        if (kind == null)
            return;

        Vector2I anchor = grid.ResolveRecipeCoord("enemy_anchor");
        var spots = new List<TileData>();
        foreach (var td in grid.Tiles.Values)
        {
            if (td == null || td.IsOccupied || !td.IsWalkable || td.IsBlocked)
                continue;
            int d = grid.Distance(td.Axial, anchor);
            if (d < 2 || d > 4)
                continue;
            spots.Add(td);
        }

        var chosen = new List<Vector2I>();
        foreach (Vector2I coord in grid.PlaceMissionSites)
        {
            if (chosen.Count == MissionObjectCount)
                break;
            TileData site = grid.GetTile(coord);
            if (site == null || !site.IsWalkable || site.IsBlocked || site.IsOccupied)
                continue;
            if (SpawnMapObject(kind, site) == null)
                continue;
            spots.Remove(site);
            chosen.Add(coord);
            _missionObjectsPlaced++;
        }

        // Fill any remaining sites with the ordinary placement rule.
        for (int n = chosen.Count; n < MissionObjectCount && spots.Count > 0; n++)
        {
            // Farthest from the ones already chosen. The first is the nearest to the anchor.
            TileData best = null;
            int bestScore = int.MinValue;
            foreach (var td in spots)
            {
                int score;
                if (chosen.Count == 0)
                {
                    score = -grid.Distance(td.Axial, anchor);
                }
                else
                {
                    score = int.MaxValue;
                    foreach (var c in chosen)
                        score = Mathf.Min(score, grid.Distance(td.Axial, c));
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = td;
                }
            }
            spots.Remove(best);
            if (SpawnMapObject(kind, best) == null)
                continue;
            chosen.Add(best.Axial);
            _missionObjectsPlaced++;
        }
        GD.Print($"[Objective] {obj.Kind}: {_missionObjectsPlaced} '{kind}' placed round {anchor}.");
    }

    /// <summary>From AssignEnemyPosts, once _objective is set and the log is in use.
    /// A mission with nothing placed cannot be won, so it runs as a plain fight.</summary>
    private void AnnounceMission()
    {
        if (!DestroyActive && !SeizeActive && !RitualActive)
            return;
        if (_missionObjectsPlaced == 0)
        {
            GD.PrintErr($"[Objective] {_objective.Kind}: no tile was free for its objects. Running as annihilate.");
            _objective = null;
            RefreshObjectiveBanner();
            return;
        }
        if (RitualActive)
            combatUI?.AppendActionLog($"Break {MissionNeeded} of {_missionObjectsPlaced} Ritual Anchors by the end of round {_objective.Rounds}. " +
                "Killing the defenders does not stop the ritual.");
        else if (DestroyActive)
            combatUI?.AppendActionLog(
                $"── The enemy has {_missionObjectsPlaced} Supply Stores near where it starts. " +
                $"Break {MissionNeeded} of them and the fight is won, whatever is still standing. ──");
        else
            combatUI?.AppendActionLog(
                $"── The enemy has {_missionObjectsPlaced} Caches near where it starts. Stand beside one and use Interact " +
                $"to pick it up. A unit carries one. Carry {MissionNeeded} out by your exit (green outline) with Withdraw " +
                "and the fight is won. A carrier that falls drops its cache where it fell. ──");
    }

    // ── destroy ──────────────────────────────────────────────────────────────

    /// <summary>From HandleMapObjectDeath, for every field object that breaks.</summary>
    private void NoteMissionObjectBroken(Unit obj)
    {
        if (obj == null)
            return;
        if ((DestroyActive && obj.MapObjectKind == StoresKind) || (RitualActive && obj.MapObjectKind == RitualAnchorKind))
        {
            _storesBroken++;
            GD.Print($"[Objective] {_objective.Kind}: {_storesBroken}/{MissionNeeded} broken.");
            if (_storesBroken >= MissionNeeded && !_objectiveVictory && !_objectiveDefeat)
            {
                _objectiveVictory = true;
                combatUI?.AppendActionLog(RitualActive ? "You stopped the ritual." : "The Supply Stores are broken. The objective is met.");
                CallDeferred(nameof(CheckCombatEnd));   // after the damage that broke it has settled
            }
            RefreshObjectiveBanner();
        }
        else if (SeizeActive && obj.MapObjectKind == CacheKind)
        {
            combatUI?.AppendActionLog("A Cache was broken. It cannot be carried out now.");
            RefreshObjectiveBanner();
        }
    }

    private string DestroyBannerLabel()
        => $"Break the Supply Stores: {_storesBroken} / {MissionNeeded} broken. " +
           $"{CountFieldObjects(StoresKind)} still standing, near where the enemy started.";

    // ── seize ────────────────────────────────────────────────────────────────

    private int CountFieldObjects(string kind)
    {
        int n = 0;
        foreach (var o in fieldObjects)
            if (o != null && IsInstanceValid(o) && !o.IsDeathQueued && o.Stats.IsAlive && o.MapObjectKind == kind)
                n++;
        return n;
    }

    private bool IsCarrying(Unit unit)
        => unit != null && !string.IsNullOrEmpty(unit.CompanionId) && _cacheCarriers.Contains(unit.CompanionId);

    /// <summary>What Interact on a cache would do for <paramref name="worker"/>.</summary>
    private string CacheWorkText(Unit worker)
    {
        if (!SeizeActive)
            return "the Cache is of no use in this fight";
        if (worker == null || string.IsNullOrEmpty(worker.CompanionId))
            return "only one of your party can carry a Cache";
        if (IsCarrying(worker))
            return "already carrying a Cache: a unit carries one";
        return "pick up the Cache: carry it out by your exit with Withdraw";
    }

    /// <summary>Interact on a cache: the unit picks it up. Returns true when it did,
    /// and the caller then charges the action. False costs nothing.</summary>
    private bool TryPickUpCache(Unit unit, Unit cache, string who)
    {
        if (!SeizeActive)
        {
            combatUI?.AppendActionLog("The Cache is of no use in this fight.");
            return false;
        }
        if (string.IsNullOrEmpty(unit.CompanionId))
        {
            combatUI?.AppendActionLog($"{who} cannot carry a Cache. Only one of your party can.");
            return false;
        }
        if (IsCarrying(unit))
        {
            combatUI?.AppendActionLog($"{who} is already carrying a Cache. A unit carries one.");
            return false;
        }
        return true;
    }

    private void FinishPickUpCache(Unit unit, Unit cache, string who)
    {
        _cacheCarriers.Add(unit.CompanionId);
        RemoveFieldObjectQuietly(cache);
        combatUI?.AppendActionLog(
            $"{who} picks up a Cache. Move {who} to your exit (green outline) and press Withdraw to carry it out.");
        RefreshObjectiveBanner();
    }

    /// <summary>From WithdrawUnit, when a unit has just left the board in a seize
    /// fight. Counts its cache and latches the win. Returns true when it is latched.</summary>
    private bool NoteSeizeExit(Unit unit)
    {
        if (!SeizeActive || _objectiveDefeat)
            return false;
        if (unit != null && !string.IsNullOrEmpty(unit.CompanionId) && _cacheCarriers.Remove(unit.CompanionId))
        {
            _cachesOut++;
            GD.Print($"[Objective] seize: {_cachesOut}/{MissionNeeded} caches out.");
        }
        if (_objectiveVictory)
            return true;
        if (_cachesOut < MissionNeeded)
        {
            RefreshObjectiveBanner();
            return false;
        }
        _objectiveVictory = true;
        combatUI?.AppendActionLog("The Caches are out. The objective is met.");
        PenalizeLeftBehind();
        return true;
    }

    /// <summary>Would <paramref name="unit"/> leaving now meet the seize objective?</summary>
    private bool SeizeMetIfLeaves(Unit unit)
        => SeizeActive && IsCarrying(unit) && _cachesOut + 1 >= MissionNeeded;

    /// <summary>From NoteOutcomeDeath. A carrier that falls drops its cache on its
    /// tile. The tile is still the body's at this point, so the cache is put down
    /// a moment later.</summary>
    private void NoteSeizeCarrierDeath(Unit unit)
    {
        if (!SeizeActive || unit?.CurrentTile == null || string.IsNullOrEmpty(unit.CompanionId))
            return;
        if (!_cacheCarriers.Remove(unit.CompanionId))
            return;
        _droppedCaches.Add(unit.CurrentTile.Axial);
        string who = string.IsNullOrEmpty(unit.DisplayName) ? unit.Name.ToString() : unit.DisplayName;
        combatUI?.AppendActionLog($"{who} drops the Cache where it fell.");
        CallDeferred(nameof(PlaceDroppedCaches));
    }

    private void PlaceDroppedCaches()
    {
        foreach (var at in _droppedCaches.ToArray())
        {
            TileData spot = grid.GetTile(at);
            if (spot == null || spot.IsOccupied || !spot.IsWalkable || spot.IsBlocked)
            {
                // The tile is taken (or gone): the nearest free neighbour.
                spot = null;
                foreach (var n in grid.GetNeighbors(at))
                {
                    var td = grid.GetTile(n);
                    if (td != null && !td.IsOccupied && td.IsWalkable && !td.IsBlocked)
                    {
                        spot = td;
                        break;
                    }
                }
            }
            if (spot != null)
                SpawnMapObject(CacheKind, spot);
            else
                combatUI?.AppendActionLog("The dropped Cache is lost: there was nowhere to put it down.");
            _droppedCaches.Remove(at);
        }
        RefreshObjectiveBanner();
    }

    private string SeizeBannerLabel()
    {
        int onBoard = CountFieldObjects(CacheKind);
        int carried = _cacheCarriers.Count;
        string line = EncounterDirector.ActiveId == "harbour_raid"
            ? $"Withdraw at green with {MissionNeeded} Caches for +{CombatOutcome.HarbourBonus} campaign gold · " +
              $"{_cachesOut} out, {carried} carried. Clearing alone pays no bonus."
            : $"Carry the Caches out by your exit (green outline): {_cachesOut} / {MissionNeeded} out. " +
              $"{carried} being carried, {onBoard} on the board.";
        if (_cachesOut + carried + onBoard + _droppedCaches.Count < MissionNeeded)
            line += " Too few are left: this cannot be met.";
        else if (carried == 0 && _cachesOut < MissionNeeded)
            line += " Stand beside a Cache and use Interact to pick it up.";
        return line;
    }

    /// <summary>The line above the Withdraw button in a seize fight.</summary>
    private string SeizeWithdrawLine(Unit unit, string who, string cost)
    {
        bool carrying = IsCarrying(unit);
        if (SeizeMetIfLeaves(unit))
        {
            int behind = ReachLeftBehindCount(unit);
            string behindLine = behind == 0
                ? " Nobody is left behind."
                : behind == 1
                    ? " 1 unit is still on the board and will lose half its health."
                    : $" {behind} units are still on the board and will each lose half their health.";
            return $"Withdrawing costs {cost}. {who} carries a Cache out. " +
                   $"That meets the objective and wins the fight.{behindLine}";
        }
        if (PartyOnBoardCount() <= 1)
            return $"{who} is your last unit on the board. Withdrawing costs {cost} and ends the fight: " +
                   "the objective is not met, no rewards, no Anchor spent.";
        return carrying
            ? $"Withdrawing costs {cost}. {who} carries a Cache out, which counts toward the objective, and cannot come back."
            : $"Withdrawing costs {cost}. {who} is not carrying a Cache, leaves without one and cannot come back.";
    }
}
