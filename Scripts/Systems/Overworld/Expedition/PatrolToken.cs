using Godot;
using System.Collections.Generic;

// ============================================================
// PatrolToken.cs
//
// Purpose:        A mobile faction token on the 2D overworld.
//                 Owned by OverworldFactionManager. On each
//                 world tick (one per player step), the patrol
//                 either hunts toward the player (if within
//                 DetectionRange hexes) or wanders seeded
//                 territory around its home coord. Fog-aware:
//                 visible only in Revealed hexes, ghosted in
//                 Silhouette hexes, hidden otherwise.
//
//                 Rendering: upward-pointing triangle (visually
//                 distinct from the party token's circle) in
//                 the archmage faction's color. Animates
//                 smoothly toward the logical position, matching
//                 the party token's movement pattern.
//
//                 One PatrolToken per patrol unit. Combat
//                 triggers when the token and party share a
//                 coord. That is handled by FactionManager, not here.
// Layer:          UI / System
// Collaborators:  OverworldFactionManager.cs (owner + ticker),
//                 OverworldHexGrid.cs (coord helpers),
//                 OverworldHex.cs (terrain + fog state)
// ============================================================

/// <summary>Mobile faction patrol on the overworld. Hunts the player when within detection range; otherwise wanders seeded territory. Fog-aware visibility.</summary>
public partial class PatrolToken : Node2D
{
    // ── Constants ─────────────────────────────────────────────────────────
    private const int DetectionRange = 8;     // hexes within which the patrol spots you
    private const int HomeRange = 4;          // legacy wander radius (pre-detection only)
    private const int LoseInterestRange = 14; // once committed, only gives up beyond this

    // ── Public state ──────────────────────────────────────────────────────
    public Vector2I CurrentCoord { get; private set; }
    public string ArchmageId { get; private set; } = "";

    // ── Step 4 (convergence spec): injected queries ──────────────────────
    // Passability and fog-visibility read DATA through these, wired by
    // OverworldFactionManager from ExpeditionManager's seams. Null (isolation)
    // falls back to the old node reads.

    /// <summary>World tile at a grid-local coord, or null off-world.</summary>
    public System.Func<Vector2I, WorldTile?> TileQuery;

    // ── Patrol logic ──────────────────────────────────────────────────────
    private OverworldHexGrid _grid;
    private Vector2I _homeCoord;
    private Vector2I _prevCoord;
    private bool _committed = false;          // true once it has spotted the player
    private RandomNumberGenerator _rng;

    // ── S3: spell-imposed stun (Stasis Snare / Fulminant Charge) ──────────
    // Distinct from disengagement: a stunned patrol HOLDS POSITION (it does
    // not rout home) and resumes exactly where it froze. Delay, not removal (G3).
    private int _stunSteps;

    // ── The field, P5 (province_field_v1, F9): a patrol shows what it is doing ──
    public enum PatrolIntent { Patrolling, Hunting, Raiding, GoingHome, Recovering, Held, Lured }

    /// <summary>What the patrol did with its last tick, and where that takes it.</summary>
    public PatrolIntent Intent { get; private set; } = PatrolIntent.Patrolling;
    public Vector2I IntentTarget { get; private set; }

    /// <summary>Field rules: a hunt runs out of wind, and an idle patrol raids. Set by
    /// OverworldFactionManager each tick. False on a castle run, which plays as before.</summary>
    public bool FieldRules;

    /// <summary>The site this patrol is walking to take, or null. Set by the manager.</summary>
    public Vector2I? RaidTarget;

    /// <summary>True once the patrol has stood on its raid target long enough to take it.
    /// The manager reads it, tells the expedition and calls ClearRaid.</summary>
    public bool RaidDone { get; private set; }

    /// <summary>Steps a field patrol will chase before it loses the trail.</summary>
    public const int HuntStamina = 12;
    /// <summary>Steps it then ignores the party.</summary>
    public const int GiveUpRest = 6;
    /// <summary>Ticks a patrol stands on a site before the site is gone.</summary>
    public const int RaidTicks = 2;

    // ── Rival archmages R2: how the patrol's realm has told it to behave ──
    /// <summary>Normal walks its beat. Hunter sees farther and chases longer. Raider takes
    /// small sites. Sentry sees less far and stays near home.</summary>
    public enum PatrolPosture { Normal, Hunter, Raider, Sentry }

    /// <summary>Set by OverworldFactionManager each tick from the ruler's plan.</summary>
    public PatrolPosture Posture = PatrolPosture.Normal;

    /// <summary>P7a2 (ruling RA3): false for a patrol whose realm is not Hostile to the guild.
    /// It never commits to a hunt. Set by OverworldFactionManager each tick.</summary>
    public bool HuntsParty = true;

    private int Detection => Posture == PatrolPosture.Hunter ? 10
                           : Posture == PatrolPosture.Sentry ? 6 : DetectionRange;
    private int Stamina => Posture == PatrolPosture.Hunter ? 18 : HuntStamina;

    private int _huntSteps;

    /// <summary>SP3 (Foreboding): steps a hunt has left before the patrol loses the trail.</summary>
    public int HuntStepsLeft => Mathf.Max(0, Stamina - _huntSteps);

    // SP3 (Beast Envoy): a lured patrol walks to the lure and forgets the party meanwhile.
    private int _lureSteps;
    private Vector2I _lureCoord;

    public void Lure(Vector2I coord, int steps)
    {
        _lureCoord = coord;
        _lureSteps = Mathf.Max(_lureSteps, steps);
        _committed = false;
        _huntSteps = 0;
    }
    private int _raidWait;
    private int _raidStall;

    public void ClearRaid()
    {
        RaidTarget = null;
        RaidDone = false;
        _raidWait = 0;
        _raidStall = 0;
    }

    /// <summary>True while frozen by a spell/trap: no move, no hunt, no capture.</summary>
    public bool IsStunned => _stunSteps > 0;

    /// <summary>Freeze in place for N party steps (does not stack; keeps the longer).</summary>
    public void Stun(int steps) => _stunSteps = System.Math.Max(_stunSteps, steps);

    // ── Disengagement after capture ─────────────────────────────────────────

    private int _recoveryCooldown; // steps during which the patrol stays home and won't hunt/capture

    /// <summary>True while routed and recovering, so it will not hunt or capture.</summary>
    public bool IsDisengaged => _recoveryCooldown > 0;

    /// <summary>Remaining recovery steps. Saved/restored across combat scene swaps.</summary>
    public int RecoveryCooldown => _recoveryCooldown;

    /// <summary>Restore a remaining cooldown without moving the token (position is restored separately).</summary>
    public void SetRecoveryCooldown(int steps) => _recoveryCooldown = Mathf.Max(0, steps);

    // ═══════════════════════════════════════════════════════════════════════
    // Setup
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Call once after adding this node to the scene. Must be called before
    /// the first Tick so the grid reference and RNG are ready.
    /// </summary>
    public void Initialize(
        OverworldHexGrid grid,
        Vector2I startCoord,
        Vector2I homeCoord,
        string factionColorHex,
        string archmageId,
        int seed)
    {
        _grid = grid;
        CurrentCoord = startCoord;
        _prevCoord = startCoord;
        _homeCoord = homeCoord;
        ArchmageId = archmageId;


        _rng = new RandomNumberGenerator();
        _rng.Seed = (ulong)seed;

    }

    // ═══════════════════════════════════════════════════════════════════════
    // World tick
    // ═══════════════════════════════════════════════════════════════════════

    public void Tick(Vector2I playerCoord)
    {
        if (_grid == null)
            return;

        // S3: stunned, so hold position, no hunt, no capture. Ticks down per
        // party step and resumes exactly where it froze.
        if (_stunSteps > 0)
        {
            _stunSteps--;
            Intent = PatrolIntent.Held;
            IntentTarget = CurrentCoord;
            return;
        }

        // Routed and recovering: hold at home, ignore the player.
        if (_recoveryCooldown > 0)
        {
            _recoveryCooldown--;
            Intent = PatrolIntent.Recovering;
            IntentTarget = _homeCoord;
            Vector2I home = _grid.Distance(CurrentCoord, _homeCoord) > 0
                ? StepToward(CurrentCoord, _homeCoord)
                : Wander();
            if (home != CurrentCoord)
                MoveTo(home);
            return;
        }

        // SP3 (Beast Envoy): lured. It follows the beast and does not look for the party.
        if (_lureSteps > 0)
        {
            _lureSteps--;
            _committed = false;
            _huntSteps = 0;
            Intent = PatrolIntent.Lured;
            IntentTarget = _lureCoord;
            Vector2I toLure = StepToward(CurrentCoord, _lureCoord);
            if (toLure != CurrentCoord)
                MoveTo(toLure);
            return;
        }

        int distToPlayer = _grid.Distance(CurrentCoord, playerCoord);

        // S3 (Veil, Enchanter): the party is imperceptible, so detection fails
        // and a committed hunter loses the trail. The patrol keeps its route;
        // interception simply fails (G3). Checked here so the pursuit logic
        // below sees a world without the party in it.
        if (OverworldSpellEffects.VeilActive() || !HuntsParty)   // P7a2
            _committed = false;
        // Spot the player within detection range → commit to the hunt.
        else if (distToPlayer <= Detection)
            _committed = true;
        // Lose the trail only if the player breaks well clear.
        else if (_committed && distToPlayer > LoseInterestRange)
            _committed = false;

        // P5: in the field a hunt runs out of wind. After HuntStamina steps the patrol
        // loses the trail and ignores the party for GiveUpRest steps, so a chase can be
        // outlasted as well as outrun.
        if (FieldRules && _committed)
        {
            _huntSteps++;
            if (_huntSteps > Stamina)
            {
                _committed = false;
                _huntSteps = 0;
                _recoveryCooldown = GiveUpRest;
                Intent = PatrolIntent.Recovering;
                IntentTarget = _homeCoord;
                return;
            }
        }
        else
        {
            _huntSteps = 0;
        }

        Vector2I next;
        if (_committed)
        {
            // Relentless pursuit, with no home leash. Equal speed means it shadows a
            // moving player and closes on a dithering one.
            next = StepToward(CurrentCoord, playerCoord);
            Intent = PatrolIntent.Hunting;
            IntentTarget = playerCoord;
        }
        else if (FieldRules && RaidTarget.HasValue)
        {
            // P5: an idle patrol walks to a small site and takes it.
            Intent = PatrolIntent.Raiding;
            IntentTarget = RaidTarget.Value;
            if (CurrentCoord == RaidTarget.Value)
            {
                next = CurrentCoord;
                _raidWait++;
                if (_raidWait >= RaidTicks)
                {
                    RaidDone = true;
                }
            }
            else
            {
                next = StepToward(CurrentCoord, RaidTarget.Value);
                if (next == CurrentCoord)
                {
                    _raidStall++;
                    if (_raidStall > 3)
                    {
                        ClearRaid();   // no way through: give the site up
                    }
                }
            }
        }
        else if (_grid.Distance(CurrentCoord, _homeCoord) > HomeRange)
        {
            next = StepToward(CurrentCoord, _homeCoord);    // drift back to territory
            Intent = PatrolIntent.GoingHome;
            IntentTarget = _homeCoord;
        }
        else
        {
            next = Wander();
            Intent = PatrolIntent.Patrolling;
            IntentTarget = next;
        }

        if (next != CurrentCoord)
            MoveTo(next);
    }

    /// <summary>
    /// Routs the patrol after a fight: teleports it home (its archmage's
    /// territory) and suppresses hunting/capture for <paramref name="cooldownSteps"/>
    /// player steps. After that it resumes patrolling automatically.
    /// </summary>
    public void Disengage(int cooldownSteps)
    {
        _recoveryCooldown = cooldownSteps;
        _committed = false;
        TeleportTo(_homeCoord); // ← swap _homeCoord for an archmage-seat coord if you add one
    }

    /// <summary>Force the token to a specific coord (used when restoring from combat).</summary>
    public void TeleportTo(Vector2I coord)
    {
        CurrentCoord = coord;
        _prevCoord = coord;
    }

    public bool IsOnSameHex(Vector2I coord) => CurrentCoord == coord;

    // ═══════════════════════════════════════════════════════════════════════
    // Movement helpers
    // ═══════════════════════════════════════════════════════════════════════

    private void MoveTo(Vector2I coord)
    {
        _prevCoord = CurrentCoord;
        CurrentCoord = coord;
    }

    /// <summary>
    /// Returns the passable neighbor of <c>from</c> that minimises hex
    /// distance to <c>target</c>. Returns <c>from</c> if no passable
    /// neighbor is closer (the patrol is already adjacent or blocked).
    /// </summary>
    private Vector2I StepToward(Vector2I from, Vector2I target)
    {
        var neighbors = _grid.GetNeighbors(from);
        Vector2I best = from;
        int bestDist = _grid.Distance(from, target);

        foreach (var n in neighbors)
        {
            if (!IsPassable(n))
                continue;
            int d = _grid.Distance(n, target);
            if (d < bestDist)
            { bestDist = d; best = n; }
        }

        return best;
    }

    /// <summary>
    /// Picks a random passable neighbor, preferring not to immediately
    /// backtrack to the previous position.
    /// </summary>
    /// <summary>How heavily a wandering patrol prefers road ground. Higher once
    /// the patrol is already ON a road, so a patrol that reaches one tends to walk
    /// it rather than drift off at the first junction. Spawn weighting alone would
    /// put patrols near roads and then let them wander away; this is what keeps
    /// the roads actually watched over a sortie.
    ///
    /// <para>A corridor tile has two road neighbours, so at OnRoadWeight 8 that is
    /// 16 weighted road entries against roughly three ordinary ones: a patrol on a
    /// road stays on it about 84 percent of the time, and still leaves.</para></summary>
    private const int RoadWanderWeight = 4;
    private const int RoadWanderWeightOnRoad = 8;

    private bool TileHasRoad(Vector2I coord)
    {
        if (TileQuery == null)
        {
            return false;
        }
        var t = TileQuery(coord);
        return t.HasValue && t.Value.RoadEdges != 0;
    }

    private Vector2I Wander()
    {
        var neighbors = _grid.GetNeighbors(CurrentCoord);
        var candidates = new List<Vector2I>();

        int roadWeight = TileHasRoad(CurrentCoord) ? RoadWanderWeightOnRoad : RoadWanderWeight;

        foreach (var n in neighbors)
        {
            if (!IsPassable(n))
                continue;
            if (n == _prevCoord)
                continue; // avoid immediate backtrack
            candidates.Add(n);

            // Roads are the routes worth watching, so a wandering patrol drifts
            // onto them and then along them.
            if (TileHasRoad(n))
            {
                for (int extra = 1; extra < roadWeight; extra++)
                {
                    candidates.Add(n);
                }
            }
        }

        // If nothing available except the previous hex, allow backtracking
        if (candidates.Count == 0)
        {
            foreach (var n in neighbors)
                if (IsPassable(n))
                    candidates.Add(n);
        }

        if (candidates.Count == 0)
            return CurrentCoord;
        return candidates[(int)(_rng.Randi() % (uint)candidates.Count)];
    }

    private bool IsPassable(Vector2I coord)
    {
        // Step 4: the loaded gate is EXPLICIT. This is the simulation LOD
        // (patrols freeze when their ground unloads), no longer an accident
        // of node existence at the read site.
        if (!_grid.Hexes.ContainsKey(coord))
            return false;
        // S3 (Thornwall, Druid): spell-denied hexes are impassable to
        // patrols only, since the party walks them freely.
        if (OverworldSpellEffects.HexBlockedForPatrols(coord))
            return false;
        // Terrain from the WORLD when wired; node fallback in isolation.
        if (TileQuery != null)
        {
            var t = TileQuery(coord);
            return t.HasValue && !t.Value.IsWater &&
                   t.Value.Terrain != OverworldHex.TerrainType.Mountain;
        }
        return _grid.Hexes.TryGetValue(coord, out var hex) &&
               hex.IsWater == false &&
               hex.Terrain != OverworldHex.TerrainType.Mountain;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Visual helpers
    // ═══════════════════════════════════════════════════════════════════════

}
