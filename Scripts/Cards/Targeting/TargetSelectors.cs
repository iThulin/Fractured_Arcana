using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// TargetSelectors.cs
//
// Purpose:        All ITargetSelector implementations. Each
//                 class corresponds to one registered targeter
//                 type ("self", "unit", "tile", "aoe", "cone",
//                 "ring", "line", "by_tag", "nearest_to_target",
//                 "adjacent_to_target", "element_tile",
//                 "empty_tile", "none").
// Layer:          Targeting
// Collaborators:  ScriptingInterfaces.cs (ITargetSelector,
//                 TargetSet), TargetingHelpers.cs (shared
//                 utilities), HexDirection.cs (direction math),
//                 JsonCardLoader.cs (RegisterBuiltins maps JSON
//                 type strings to these classes),
//                 GameState.cs (Grid, UnitsInPlay,
//                 ActiveCasterUnit, RetargetOrigin)
// See:            README §5.3 (Targeting Types)
// ============================================================
//
// All shape-based selectors share a common pattern:
//   1. Find the caster unit and origin
//   2. Determine an aim point (from RetargetOrigin, or fallback)
//   3. Build a set of coordinates from that shape
//   4. Optionally filter to units on those tiles, with team filter
// Helpers in HexDirection and TargetingHelpers handle steps 1, 2, and 4.

// ── Two-step (interactive) selectors ────────────────────────────────────
//
// Post-cast player choice, part 1 (2026-07-28). Cards whose text says "in a
// direction you choose" or "move it up to N tiles" need TWO picks, not one.
//
// The ruling that shapes these: both picks happen at CAST time, not at
// resolution. The destination is knowable before the card reaches the stack, and
// this engine's stack is MTG-derived: targets are chosen when the spell is cast
// and are public information from that moment. Three things fall out of that,
// all of them wanted:
//   · a Reaction can respond to WHERE the push is going, not just that it happened
//   · the R22 drag preview can model the outcome, which it structurally cannot do
//     for a choice made after resolution has begun
//   · nothing in IEffect, Resolver or the stack changes. This is an input-layer
//     feature wearing a targeter's clothes
//
// Choices whose INFORMATION does not exist until resolution (scry's "look at the
// top 3") are a genuinely different problem and do NOT belong here.
//
// TargetSet convention for both: Items[0] is the victim Unit, Items[1] is the
// chosen TileData. Effects read them positionally; CombatManager guarantees the
// order and validates both picks before the cast is attempted.

/// <summary>Base for targeters the DRAG PATH drives interactively. Select() is
/// deliberately a hard failure: these can only be filled by CombatManager's
/// two-step input flow, and an AI or scripted cast reaching here means a card was
/// authored with an interactive targeter and then handed to a non-interactive
/// caster. Failing loudly beats silently targeting nothing.</summary>
public abstract class SelectTwoStepTarget : ITargetSelector
{
    public bool enemyOnly;
    public bool friendlyOnly;
    public bool constructsOnly;
    public int range;

    protected SelectTwoStepTarget(bool enemyOnly, int range,
                                  bool friendlyOnly = false, bool constructsOnly = false)
    {
        this.enemyOnly = enemyOnly;
        this.friendlyOnly = friendlyOnly;
        this.constructsOnly = constructsOnly;
        this.range = range;
    }

    /// <summary>Player-facing prompt for the second pick, shown in the action log.</summary>
    public abstract string StepTwoPrompt { get; }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = null;
        GD.PrintErr($"[Targeting] {GetType().Name} is interactive and cannot be resolved " +
                    "by a non-interactive cast (AI, scripted, or Rules.TryCast). " +
                    "Cards using it must be cast by the player.");
        return false;
    }
}

/// <summary>Pick a unit, then a DESTINATION TILE within <see cref="destRange"/> of
/// that unit. "Move a construct you control up to 3 tiles."</summary>
public sealed class SelectUnitThenTileTarget : SelectTwoStepTarget
{
    public int destRange;
    /// <summary>Any tile within reach, occupied ones included (Borrowed Will picks a
    /// tile to strike, not a place to stand).</summary>
    public bool anyTile;
    /// <summary>The destination is measured from the caster, not the victim (Purloin).</summary>
    public bool fromCaster;

    public SelectUnitThenTileTarget(bool enemyOnly = true, int range = 4, int destRange = 2,
                                    bool friendlyOnly = false, bool constructsOnly = false)
        : base(enemyOnly, range, friendlyOnly, constructsOnly)
    {
        this.destRange = destRange;
    }

    public override string StepTwoPrompt => anyTile ? "Click the tile it will strike." : "Click a destination tile.";
}

/// <summary>Pick a unit, then a SECOND unit within <see cref="destRange"/> of the caster.
/// Phase Shift (swap any two units), First Layer (swap two enemies' locked tiles). The
/// TargetSet is [first unit, second unit's tile]; effects resolve the tile's occupant.</summary>
public sealed class SelectUnitThenUnitTarget : SelectTwoStepTarget
{
    public int destRange;

    public SelectUnitThenUnitTarget(bool enemyOnly = false, int range = 4, int destRange = 4)
        : base(enemyOnly, range)
    {
        this.destRange = destRange;
    }

    public override string StepTwoPrompt => enemyOnly ? "Click a second enemy." : "Click a second unit.";
}

/// <summary>Pick a tile, then a SECOND tile. With <see cref="friendlyGlyphs"/>, both must
/// hold one of the caster's glyphs (Glyph Warp). The TargetSet is [first tile, second tile].
/// The first pick is the drop, so it starts from a tile rather than a unit.</summary>
public sealed class SelectTileThenTileTarget : SelectTwoStepTarget
{
    public int destRange;
    public bool friendlyGlyphs;

    public SelectTileThenTileTarget(int range = 4, int destRange = 99, bool friendlyGlyphs = true)
        : base(false, range)
    {
        this.destRange = destRange;
        this.friendlyGlyphs = friendlyGlyphs;
    }

    public override string StepTwoPrompt => friendlyGlyphs
        ? "Click a second tile with one of your glyphs."
        : "Click a second tile.";
}

/// <summary>Pick a unit, then an ADJACENT tile of that unit naming the direction to
/// shove it. "Push an enemy 2 tiles in a direction you choose." The adjacent tile
/// is the AIM, not the destination. The effect walks <c>tiles</c> steps along that
/// axis and stops on the first blocker, exactly as the derived-direction push does.</summary>
public sealed class SelectUnitThenDirectionTarget : SelectTwoStepTarget
{
    public SelectUnitThenDirectionTarget(bool enemyOnly = true, int range = 4,
                                        bool friendlyOnly = false, bool constructsOnly = false)
        : base(enemyOnly, range, friendlyOnly, constructsOnly) { }

    public override string StepTwoPrompt => "Click a tile beside it to aim the shove.";
}

// ── Single-target selectors ─────────────────────────────────────────────

/// <summary>Picks the single nearest unit to the caster within <see cref="range"/>, optionally filtered to enemies or friendlies. LOS flag is plumbed through but not yet enforced.</summary>
public sealed class SelectUnitTarget : ITargetSelector
{
    public bool enemyOnly;
    public int range;
    public bool los;
    public bool friendlyOnly;
    public bool constructsOnly;
    public bool spiritsOnly;

    /// <summary>Arc by default: school magic goes over low walls. A card sets
    /// <c>"delivery": "bolt"</c> to fly straight and respect cover like an arrow.</summary>
    public Delivery delivery = Delivery.Arc;

    public SelectUnitTarget(bool enemyOnly = true, int range = 4, bool los = true, bool friendlyOnly = false,
                            Delivery delivery = Delivery.Arc)
    {
        this.enemyOnly = enemyOnly;
        this.range = range;
        this.los = los;
        this.friendlyOnly = friendlyOnly;
        this.delivery = delivery;
    }

    /// <summary>True when a Bolt from <paramref name="from"/> cannot reach a unit on
    /// <paramref name="to"/> because High cover faces the shooter. Arcs never fail this.</summary>
    public bool BlockedByCover(HexGridManager grid, Vector2I from, Vector2I to)
        => delivery == Delivery.Bolt && grid.CoverBetween(to, from) == CoverKind.High;

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null || s.UnitsInPlay == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        var center = casterUnit.CurrentTile.Axial;
        Unit best = null;
        int bestDist = int.MaxValue;

        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null) continue;
            if (unit == casterUnit) continue;
            if (!TargetingHelpers.PassesTeamFilter(unit, casterUnit, enemyOnly, friendlyOnly)) continue;
            if (constructsOnly && !unit.IsConstruct) continue;
            if (spiritsOnly && !(unit.IsSpirit && unit.SummonerTeamId == casterUnit.TeamId)) continue;

            int dist = s.Grid.Distance(center, unit.CurrentTile.Axial);
            if (dist > range) continue;

            // E1: honour the card's line-of-sight flag (was plumbed, never checked).
            if (los && !s.Grid.HasLineOfSight(center, unit.CurrentTile.Axial)) continue;
            if (BlockedByCover(s.Grid, center, unit.CurrentTile.Axial)) continue;

            if (dist < bestDist) { bestDist = dist; best = unit; }
        }

        if (best == null) return false;
        targets.Items.Add(best);
        targets.Delivery = delivery;
        return true;
    }
}

/// <summary>Picks a single tile: the player's clicked aim point if available, otherwise the caster's own tile.</summary>
public sealed class SelectTileTarget : ITargetSelector
{
    public int range;

    public SelectTileTarget(int r = 4) { range = r; }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        // Prefer the player's clicked tile if available
        if (TargetingHelpers.TryGetAim(s, out var aim))
        {
            var aimedTile = s.Grid.GetTile(aim);
            if (aimedTile != null)
            {
                targets.Items.Add(aimedTile);
                return true;
            }
        }

        // Fallback: caster's own tile
        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;
        targets.Items.Add(casterUnit.CurrentTile);
        return true;
    }
}

/// <summary>Collects every unoccupied, unblocked tile within <see cref="Range"/> of the caster. Used as the candidate set for summon-style spells.</summary>
public sealed class SelectEmptyTileTarget : ITargetSelector
{
    public int Range;
    public SelectEmptyTileTarget(int range) { Range = range; }

    public bool Select(GameState s, Entity caster, out TargetSet result)
    {
        result = new TargetSet();
        var casterUnit = s.ActiveCasterUnit;
        if (casterUnit?.CurrentTile == null) return false;

        foreach (var kvp in s.Grid.Tiles)
        {
            if (s.Grid.Distance(casterUnit.CurrentTile.Axial, kvp.Key) <= Range
                && kvp.Value.Occupant == null
                && !kvp.Value.IsBlocked)
            {
                result.Items.Add(kvp.Value);
            }
        }

        return result.Items.Count > 0;
    }
}

/// <summary>Targets the caster itself. Used by self-buff and transform effects.</summary>
public sealed class SelectSelfTarget : ITargetSelector
{
    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        targets.Items.Add(caster);
        return true;
    }
}

/// <summary>Without a filter, an empty set that still counts as a successful selection, for
/// board-wide effects that read world state themselves. With <see cref="EnemiesOnly"/>, every
/// enemy standing on the board.</summary>
public sealed class SelectGlobalTarget : ITargetSelector
{
    public bool EnemiesOnly;

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (!EnemiesOnly)
            return true;
        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (s?.UnitsInPlay != null)
            foreach (var unit in s.UnitsInPlay)
                if (unit != null && unit.Stats.IsAlive && unit.CurrentTile != null
                    && TargetingHelpers.PassesTeamFilter(unit, casterUnit, true))
                    targets.Items.Add(unit);
        return targets.Items.Count > 0;
    }
}

/// <summary>Packages a tag string into the target set so downstream effects can read it. Does NOT iterate units. That's the effect's responsibility.</summary>
public sealed class SelectByTagTarget : ITargetSelector
{
    public string tag;
    public bool enemyOnly;

    public SelectByTagTarget(string tag, bool enemyOnly = false)
    {
        this.tag = tag;
        this.enemyOnly = enemyOnly;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        targets.Items.Add(tag);
        return true;
    }
}

// ── Shape selectors ─────────────────────────────────────────────────────

/// <summary>Collects every tile and unit within <see cref="Radius"/> hexes of the aim point (or caster if no aim). When <see cref="IncludeTiles"/> is false, only units are returned. Team filter applies to units.</summary>
public sealed class SelectAreaTarget : ITargetSelector
{
    public int Radius;
    public bool EnemiesOnly;
    /// <summary>Above 0, the player picks the centre, up to this many tiles away. At 0 a card
    /// whose main targeting is this burst centres it on the caster.</summary>
    public int AimRange;
    /// <summary>Only the caster's side, the caster included.</summary>
    public bool FriendliesOnly;
    /// <summary>Leaves the caster out, for "allies within N".</summary>
    public bool ExcludeCaster;
    public bool IncludeTiles;

    public SelectAreaTarget(int r, bool enemiesOnly, bool includeTiles)
    {
        Radius = r;
        EnemiesOnly = enemiesOnly;
        IncludeTiles = includeTiles;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        // Aim point: player's dropped tile, or caster's tile as fallback
        Vector2I center;
        if (!TargetingHelpers.TryGetAim(s, out center))
            center = casterUnit.CurrentTile.Axial;

        // Burst fill (cover_and_zoc_v1): the blast spreads through open ground,
        // stops at walls, and climbs low cover one step slower. Raw hex distance
        // went straight through walls, which is why obstacles never shaped a spell.
        var reach = s.Grid.BurstReach(center, Radius);

        if (IncludeTiles)
        {
            foreach (var coord in reach)
            {
                var tile = s.Grid.GetTile(coord);
                if (tile != null)
                    targets.Items.Add(tile);
            }
        }

        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null) continue;
            if (!TargetingHelpers.PassesTeamFilter(unit, casterUnit, EnemiesOnly, FriendliesOnly)) continue;
            if (ExcludeCaster && unit == casterUnit) continue;
            if (reach.Contains(unit.CurrentTile.Axial)) targets.Items.Add(unit);
        }

        targets.Delivery = Delivery.Burst;
        targets.BurstTiles = reach;
        return true;
    }
}

/// <summary>Collects every tile (or its occupant) at exact distance == <see cref="Radius"/> from the aim point. The hollow donut shape; useful for "blast zone surrounds a safe center" effects.</summary>
public sealed class SelectRingTarget : ITargetSelector
{
    public int Radius;
    public bool IncludeTiles;
    public bool EnemiesOnly;

    public SelectRingTarget(int radius = 2, bool includeTiles = true, bool enemiesOnly = false)
    {
        Radius = radius;
        IncludeTiles = includeTiles;
        EnemiesOnly = enemiesOnly;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);

        // Center: aim point if available, else caster
        Vector2I center;
        if (!TargetingHelpers.TryGetAim(s, out center))
        {
            if (casterUnit?.CurrentTile == null) return false;
            center = casterUnit.CurrentTile.Axial;
        }

        // Burst ring: the blast's outer edge after walls and low cover bend it.
        var ring = s.Grid.BurstRing(center, Radius);

        foreach (var kvp in s.Grid.Tiles)
        {
            if (!ring.Contains(kvp.Key)) continue;

            // Hostile rings collect enemy occupants only, never tiles, never
            // the caster's own side (Spores self-poison, PT7 2026-07-12).
            if (EnemiesOnly)
            {
                var occ = kvp.Value.Occupant;
                if (occ != null && occ.Stats.IsAlive
                    && TargetingHelpers.PassesTeamFilter(occ, casterUnit, true))
                    targets.Items.Add(occ);
                continue;
            }

            if (IncludeTiles)
                targets.Items.Add(kvp.Value);
            else if (kvp.Value.Occupant != null && kvp.Value.Occupant.Stats.IsAlive)
                targets.Items.Add(kvp.Value.Occupant);
        }

        targets.Delivery = Delivery.Burst;
        targets.BurstTiles = ring;
        return targets.Items.Count > 0;
    }
}

/// <summary>Projects a straight line from the caster toward the aim point for up to <see cref="Length"/> tiles. Picks direction by axial-snap when the aim lies exactly on an axis, otherwise nearest direction.</summary>
public sealed class SelectLineTarget : ITargetSelector
{
    public int Length;
    public bool EnemiesOnly;
    public bool IncludeTiles;

    public SelectLineTarget(int length = 2, bool enemiesOnly = true, bool includeTiles = false)
    {
        Length = length;
        EnemiesOnly = enemiesOnly;
        IncludeTiles = includeTiles;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        var origin = casterUnit.CurrentTile.Axial;

        // Aim from RetargetOrigin, fall back to nearest enemy
        if (!TargetingHelpers.TryGetAim(s, out var aim))
            aim = TargetingHelpers.FindNearestEnemyCoord(s, casterUnit, origin);
        if (aim == origin) return false;

        int dirIdx = HexDirection.Pick(origin, aim, Length);

        for (int step = 1; step <= Length; step++)
        {
            var coord = origin + HexDirection.All[dirIdx] * step;
            var tile = s.Grid.GetTile(coord);
            if (tile == null) continue;

            // E1: the beam stops at a wall. It hits the blocker's tile, nothing beyond.
            if (tile.BlocksLineOfSight)
            {
                if (IncludeTiles) targets.Items.Add(tile);
                break;
            }

            if (IncludeTiles) targets.Items.Add(tile);

            if (tile.Occupant != null && tile.Occupant.Stats.IsAlive)
            {
                if (!TargetingHelpers.PassesTeamFilter(tile.Occupant, casterUnit, EnemiesOnly)) continue;
                if (!IncludeTiles) targets.Items.Add(tile.Occupant);
            }
        }
        return true;
    }
}

/// <summary>Expanding-cone shape: step 1 is the single forward hex, each subsequent step widens by one hex on each side. Picks direction by axial-snap when possible.</summary>
public sealed class SelectConeTarget : ITargetSelector
{
    public int Range;
    public bool EnemiesOnly;
    public bool IncludeTiles;

    public SelectConeTarget(int range = 3, bool enemiesOnly = true, bool includeTiles = false)
    {
        Range = range;
        EnemiesOnly = enemiesOnly;
        IncludeTiles = includeTiles;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null || s.UnitsInPlay == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        var origin = casterUnit.CurrentTile.Axial;

        if (!TargetingHelpers.TryGetAim(s, out var aim))
            aim = TargetingHelpers.FindNearestEnemyCoord(s, casterUnit, origin);
        if (aim == origin) return false;

        int dirIdx = HexDirection.Pick(origin, aim, Range);
        var coneTiles = BuildConeCoords(origin, dirIdx, Range);
        // A cone is a burst with a direction: it still cannot pour through a wall,
        // and low cover costs it a step of reach on that side.
        coneTiles.IntersectWith(s.Grid.BurstReach(origin, Range));

        if (IncludeTiles)
        {
            foreach (var coord in coneTiles)
            {
                var tile = s.Grid.GetTile(coord);
                // E1: a tile shadowed from the apex by a blocker drops out of the cone.
                if (tile != null && s.Grid.HasLineOfSight(origin, coord)) targets.Items.Add(tile);
            }
        }

        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null) continue;
            if (unit == casterUnit) continue;
            if (!TargetingHelpers.PassesTeamFilter(unit, casterUnit, EnemiesOnly)) continue;

            if (coneTiles.Contains(unit.CurrentTile.Axial)
                && s.Grid.HasLineOfSight(origin, unit.CurrentTile.Axial))
                targets.Items.Add(unit);
        }

        targets.Delivery = Delivery.Burst;
        targets.BurstTiles = coneTiles;
        s.Log($"[ConeTarget] Direction {dirIdx}, range {Range}: found {targets.Items.Count} target(s).");
        return true;
    }

    /// <summary>
    /// Build the hex coords forming a cone of the given range, expanding by 1 each step.
    ///   Step 1: just the forward hex
    ///   Step 2: forward + 1 hex on each side
    ///   Step N: forward + (N-1) hexes on each side
    /// </summary>
    private static HashSet<Vector2I> BuildConeCoords(Vector2I origin, int dirIdx, int range)
    {
        var coords = new HashSet<Vector2I>();
        var forward = HexDirection.All[dirIdx];
        var leftDir = HexDirection.All[(dirIdx + 5) % 6];
        var rightDir = HexDirection.All[(dirIdx + 1) % 6];

        for (int step = 1; step <= range; step++)
        {
            var center = origin + forward * step;
            int spread = step - 1;

            for (int side = -spread; side <= spread; side++)
            {
                Vector2I tile = side == 0
                    ? center
                    : (side < 0 ? center + leftDir * (-side) : center + rightDir * side);
                coords.Add(tile);
            }
        }
        return coords;
    }
}

/// <summary>Collects the six neighbour tiles (or their occupants) of the aim point. Used by splash and "everyone nearby" effects.</summary>
public sealed class SelectAdjacentToTarget : ITargetSelector
{
    public bool IncludeTiles;
    public bool EnemiesOnly;
    /// <summary>The most units it picks.</summary>
    public int Count = 99;

    public SelectAdjacentToTarget(bool includeTiles = true, bool enemiesOnly = false)
    {
        IncludeTiles = includeTiles;
        EnemiesOnly = enemiesOnly;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        if (!TargetingHelpers.TryGetAim(s, out var center)) return false;

        // Only resolved when a team filter is requested; harmless otherwise.
        var casterUnit = EnemiesOnly ? TargetingHelpers.FindCasterUnit(s, caster) : null;

        foreach (var neighbor in s.Grid.GetNeighbors(center))
        {
            var tile = s.Grid.GetTile(neighbor);
            if (tile == null) continue;

            if (IncludeTiles)
                targets.Items.Add(tile);
            else if (tile.Occupant != null && tile.Occupant.Stats.IsAlive
                     && (!EnemiesOnly
                         || TargetingHelpers.PassesTeamFilter(tile.Occupant, casterUnit, true)))
                targets.Items.Add(tile.Occupant);
            if (targets.Items.Count >= Count)
                break;
        }

        return targets.Items.Count > 0;
    }
}

/// <summary>Picks the single nearest enemy to the previous target (used by chain-bounce patterns). Excludes the caster and every unit this cast already picked (<see cref="GameState.RetargetStruck"/>).</summary>
public sealed class SelectNearestToTarget : ITargetSelector
{
    public int Range;
    /// <summary>Picks the nearest of the caster's own side instead of the nearest enemy.</summary>
    public bool FriendliesOnly;

    public SelectNearestToTarget(int range = 3) { Range = range; }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null || s.UnitsInPlay == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit == null) return false;

        // Build exclusion set: don't chain to caster or anyone already hit
        var excluded = new HashSet<Unit> { casterUnit };
        Vector2I origin;

        if (s.RetargetOrigin != null && s.RetargetOrigin.Items.Count > 0)
        {
            // Use previous target as the chain origin
            var prevTarget = TargetingHelpers.ResolveUnit(s, s.RetargetOrigin.Items[0]);
            if (prevTarget?.CurrentTile != null)
            {
                origin = prevTarget.CurrentTile.Axial;
                excluded.Add(prevTarget);
            }
            else
            {
                // The previous target died to the hit before this jump: jump from where it stood.
                origin = s.RetargetOriginCoord ?? casterUnit.CurrentTile?.Axial ?? default;
            }

            // Exclude all previously-hit units so chains don't repeat
            foreach (var obj in s.RetargetOrigin.Items)
            {
                var u = TargetingHelpers.ResolveUnit(s, obj);
                if (u != null) excluded.Add(u);
            }
        }
        else
        {
            if (casterUnit.CurrentTile == null) return false;
            origin = casterUnit.CurrentTile.Axial;
        }

        if (s.RetargetStruck != null)
            excluded.UnionWith(s.RetargetStruck);

        Unit nearest = null;
        int nearestDist = int.MaxValue;

        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null) continue;
            if ((unit.TeamId == casterUnit.TeamId) != FriendliesOnly) continue;
            if (excluded.Contains(unit)) continue;

            int dist = s.Grid.Distance(origin, unit.CurrentTile.Axial);
            if (dist > Range) continue;
            if (dist < nearestDist) { nearestDist = dist; nearest = unit; }
        }

        if (nearest == null) return false;
        targets.Items.Add(nearest);
        return true;
    }
}

/// <summary>Picks a single tile of a named element. Prefers the player's aim point when it matches, otherwise falls back to the nearest matching tile within range.</summary>
public sealed class SelectElementTileTarget : ITargetSelector
{
    public string Element;
    public int Range;

    public SelectElementTileTarget(string element, int range = 6)
    {
        Element = element;
        Range = range;
    }

    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        var center = casterUnit.CurrentTile.Axial;

        TileElementType needed = ElementReactions.ParseElement(Element);

        // Prefer the player's clicked tile if it matches the required element
        if (TargetingHelpers.TryGetAim(s, out var aim))
        {
            var aimedTile = s.Grid.GetTile(aim);
            if (aimedTile?.ElementType == needed)
            {
                targets.Items.Add(aimedTile);
                return true;
            }
        }

        // Fallback: nearest matching tile in range
        TileData best = null;
        int bestDist = int.MaxValue;

        foreach (var kvp in s.Grid.Tiles)
        {
            var tile = kvp.Value;
            if (tile?.ElementType != needed) continue;
            int dist = s.Grid.Distance(center, kvp.Key);
            if (dist > Range) continue;
            if (dist < bestDist) { bestDist = dist; best = tile; }
        }

        if (best == null) return false;
        targets.Items.Add(best);
        return true;
    }
}

/// <summary>
/// Selects the memorial tile nearest to the caster. Used by upgrade tiers that
/// summon "at the nearest other memorial". By resolution time the primary
/// memorial has been consumed, so the nearest remaining one IS the other.
/// JSON: { "type": "nearest_memorial" }
/// </summary>
public sealed class SelectNearestMemorialTarget : ITargetSelector
{
    public bool Select(GameState s, Entity caster, out TargetSet targets)
    {
        targets = new TargetSet();
        if (s?.Grid == null || s.Memorials == null) return false;

        var casterUnit = TargetingHelpers.FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null) return false;

        var center = casterUnit.CurrentTile.Axial;
        TileData best = null;
        int bestDist = int.MaxValue;
        foreach (var tile in s.Memorials.GetAllMemorials())
        {
            int dist = s.Grid.Distance(center, tile.Axial);
            if (dist < bestDist) { bestDist = dist; best = tile; }
        }

        if (best == null) return false;
        targets.Items.Add(best);
        return true;
    }
}
