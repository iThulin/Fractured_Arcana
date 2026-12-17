// ============================================================
// CombatManager.Indirect.cs
// Phase 1 of docs/enemy_combat_integration_v1.md (2026-12-15):
// indirect fire, a range band and an area for an enemy's channelled
// blast. The Ember Adept is the first unit to use all three.
//
// Three things a unit's JSON can now say, each off by default so every
// existing caster behaves as it did:
//
//   "indirect" in behaviorTags
//       Its channelled blast is lobbed. It needs no line of sight when
//       it is aimed or when it lands, so it reaches a unit behind a
//       wall or a house. It still needs range.
//   "minimumRange": N
//       It cannot aim at, or land a blast on, a tile nearer than N.
//       Stand inside that band and it has no bombardment.
//   "areaRadius": N
//       The blast fills the tiles around its centre, through the same
//       burst rules a player's area spell uses (HexGridManager.BurstFill):
//       it washes round a pillar and stops at a wall. Full damage on
//       the centre tile, three fifths (at least 1) on the rest. It hits
//       whoever stands there, its own side included.
//
// A unit with any of the three is "artillery" and picks its own aim
// point (PlanBombardment), scoring each player unit it could centre on:
//
//   A player unit on the centre                 +6
//   Each other player unit in the footprint     +4
//   The centre unit has cover from the caster   +2  (cover is no answer)
//   The centre tile already burns               -1
//   Each of its own side in the footprint       -6
//   The caster itself in the footprint          never
//
// Starting values. The aim point is the tile the unit stands on when the
// channel is planned, and it is locked: the blast does not follow.
// With nothing it can bombard, artillery falls back to a weak direct
// shot at half its attack (it follows its mark and needs sight).
//
// The element a caster leaves (imbueOnHit) is written on the centre
// tile only, hit or miss, as before. The splash leaves none.
//
// A blast moved in time (Defer, Advance) splashes too (SplashBlastNow).
//
// Layer:          System (combat AI and resolution)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanWizard,
//                 ExecuteChannelRelease, ResolveStrike), HexGridManager
//                 (BurstFill, CoverBetween, HasLineOfSight),
//                 UnitDefinition / Unit (MinimumRange, AreaRadius)
// ============================================================

using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class CombatManager
{
    private const int BombardCentre = 6;
    private const int BombardExtra = 4;
    private const int BombardBehindCover = 2;
    private const int BombardAlreadyBurning = 1;
    private const int BombardOwnSide = 6;

    /// <summary>Counts every strike that reached ResolveStrike. A blast that was cancelled
    /// on the stack never gets there, which is how the splash knows not to follow it.</summary>
    private int _strikesResolved;

    private static bool IsIndirect(Unit unit) => unit != null && unit.HasBehaviorTag("indirect");

    /// <summary>True (default): artillery stays where it is when it begins a channel. False: it
    /// repositions to its full range from its target first, as every caster did before
    /// 2026-12-17. That walk could carry it out of range of the aim point it had already
    /// locked, and the blast was then wasted. Kept as a switch so the two can be compared.</summary>
    [Export] public bool ArtilleryHoldsAtChannelStart = true;

    private bool HoldsAtChannelStart(Unit unit) => ArtilleryHoldsAtChannelStart && UsesBombardment(unit);

    /// <summary>Measurement only: why this caster's blast cannot reach a tile from where it
    /// stands. too_far, too_near or no_sight, with the distance. "in_reach" when it can.</summary>
    private string BlastWhyNot(Unit enemy, Vector2I tile)
    {
        if (enemy?.CurrentTile == null)
            return "no_caster";
        var here = enemy.CurrentTile.Axial;
        int dist = grid.Distance(here, tile);
        if (dist > enemy.AttackRange)
            return $"too_far dist={dist}";
        if (dist < enemy.MinimumRange)
            return $"too_near dist={dist}";
        if (!IsIndirect(enemy) && !grid.HasLineOfSight(here, tile))
            return $"no_sight dist={dist}";
        return $"in_reach dist={dist}";
    }

    /// <summary>Artillery: a caster with a lobbed blast, a range band or an area. It aims
    /// through PlanBombardment. Every other caster keeps PlanWizard's nearest target.</summary>
    private static bool UsesBombardment(Unit unit) =>
        unit != null && (IsIndirect(unit) || unit.MinimumRange > 0 || unit.AreaRadius > 0);

    /// <summary>What the tiles around a blast's centre take.</summary>
    private static int BlastSplash(int centreDamage) => Math.Max(1, (centreDamage * 3 + 2) / 5);

    /// <summary>Every tile a blast centred on <paramref name="centre"/> reaches, centre first.</summary>
    private List<Vector2I> BlastFootprint(Unit enemy, Vector2I centre)
    {
        var tiles = new List<Vector2I> { centre };
        if (enemy == null || enemy.AreaRadius <= 0 || grid == null)
            return tiles;
        foreach (var coord in grid.BurstFill(centre, enemy.AreaRadius).Keys)
        {
            if (coord != centre)
                tiles.Add(coord);
        }
        return tiles;
    }

    /// <summary>Whether this caster's blast can be aimed at, or land on, a tile from where
    /// it stands: inside its range, outside its minimum range, and in sight unless lobbed.</summary>
    private bool BlastCanReach(Unit enemy, Vector2I tile)
    {
        if (enemy?.CurrentTile == null)
            return false;
        var here = enemy.CurrentTile.Axial;
        int dist = grid.Distance(here, tile);
        if (dist > enemy.AttackRange || dist < enemy.MinimumRange)
            return false;
        return IsIndirect(enemy) || grid.HasLineOfSight(here, tile);
    }

    /// <summary>An artillery caster's fresh plan: the best aim point it can reach, as a
    /// channel over the whole footprint. With none, a weak direct shot at the nearest unit.</summary>
    private EnemyIntent PlanBombardment(Unit enemy, Unit nearest)
    {
        int centreDamage = (enemy.AttackDamage > 0 ? enemy.AttackDamage : 4) + ChannelReleaseBonus;
        var here = enemy.CurrentTile.Axial;

        Unit best = null;
        int bestScore = int.MinValue;
        List<Vector2I> bestFootprint = null;
        foreach (var player in playerUnits)
        {
            if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive
                || player.CurrentTile == null || player.HasStatus("untargetable"))
                continue;
            var centre = player.CurrentTile.Axial;
            if (!BlastCanReach(enemy, centre))
                continue;

            var footprint = BlastFootprint(enemy, centre);
            if (footprint.Contains(here))
                continue;   // it will not drop a blast on itself

            int score = BombardCentre;
            if (grid.CoverBetween(centre, here) != CoverKind.None)
                score += BombardBehindCover;
            if (grid.GetTile(centre)?.IsHazardous ?? false)
                score -= BombardAlreadyBurning;
            foreach (var coord in footprint)
            {
                if (coord == centre)
                    continue;
                var occupant = grid.GetTile(coord)?.Occupant;
                if (occupant == null || !IsInstanceValid(occupant) || !occupant.Stats.IsAlive || occupant.IsMapObject)
                    continue;
                if (occupant.TeamId == enemy.TeamId)
                    score -= BombardOwnSide;
                else if (playerUnits.Contains(occupant))
                    score += BombardExtra;
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = player;
                bestFootprint = footprint;
            }
        }

        if (best != null)
        {
            SetPlanNote(enemy, $"bombard score={bestScore} dist={grid.Distance(here, best.CurrentTile.Axial)}");
            return new EnemyIntent
            {
                Kind = IntentKind.Channel,
                Commitment = enemy.AreaRadius > 0 ? IntentCommitment.Area : IntentCommitment.Tile,
                TargetUnit = best,
                TargetTile = best.CurrentTile.Axial,
                ThreatTiles = bestFootprint,
                Value = centreDamage,
                BaseValue = centreDamage
            };
        }

        // Nothing in its band: a weak direct shot at whoever is nearest.
        string sparkWhy = nearest?.CurrentTile == null ? "no_target" : BlastWhyNot(enemy, nearest.CurrentTile.Axial);
        if (sparkWhy.StartsWith("in_reach"))
            sparkWhy = "own_splash " + sparkWhy;   // in its band, but the blast would catch the caster
        SetPlanNote(enemy, "spark " + sparkWhy);
        if (nearest?.CurrentTile == null)
            return null;
        int spark = Math.Max(1, (enemy.AttackDamage > 0 ? enemy.AttackDamage : 4) / 2);
        var tile = nearest.CurrentTile.Axial;
        return new EnemyIntent
        {
            Kind = IntentKind.RangedAttack,
            TargetUnit = nearest,
            TargetTile = tile,
            ThreatTiles = { tile },
            Value = spark,
            BaseValue = spark
        };
    }

    /// <summary>After a blast has landed on its centre: the tiles around it. Each takes the
    /// splash, whoever stands there. The caster's element is not written by the splash.</summary>
    private async Task SplashBlast(Unit enemy, Vector2I centre, int centreDamage)
    {
        if (SplashBlastNow(enemy, centre, centreDamage))
            await ToSignal(GetTree().CreateTimer(0.25f), "timeout");
    }

    /// <summary>The splash itself, with no wait, for a blast that lands outside an activation
    /// (Defer, Advance). True when there was a footprint to fill. LastStrikeVictim is left on
    /// the centre tile's victim, so the caster's rider still goes to whoever the blast was
    /// aimed at.</summary>
    private bool SplashBlastNow(Unit enemy, Vector2I centre, int centreDamage)
    {
        if (!IsValidActor(enemy) || enemy.AreaRadius <= 0)
            return false;
        var footprint = BlastFootprint(enemy, centre);
        if (footprint.Count <= 1)
            return false;

        int splash = BlastSplash(centreDamage);
        string msg = $"{enemy.Name}'s blast fills {footprint.Count - 1} tile(s) around it for {splash}.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);

        var centreVictim = LastStrikeVictim;
        var element = enemy.ImbueOnHit;
        enemy.ImbueOnHit = TileElementType.None;   // the splash burns people, not ground
        try
        {
            foreach (var coord in footprint)
            {
                if (coord == centre)
                    continue;
                if (!IsValidActor(enemy))
                    break;
                var occupant = grid.GetTile(coord)?.Occupant;
                if (occupant == null || !IsInstanceValid(occupant) || !occupant.Stats.IsAlive)
                    continue;   // empty ground takes nothing
                ResolveStrike(enemy, coord, splash, true, null);
            }
        }
        finally
        {
            if (IsInstanceValid(enemy))
                enemy.ImbueOnHit = element;
            LastStrikeVictim = centreVictim;
        }

        RefreshSelectedUnitUI();
        RefreshEnemyRoster();
        RefreshPlayerUnitBar();
        return true;
    }
}
