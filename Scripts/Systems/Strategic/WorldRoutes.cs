using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// WorldRoutes.cs
//
// Purpose:        The route searches the world map shares: how many hops
//                 lie between provinces, how far every tile is from one
//                 destination, and the corridor a march leaves charted.
//                 What a step costs and which ground can be walked stay
//                 with the caller, because a party on foot, the castle
//                 and the Keeper do not travel alike.
// Layer:          System (strategic)
// Collaborators:  FieldMarch, CastleMarch, CastleHops, KeeperHunt,
//                 KingdomTickSimulation.Fronts
// ============================================================

public static class WorldRoutes
{
    /// <summary>Hops from one province to every other on the graph; -1 where none reaches,
    /// and -1 throughout when <paramref name="from"/> is no province.</summary>
    public static int[] ProvinceHops(WorldData world, int from)
    {
        var hops = new int[world.Provinces.Count];
        Array.Fill(hops, -1);
        if (from < 0 || from >= hops.Length)
        {
            return hops;
        }
        hops[from] = 0;
        var queue = new Queue<int>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            int at = queue.Dequeue();
            foreach (int next in world.Provinces[at].Neighbors)
            {
                if (next < 0 || next >= hops.Length || hops[next] >= 0)
                {
                    continue;
                }
                hops[next] = hops[at] + 1;
                queue.Enqueue(next);
            }
        }
        return hops;
    }

    /// <summary>The cost of the cheapest way from every tile to one destination, found by
    /// walking back from it. <paramref name="stepCost"/> prices one step in the direction of
    /// travel, from the first tile onto the second. -1 marks a tile with no way there.</summary>
    public static int[] CostsTo(WorldData world, int toX, int toY,
                                Func<int, int, bool> walkable,
                                Func<int, int, int, int, int> stepCost)
    {
        var cost = new int[world.Width * world.Height];
        Array.Fill(cost, -1);
        var frontier = new PriorityQueue<(int x, int y), int>();
        cost[toY * world.Width + toX] = 0;
        frontier.Enqueue((toX, toY), 0);
        while (frontier.TryDequeue(out var cell, out int soFar))
        {
            if (soFar > cost[cell.y * world.Width + cell.x])
            {
                continue;
            }
            foreach (var (nx, ny) in HexCoord.Neighbors(cell.x, cell.y, world.Width, world.Height))
            {
                if (!walkable(nx, ny))
                {
                    continue;
                }
                int total = soFar + stepCost(nx, ny, cell.x, cell.y);
                int at = ny * world.Width + nx;
                if (cost[at] < 0 || total < cost[at])
                {
                    cost[at] = total;
                    frontier.Enqueue((nx, ny), total);
                }
            }
        }
        return cost;
    }

    /// <summary>Write Charted along the straight line between two tiles, this many tiles to
    /// each side. Sampled by interpolating axial coordinates rather than walking a true hex
    /// line: this paints a fog corridor, not a path, and being a tile out at its edges
    /// changes nothing a player can perceive. Only Unseen ground is written, never Explored:
    /// walking past a place is not working it.</summary>
    public static void ChartCorridor(WorldData world, int fromX, int fromY, int toX, int toY, int radius)
    {
        int steps = world.HexDistance(fromX, fromY, toX, toY);
        if (steps <= 0)
        {
            return;
        }

        foreach (var (col, row) in StraightLine(world, fromX, fromY, toX, toY))
        {
            foreach (var (cx, cy) in world.Disc(col, row, radius))
            {
                if (world.TryIndex(cx, cy, out int idx)
                    && world.Tiles[idx].Discovery == TileDiscovery.Unseen)
                {
                    world.Tiles[idx].Discovery = TileDiscovery.Charted;
                }
            }
        }
    }

    /// <summary>One tile for every step of the straight line between two tiles, both ends
    /// included. Tiles off the map are the caller's to skip.</summary>
    public static IEnumerable<(int x, int y)> StraightLine(WorldData world, int fromX, int fromY, int toX, int toY)
    {
        int steps = world.HexDistance(fromX, fromY, toX, toY);
        var (aq, ar) = HexCoord.OffsetToAxial(fromX, fromY);
        var (bq, br) = HexCoord.OffsetToAxial(toX, toY);
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 1f : (float)i / steps;
            yield return HexCoord.AxialToOffset(Mathf.RoundToInt(Mathf.Lerp(aq, bq, t)),
                                                Mathf.RoundToInt(Mathf.Lerp(ar, br, t)));
        }
    }
}
