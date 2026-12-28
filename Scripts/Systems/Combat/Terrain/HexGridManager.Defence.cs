using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// HexGridManager.Defence.cs
//
// Purpose:        Choose positions on the finished ground, after the party
//                 deploys or a gate opens. A place chooses the approaches.
//                 The roster and terrain decide who stands where.
// Layer:          Systems / Combat / Terrain
// Collaborators:  PlaceLayout, CombatManager, CombatManager.Stages,
//                 HexGridManager.Cover, HexGridManager.Obstruction
// See:            docs/place_defence_v1.md
// ============================================================

public partial class HexGridManager
{
    internal bool HasPlaceDefence => _activeFight?.Defence.Count == 3
        && !UseDebugSpawnOverrides && ActiveSiege == null;

    internal bool InPlaceStage(Vector2I c, int stage) => _placeStageOf.GetValueOrDefault(c) == stage;

    // One objective has a sentry. Other approaches stay available. In a push
    // the next winch matters until the final gate, then the exit itself does.
    internal Vector2I? DefencePost(int stage)
    {
        if (stage < PlaceGatedStages)
            return PlaceStageHasWinch(stage + 1) ? PlaceStageWinch(stage + 1) : null;
        if (stage > 0)
            return EnemyLayoutAnchor;
        if (PlaceObjectiveKind == CombatObjectiveDef.KindCapture)
            return RecipeMidpoint;
        // Hold the inner room in the abbey. The orrery sentry covers the outer arc.
        if (PlaceObjectiveKind == CombatObjectiveDef.KindRitual && _placeMissionSites.Count == 3)
            return _placeMissionSites[_activeFight.Id == "abbey_stores" ? 2 : 1];
        if (_placeMissionSites.Count > 0)
            return _placeMissionSites[(int)((uint)MapSeed % _placeMissionSites.Count)];
        return null;
    }

    // Index by spawn order, even when the leader or a lookout chooses first.
    // No random draws here. A preview must not alter the next roll.
    internal List<TileData> PlanPlaceDefence(IReadOnlyList<int> ranges, List<Vector2I> party,
        int leader, int stage, int guard)
    {
        if (!HasPlaceDefence || ranges.Count == 0 || party.Count == 0)
            return null;
        List<Vector2> points = stage == 0 ? _activeFight.Defence : _activeFight.Stages[stage].Defence;
        if (points.Count != 3)
            return null;

        var reserved = new HashSet<Vector2I>(_placeMissionSites);
        if (PlaceWardSite is Vector2I ward)
            reserved.Add(ward);
        Vector2I? fire = null;
        foreach (var obj in PendingMapObjects)
        {
            if (obj.kind == "signal_fire")
                fire = obj.coord;
            if (stage == 0 || GetTile(obj.coord)?.Occupant?.IsMapObject == true)
                reserved.Add(obj.coord);
        }
        for (int i = stage + 1; i <= PlaceGatedStages; i++)
            if (PlaceStageHasWinch(i))
                reserved.Add(PlaceStageWinch(i));

        // Distances from the actual party. A narrow piece of water can add
        // ten steps to a walk while leaving a short line of sight.
        var approach = new Dictionary<Vector2I, int>();
        foreach (Vector2I start in party)
            foreach (var (c, steps) in WalkField(start, reserved))
                if (steps < approach.GetValueOrDefault(c, int.MaxValue))
                    approach[c] = steps;

        Vector2I home = stage > 0 ? PlaceStagePost(stage)
            : PlaceObjectiveKind == CombatObjectiveDef.KindReach ? RecipeMidpoint : EnemyLayoutAnchor;
        Vector2I? post = DefencePost(stage);
        var excluded = new HashSet<Vector2I>(reserved);
        foreach (SpawnZone zone in SpawnZones)
            if (zone.Side == SpawnSide.Player)
                excluded.UnionWith(zone.Tiles);
        excluded.UnionWith(ObstructionGateTiles);
        excluded.UnionWith(PlaceStageSites(stage));   // the stage's own rule fills these
        for (int i = 1; i <= stage; i++)
            excluded.UnionWith(PlaceStageGate(i));

        // A hold starts as a race. Keep the nearest defenders a walk away
        // from the rim, even if they could see the square from much closer.
        bool capture = PlaceObjectiveKind == CombatObjectiveDef.KindCapture;
        var toHold = KeepMidpointClearOfEnemies && !capture ? WalkField(RecipeMidpoint, reserved) : null;
        int radius = OpeningObjective?.ZoneRadius ?? 2;
        int Bank(Vector2I c) => _barrierDir.X * (c.Y - _barrierCentre.Y)
            - _barrierDir.Y * (c.X - _barrierCentre.X);

        var candidates = new List<TileData>();
        foreach (var (c, steps) in approach)
        {
            TileData tile = Tiles[c];
            if (steps < (stage == 0 ? 5 : 2) || !InPlaceStage(c, stage) || excluded.Contains(c)
                || !tile.IsWalkable || tile.IsBlocked || tile.IsOccupied || tile.IsHazardous
                || tile.TerrainType == TileTerrainType.Water)
                continue;
            if (toHold != null && Distance(c, RecipeMidpoint) <= radius)
                continue;
            if (BarrierBreach.HasValue && Bank(c) * Bank(EnemyLayoutAnchor) <= 0)
                continue;
            candidates.Add(tile);
        }
        if (candidates.Count < ranges.Count && stage == 0)
            return null;
        if (candidates.Count == 0)
            return new List<TileData>();
        int count = Math.Min(candidates.Count, ranges.Count);

        // The two approaches can be separated by a wall. Rank proximity by
        // walking from the nearest legal ground to the requested position.
        Dictionary<Vector2I, int> Around(Vector2I at)
        {
            TileData nearest = candidates.MinBy(t => Distance(at, t.Axial));
            return WalkField(nearest.Axial, reserved);
        }
        var front = Around(KitAxialAt(PlaceToLocal(points[0])));
        var side = Around(KitAxialAt(PlaceToLocal(points[1])));
        var lookout = Around(KitAxialAt(PlaceToLocal(points[2])));
        if (PlaceObjectiveKind == CombatObjectiveDef.KindRitual && _placeMissionSites.Count == 3)
        {
            // Cover the approach to the unguarded anchor instead of clustering at the sentry.
            lookout = Around(_placeMissionSites[0]);
            front = Around(_placeMissionSites[_activeFight.Id == "abbey_stores" ? 1 : 2]);
        }
        var rear = Around(home);
        var watch = post.HasValue ? WalkField(post.Value, reserved) : null;
        var toFire = fire.HasValue ? WalkField(fire.Value, reserved) : null;
        var seats = new TileData[count];
        int mobile = 0;
        bool assignedLookout = false;
        // The seed changes which approach gets the extra mobile unit.
        bool sideFirst = ((uint)MapSeed & 2) != 0;
        var order = Enumerable.Range(0, count)
            .OrderBy(i => i == leader ? 0 : watch != null && i == guard ? 1 : ranges[i] <= 1 ? 2 : 3);
        foreach (int i in order)
        {
            bool commander = i == leader;
            bool sentry = watch != null && i == guard && !commander;
            bool shooter = ranges[i] > 1;
            Dictionary<Vector2I, int> focus;
            if (commander)
                focus = rear;
            else if (sentry)
                focus = watch;
            else if (shooter && !assignedLookout)
            {
                focus = lookout;
                assignedLookout = true;
            }
            else
            {
                int index = mobile++ % 3;
                bool flank = sideFirst ? index == 0 : index == 1;
                focus = index == 2 ? rear : flank ? side : front;
            }

            int range = ranges[i];
            float best = float.NegativeInfinity;
            TileData chosen = null;
            foreach (TileData tile in candidates)
            {
                Vector2I c = tile.Axial;
                int steps = focus.GetValueOrDefault(c, 1000);
                // Spacing and terrain can move the post a few tiles, never
                // across the board for a better view.
                float score = -steps * (sentry ? 8f : 3f) + VistaHash01(c);
                if (capture && sentry && steps <= radius)
                    score += 80;   // the player must dislodge this defender to claim the centre
                // The nearest eligible melee unit runs to the signal. Allow a
                // response before a standard soldier can reach and light it.
                if (!commander && !shooter && toFire != null && toFire.GetValueOrDefault(c) < 6)
                    score -= 60;
                if (toHold != null)
                    score -= 9 * Math.Max(0, radius + 5 - toHold.GetValueOrDefault(c, 100));
                if (stage == 0)
                    score -= 6 * Math.Max(0, 7 - approach[c]);
                foreach (TileData other in seats)
                    if (other != null)
                        score -= Distance(other.Axial, c) switch { 1 => 10, 2 => 3, _ => 0 };

                // Even cover and a perfect lookout cannot recover a larger deficit.
                if (score + (shooter ? 16 : 4) <= best)
                    continue;
                Vector2I closest = party.MinBy(p => Distance(p, c));
                if (CoverBetween(c, closest) != CoverKind.None)
                    score += 4;
                else if (HasAnyCover(c))
                    score += 1;
                foreach (Vector2I from in party)
                {
                    if (!HasLineOfSight(c, from))
                        continue;
                    score -= 3;
                    if (Distance(c, from) <= range + (tile.Height > Tiles[from].Height ? 1 : 0))
                        score -= 18;
                }
                if (shooter && score + 12 > best)
                    score += LookoutScore(tile, range, approach);
                if (score <= best)
                    continue;
                best = score;
                chosen = tile;
            }
            seats[i] = chosen;
            candidates.Remove(chosen);
        }
        return seats.ToList();
    }

    // Look for a real line into the approach, not a view of an empty
    // basin. Use the same height bonus and directional cover as combat.
    private int LookoutScore(TileData tile, int range, Dictionary<Vector2I, int> approach)
    {
        Vector2I c = tile.Axial;
        int visible = 0;
        int advantage = 0;
        foreach (var (at, depth) in approach)
        {
            if (depth >= approach[c])
                continue;
            int reach = range + (tile.Height > Tiles[at].Height ? 1 : 0);
            int distance = Distance(c, at);
            if (distance < 2 || distance > reach || !HasLineOfSight(c, at)
                || CoverBetween(at, c) == CoverKind.High)
                continue;
            visible++;
            if (tile.Height > Tiles[at].Height)
                advantage = 4;
            if (visible >= 4 && advantage > 0)
                break;
        }
        return Math.Min(4, visible) * 2 + advantage;
    }
}
