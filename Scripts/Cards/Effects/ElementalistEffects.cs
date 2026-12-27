using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ElementalistEffects.cs
//
// Purpose:        Elementalist school effects: terrain/element composites and the
//                 Maelstrom / Avatar persistent auras.
// Layer:          Effects
// Collaborators:  Effect.cs (EffectBase, core leaves),
//                 PersistentEffect.cs (PersistentEffect base),
//                 CardScriptRegistry.Elementalist.cs (registration)
// Notes:          Extracted from Effect.cs / CompositeEffects.cs /
//                 PersistentEffect.cs. A pure move, no behavior change.
// ============================================================

/// <summary>
/// Deterministic element choices (class_identity_elementalist_v1 §4, ruled
/// 2026-10-02: no random element picks). Every effect that used to roll an
/// element reads one of these instead, so the player can plan the board.
/// </summary>
internal static class ElementPick
{
    /// <summary>The four Elementalist tile elements in tie order (Fire, Ice, Storm, Earth).</summary>
    public static readonly TileElementType[] Cycle =
    {
        TileElementType.Fire, TileElementType.Frost,
        TileElementType.Lightning, TileElementType.Earth
    };

    public static TileElementType ToTile(ElementTag e) => e switch
    {
        ElementTag.Fire => TileElementType.Fire,
        ElementTag.Ice => TileElementType.Frost,
        ElementTag.Storm => TileElementType.Lightning,
        ElementTag.Earth => TileElementType.Earth,
        _ => TileElementType.Fire
    };

    /// <summary>The caster's highest-attunement element; Fire for a caster with no Elemental attunement.</summary>
    public static TileElementType Highest(Unit caster)
        => caster?.Attunement is ElementalAttunement a ? ToTile(a.HighestElement()) : TileElementType.Fire;

    /// <summary>The element the caster cast most recently, else their highest.</summary>
    public static TileElementType LastCast(Unit caster)
        => caster?.Attunement is ElementalAttunement a && a.LastCastElement.HasValue
            ? ToTile(a.LastCastElement.Value)
            : Highest(caster);

    /// <summary>Fire and Frost oppose; Storm and Earth oppose. Anything else has no opposite (None).</summary>
    public static TileElementType Opposed(TileElementType t) => t switch
    {
        TileElementType.Fire => TileElementType.Frost,
        TileElementType.Frost => TileElementType.Fire,
        TileElementType.Lightning => TileElementType.Earth,
        TileElementType.Earth => TileElementType.Lightning,
        _ => TileElementType.None
    };

    /// <summary>Concentric rings: ring 0 takes <paramref name="start"/>, each ring
    /// outward takes the next element in <see cref="Cycle"/>. Keeps the "many
    /// elements side by side" payoff of the old random scatter, deterministically.</summary>
    public static TileElementType Ring(TileElementType start, int ring)
    {
        int i = Array.IndexOf(Cycle, start);
        if (i < 0)
            i = 0;
        return Cycle[(i + Math.Max(0, ring)) % Cycle.Length];
    }

    /// <summary>Imbues an element through the reaction-aware write path
    /// (<see cref="ElementReactions.Imbue"/>).</summary>
    /// <summary>How many of <paramref name="tiles"/> are this unit's own tile or next to it: what
    /// "damage per tile" counts, so nobody pays for ground on the far side of the field.</summary>
    public static int Touching(GameState s, Unit unit, HashSet<Vector2I> tiles)
    {
        var at = unit.CurrentTile.Axial;
        int n = tiles.Contains(at) ? 1 : 0;
        foreach (var near in s.Grid.GetNeighbors(at))
            if (tiles.Contains(near))
                n++;
        return n;
    }

    public static void Imbue(TileData tile, TileElementType element, Unit source = null)
        => ElementReactions.Imbue(tile, element, 1.0f, source);
}

/// <summary>Elementalist capstone. Imbues every tile within radius in concentric element rings (starting from the caster's highest element), then damages each enemy by <c>uniqueElementsAdjacent × Damage</c>.</summary>
public sealed class PrimordialSurgeEffect : EffectBase
{
    public int Radius;
    public int Damage;
    /// <summary>Enemies next to this many different elements are Stunned for 1 turn. 0 = never.</summary>
    public int StunThreshold;

    public PrimordialSurgeEffect(int radius = 4, int damage = 4) { Radius = radius; Damage = damage; }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        var center = casterUnit.CurrentTile.Axial;
        var reach = s.Grid.BurstReach(center, Radius);   // walls stop the surge
        var start = ElementPick.Highest(casterUnit);

        // Imbue tiles the surge reaches
        int imbued = 0;
        foreach (var coord in reach)
        {
            var tile = s.Grid.GetTile(coord);
            if (tile == null)
                continue;

            ElementPick.Imbue(tile, ElementPick.Ring(start, s.Grid.Distance(center, coord)), casterUnit);
            imbued++;
        }

        s.Log($"[PrimordialSurge] Imbued {imbued} tiles within {Radius} range in rings from {start}.");

        // Damage enemies based on unique adjacent elements
        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;
            if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
                continue;

            var adjacentElements = new HashSet<TileElementType>();

            if (unit.CurrentTile.ElementType != TileElementType.None)
                adjacentElements.Add(unit.CurrentTile.ElementType);

            foreach (var neighbor in s.Grid.GetNeighbors(unit.CurrentTile.Axial))
            {
                var tile = s.Grid.GetTile(neighbor);
                if (tile != null && tile.ElementType != TileElementType.None)
                    adjacentElements.Add(tile.ElementType);
            }

            int uniqueCount = adjacentElements.Count;
            if (uniqueCount > 0)
            {
                int totalDmg = SpellDamage(s, caster, snap, uniqueCount * Damage);
                unit.ApplyDamage(totalDmg, casterUnit, Delivery.Burst);
                s.Log($"[PrimordialSurge] {unit.Name}: {uniqueCount} element(s), takes {totalDmg} damage.");
                if (StunThreshold > 0 && uniqueCount >= StunThreshold && unit.Stats.IsAlive)
                    unit.ApplyStatus("stunned", 1);
            }
        }
    }
}

/// <summary>Elementalist capstone. Destroys all imbued tiles within radius, deals <c>destroyed × DamagePerTile</c> to every enemy in radius, and draws <c>destroyed / TilesPerDraw</c> cards.</summary>
public sealed class CataclysmEffect : EffectBase
{
    public int Radius;
    public int DamagePerTile;
    public int TilesPerDraw;

    public CataclysmEffect(int radius = 4, int damagePerTile = 2, int tilesPerDraw = 3)
    {
        Radius = radius;
        DamagePerTile = damagePerTile;
        TilesPerDraw = tilesPerDraw;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        var center = casterUnit.CurrentTile.Axial;

        // Clear imbued tiles within radius
        int destroyed = 0;
        var cleared = new HashSet<Vector2I>();
        foreach (var kvp in s.Grid.Tiles)
        {
            var tile = kvp.Value;
            if (tile == null)
                continue;
            if (s.Grid.Distance(center, kvp.Key) > Radius)
                continue;
            if (tile.ElementType == TileElementType.None)
                continue;

            cleared.Add(kvp.Key);
            tile.ElementType = TileElementType.None;
            tile.ElementStrength = 0f;
            tile.IsHazardous = false;
            tile.TileView?.SetElement(TileElementType.None);
            destroyed++;
        }

        s.Log($"[Cataclysm] Destroyed {destroyed} imbued tile(s) within {Radius} range.");

        if (destroyed == 0)
            return;

        // Damage enemies in radius
        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;
            if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
                continue;
            int touching = ElementPick.Touching(s, unit, cleared);
            if (touching == 0)
                continue;

            int totalDmg = SpellDamage(s, caster, snap, touching * DamagePerTile);
            unit.ApplyDamage(totalDmg, casterUnit, Delivery.Burst);
            s.Log($"[Cataclysm] {unit.Name} takes {totalDmg} damage ({touching} x {DamagePerTile}).");
        }

        int cardsToDraw = destroyed / TilesPerDraw;
        if (cardsToDraw > 0)
        {
            var drawUnit = FindCasterUnit(s, caster);
            if (drawUnit?.DeckData != null)
            {
                drawUnit.DeckData.Draw(cardsToDraw);
                s.OnDrawCards?.Invoke(drawUnit);
                s.Log($"[Cataclysm] Draw {cardsToDraw} card(s).");
            }
        }
    }
}

/// <summary>Elementalist capstone board-wipe. Counts unique elements imbued across the entire grid, purges them all, and deals <c>uniqueElements × DamagePerElement</c> to every unit. Allies take half damage when <see cref="HalfToAllies"/>.</summary>
public sealed class RagnarokEffect : EffectBase
{
    public int DamagePerElement;
    public bool HalfToAllies;

    public RagnarokEffect(int damagePerElement = 7, bool halfToAllies = false)
    {
        DamagePerElement = damagePerElement;
        HalfToAllies = halfToAllies;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);

        // Count unique elements on the board
        var uniqueElements = new HashSet<TileElementType>();
        foreach (var kvp in s.Grid.Tiles)
        {
            var tile = kvp.Value;
            if (tile != null && tile.ElementType != TileElementType.None)
                uniqueElements.Add(tile.ElementType);
        }

        int elementCount = uniqueElements.Count;
        if (elementCount == 0)
        {
            s.Log("[Ragnarok] No elements on the board. No damage dealt.");
            return;
        }

        int totalDmg = SpellDamage(s, caster, snap, elementCount * DamagePerElement);
        s.Log($"[Ragnarok] {elementCount} unique element(s) found. Dealing {totalDmg} damage to all units!");

        // Purge all imbued tiles
        int purged = 0;
        foreach (var kvp in s.Grid.Tiles)
        {
            var tile = kvp.Value;
            if (tile == null || tile.ElementType == TileElementType.None)
                continue;
            tile.ElementType = TileElementType.None;
            tile.ElementStrength = 0f;
            tile.IsHazardous = false;
            tile.TileView?.SetElement(TileElementType.None);
            purged++;
        }
        s.Log($"[Ragnarok] Purged {purged} imbued tiles.");

        // Deal damage to ALL units
        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !unit.Stats.IsAlive)
                continue;

            int dmg = totalDmg;
            if (HalfToAllies && casterUnit != null && unit.TeamId == casterUnit.TeamId)
                dmg = totalDmg / 2;

            unit.ApplyDamage(dmg, casterUnit, Delivery.Burst);
            s.Log($"[Ragnarok] {unit.Name} takes {dmg} damage.");
        }
    }
}

/// <summary>Elementalist capstone. Imbues every tile in radius in concentric element rings (from the caster's highest element), then snaps every elemental attunement counter on the caster to <see cref="AttunementSetTo"/>. See README §7: the JSON key is `attunement_set_to`, NOT `attunement_counters`.</summary>
public sealed class ElementalConvergenceEffect : EffectBase
{
    public int Radius;
    public int AttunementSetTo;

    public ElementalConvergenceEffect(int radius = 3, int attunementSetTo = 3)
    {
        Radius = radius;
        AttunementSetTo = attunementSetTo;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        var center = casterUnit.CurrentTile.Axial;

        // Imbue all tiles within radius in element rings (deterministic)
        var start = ElementPick.Highest(casterUnit);
        int imbued = 0;
        foreach (var kvp in s.Grid.Tiles)
        {
            var tile = kvp.Value;
            if (tile == null)
                continue;
            int ring = s.Grid.Distance(center, kvp.Key);
            if (ring > Radius)
                continue;

            ElementPick.Imbue(tile, ElementPick.Ring(start, ring), casterUnit);
            imbued++;
        }

        s.Log($"[Convergence] Imbued {imbued} tiles within {Radius} range in rings from {start}.");

        // Set all attunement counters
        if (casterUnit.Attunement is ElementalAttunement att)
        {
            foreach (var element in new[] { ElementTag.Fire, ElementTag.Ice, ElementTag.Storm, ElementTag.Earth })
            {
                att.Charges[element] = AttunementSetTo;
            }
            s.Log($"[Convergence] All attunement counters set to {AttunementSetTo}!");
        }
    }
}

/// <summary>Elementalist capstone. Destroys all stone-typed tiles, earth-imbued tiles, and stone obstacles within radius of the target, replaces them with rubble, and deals <c>destroyed × DamagePerTile</c> to the single nearest enemy.</summary>
public sealed class TectonicShatterEffect : EffectBase
{
    /// <summary>Kinds Tectonic Shatter breaks: the legacy names plus anything the
    /// obstacle catalog files under a rock, masonry, basalt, or sand material.</summary>
    private static bool IsShatterableKind(string kind)
    {
        if (string.IsNullOrEmpty(kind))
            return false;
        switch (kind)
        {
            case "rock": case "stone": case "boulder": case "stone_pillar":
                return true;
        }
        if (!ObstacleCatalog.TryGet(kind, out var spec))
            return false;
        return spec.Material is "rock" or "masonry" or "basalt" or "sand";
    }

    public int Radius;
    public int DamagePerTile;

    public TectonicShatterEffect(int radius = 3, int damagePerTile = 5)
    {
        Radius = radius;
        DamagePerTile = damagePerTile;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        // Center on the target, not the caster
        Vector2I center = casterUnit.CurrentTile.Axial;
        if (targets != null)
        {
            foreach (var obj in targets.Items)
            {
                if (obj is Unit u && u.CurrentTile != null)
                { center = u.CurrentTile.Axial; break; }
                if (obj is TileData td)
                { center = td.Axial; break; }
                if (obj is HexTile tv)
                { center = tv.Axial; break; }
            }
        }

        // Find and destroy all stone tiles in radius
        int destroyed = 0;
        var destroyedTiles = new List<TileData>();

        foreach (var kvp in s.Grid.Tiles)
        {
            if (s.Grid.Distance(center, kvp.Key) > Radius)
                continue;
            var tile = kvp.Value;
            if (tile == null)
                continue;

            // Stone by terrain, by imbuement, or by obstacle material: the catalog
            // (Data/Obstacles) groups rock ledges, standing stones, boulders, and
            // masonry under materials, so a themed obstacle shatters like a rock does.
            bool stoneObstacle = tile.IsBlocked && IsShatterableKind(tile.ObstacleKind);
            bool isStone = tile.TerrainType == TileTerrainType.Stone ||
                           tile.ElementType == TileElementType.Earth ||
                           stoneObstacle;

            if (!isStone)
                continue;

            // Destroy it: clear the obstacle, set to difficult terrain
            tile.IsBlocked = false;
            tile.IsWalkable = true;
            tile.BlocksLineOfSight = false;
            tile.ObstacleKind = "";
            tile.AuthoredCover = CoverKind.None;
            tile.ElementType = TileElementType.None;
            tile.ElementStrength = 0f;
            tile.ApplyTerrainModifier("rubble");
            s.Grid.ApplyVisualToTile(tile);

            // Remove any unit occupying the obstacle (summons like stone pillars)
            if (tile.Occupant != null)
            {
                // Captured once. The 999 is lethal by design, and death cleanup
                // clears tile.Occupant before the log line (2026-07-09 sweep).
                var pillar = tile.Occupant;
                string unitName = pillar.Name.ToString().ToLowerInvariant();
                bool isPillar = unitName.Contains("pillar") ||
                                unitName.Contains("boulder") ||
                                pillar.Stats.BaseSpeed == 0;

                if (isPillar)
                {
                    pillar.ApplyDamage(999);
                    s.Log($"[TectonicShatter] Destroyed {pillar.Name} at {tile.Axial}.");
                }
            }

            var tileView = tile.TileView;
            if (tileView != null)
            {
                var obstacles = s.Grid.GetTree().GetNodesInGroup("generated_obstacle");
                foreach (Node node in obstacles)
                {
                    if (node is Node3D n3d &&
                        n3d.GlobalPosition.DistanceTo(tileView.GlobalPosition) < 0.5f)
                    {
                        n3d.QueueFree();
                        break;
                    }
                }
            }

            destroyedTiles.Add(tile);
            destroyed++;
        }

        s.Log($"[TectonicShatter] Destroyed {destroyed} stone feature(s) in radius {Radius}.");

        if (destroyed == 0)
            return;

        // For each destroyed tile, deal damage to nearest enemy
        int totalDmg = destroyed * DamagePerTile;

        // Find nearest enemy to center
        Unit nearest = null;
        int nearestDist = int.MaxValue;
        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;
            if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
                continue;
            int dist = s.Grid.Distance(center, unit.CurrentTile.Axial);
            if (dist < nearestDist)
            { nearest = unit; nearestDist = dist; }
        }

        if (nearest != null)
        {
            nearest.ApplyDamage(totalDmg);
            s.Log($"[TectonicShatter] {nearest.Name} takes {totalDmg} damage ({destroyed} x {DamagePerTile}).");
        }
    }
}

/// <summary>Elementalist capstone. Reshapes all tiles within radius into a terrain matching the caster's highest attunement element (Fire→Lava, Ice→Ice, Storm/Earth→Stone), pushes every enemy in the area outward to the edge, then deals <see cref="Damage"/> to each.</summary>
public sealed class TerraformEffect : EffectBase
{
    public int Radius;
    public int Damage;
    /// <summary>How many of the caster's strongest elements the ground is shared between.</summary>
    public int Elements = 1;

    public TerraformEffect(int radius = 3, int damage = 6)
    {
        Radius = radius;
        Damage = damage;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        // Find center from targets or use caster
        Vector2I center = casterUnit.CurrentTile.Axial;
        if (targets != null)
        {
            foreach (var obj in targets.Items)
            {
                if (obj is Unit u && u.CurrentTile != null)
                { center = u.CurrentTile.Axial; break; }
                if (obj is TileData td)
                { center = td.Axial; break; }
                if (obj is HexTile tv)
                { center = tv.Axial; break; }
            }
        }

        // Highest attunement first; with more than one element the tiles take turns.
        var elements = WorldshaperEffect.GetTopElements(casterUnit.Attunement as ElementalAttunement, Math.Max(1, Elements));
        int next = 0;

        // Reshape every tile the surge reaches. Burst fill (cover_and_zoc_v1 §4):
        // terraforming pours around a pillar and stops at a wall rather than
        // rewriting the ground on the far side of it.
        var reshaped = s.Grid.BurstReach(center, Radius);
        foreach (var coord in reshaped)
        {
            var tile = s.Grid.GetTile(coord);
            if (tile == null || tile.IsBlocked)
                continue;   // the obstacle itself is not ground to reshape

            var element = elements[next++ % elements.Count];
            var newTerrain = element switch
            {
                ElementTag.Fire => TileTerrainType.Lava,
                ElementTag.Ice => TileTerrainType.Ice,
                _ => TileTerrainType.Stone,
            };
            tile.TerrainType = newTerrain;
            ElementReactions.Imbue(tile, ElementPick.ToTile(element), 1.0f, casterUnit);

            if (newTerrain == TileTerrainType.Lava)
            {
                tile.IsHazardous = true;
                tile.MoveCost = 2;
            }
            else if (newTerrain == TileTerrainType.Ice)
            {
                tile.IsHazardous = false;
                tile.MoveCost = 1;
            }
            else
            {
                tile.MoveCost = 1;
            }

            s.Grid.ApplyVisualToTile(tile);
        }

        s.Log($"[Terraform] Reshaped {Radius}-tile radius at {center} to {string.Join(", ", elements)}.");

        // Push enemies outward then damage them
        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;
            if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
                continue;

            int dist = s.Grid.Distance(center, unit.CurrentTile.Axial);
            if (dist > Radius || !reshaped.Contains(unit.CurrentTile.Axial))
                continue;

            // Push to edge: push (Radius - dist + 1) tiles away
            int pushTiles = Radius - dist + 1;
            int pushed = 0;

            for (int i = 0; i < pushTiles; i++)
            {
                var current = unit.CurrentTile.Axial;
                TileData bestTile = null;
                int bestDist = -1;

                foreach (var neighbor in s.Grid.GetNeighbors(current))
                {
                    var td = s.Grid.GetTile(neighbor);
                    if (td == null || !td.CanEnter(unit))
                        continue;
                    int distFromCenter = s.Grid.Distance(center, neighbor);
                    if (distFromCenter > bestDist)
                    {
                        bestDist = distFromCenter;
                        bestTile = td;
                    }
                }

                if (bestTile != null)
                {
                    unit.CurrentTile.ClearOccupant(unit);
                    unit.PlaceOnTile(bestTile);
                    pushed++;
                }
                else
                    break;
            }

            // Damage
            int damage = SpellDamage(s, caster, snap, Damage);
            unit.ApplyDamage(damage, casterUnit, Delivery.Burst);
            s.Log($"[Terraform] {unit.Name} pushed {pushed} tile(s) to edge, takes {damage} damage.");
        }
    }
}

/// <summary>Elementalist legendary capstone. Grants the caster immediate armor and optional bonus speed, hooks up a movement-trail callback that random-imbues every tile the caster vacates, and registers an <see cref="AvatarAuraEffect"/> persistent zone for the duration. Cleanup happens at end of turn after the aura expires.</summary>
public sealed class AvatarTransformEffect : EffectBase
{
    public int Turns;
    public int BonusDamage;
    public int Armor;
    public int BonusSpeed;
    /// <summary>Each cast's imbue also gives 1 attunement in that element.</summary>
    public bool AttunementOnImbue;

    public AvatarTransformEffect(int turns = 3, int bonusDamage = 3,
        int armor = 7, int bonusSpeed = 0)
    {
        Turns = turns;
        BonusDamage = bonusDamage;
        Armor = armor;
        BonusSpeed = bonusSpeed;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit == null)
            return;

        // Apply immediate armor
        casterUnit.Stats.Armor += Armor;
        casterUnit.RefreshHealthBar();

        // Speed is reach: one more tile per move while the form lasts.
        casterUnit.MoveRange += BonusSpeed;

        // Apply imbue path for movement trails
        Action<TileData> onLeave = null;

        // Trail element = the element last cast, read live at each step
        // (class_identity_elementalist_v1 §4: deterministic, no random pick).
        onLeave = (leftTile) =>
        {
            if (leftTile == null || s?.Grid == null)
                return;
            ElementPick.Imbue(leftTile, ElementPick.LastCast(casterUnit), casterUnit);
            s.Log($"[Avatar] Trail imbued {leftTile.Axial} with {leftTile.ElementType}.");
        };

        casterUnit.OnTileLeft += onLeave;

        // Add the aura to persistent effects
        s.ActiveEffects ??= new List<PersistentEffect>();
        var aura = new AvatarAuraEffect(Turns, BonusDamage, caster) { AttunementOnImbue = AttunementOnImbue };
        s.ActiveEffects.Add(aura);

        // The trail and the speed go when the aura does.
        aura.WhenExpired = () =>
        {
            if (!GodotObject.IsInstanceValid(casterUnit))
                return;
            casterUnit.OnTileLeft -= onLeave;
            casterUnit.MoveRange -= BonusSpeed;
            s.Log("[Avatar] Avatar aura expired.");
        };

        s.Log($"[Avatar] Avatar of Elements activated for {Turns} turns. +{Armor} armor, +{BonusDamage} spell damage.");
    }
}

/// <summary>Spawns a persistent <see cref="MaelstromEffect"/> zone centered on the target tile (or caster if no target). The zone imbues, damages, and rotates pushes each turn for the duration; setting <see cref="Freezes"/> also applies the frozen status on tick.</summary>
public sealed class CreateMaelstromEffect : EffectBase
{
    public int Radius;
    public int Damage;
    public int Turns;
    public bool Freezes;
    public int ShieldPerTurn;

    public CreateMaelstromEffect(int radius = 3, int damage = 2,
        int turns = 3, bool freezes = false)
    {
        Radius = radius;
        Damage = damage;
        Turns = turns;
        Freezes = freezes;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        // Find center from target
        Vector2I center = default;
        bool found = false;

        if (targets != null)
        {
            foreach (var obj in targets.Items)
            {
                if (obj is Unit u && u.CurrentTile != null)
                { center = u.CurrentTile.Axial; found = true; break; }
                if (obj is TileData td)
                { center = td.Axial; found = true; break; }
                if (obj is HexTile tv)
                { center = tv.Axial; found = true; break; }
            }
        }

        if (!found)
        {
            var casterUnit = FindCasterUnit(s, caster);
            if (casterUnit?.CurrentTile != null)
            { center = casterUnit.CurrentTile.Axial; found = true; }
        }

        if (!found)
        { s.Log("[Maelstrom] No center found."); return; }

        s.ActiveEffects ??= new List<PersistentEffect>();
        s.ActiveEffects.Add(new MaelstromEffect(center, Radius, Damage, Turns, caster, Freezes)
        {
            OwnerUnit = FindCasterUnit(s, caster),
            ShieldPerTurn = ShieldPerTurn,
        });

        s.Log($"[Maelstrom] Created at {center}, radius {Radius}, {Turns} turns, damage {Damage}.");
    }
}

/// <summary>
/// Imbues all tiles within <see cref="Radius"/> with the caster's highest
/// attunement element, then deals <see cref="DamagePerTile"/> damage to every
/// enemy for each tile imbued. If the caster has no attunement charges, falls
/// back to Fire. When <see cref="ElementCount"/> is 2, imbues with the top two
/// attunement elements (alternating by tile distance).
/// JSON keys: "type": "worldshaper", "radius": n, "damage_per_tile": m,
/// "elements": 1 or 2.
/// </summary>
public sealed class WorldshaperEffect : EffectBase
{
    public int Radius;
    public int DamagePerTile;
    public int ElementCount; // 1 = highest only, 2 = top two, 4 = all
    /// <summary>Enemies standing on the imbued ground are Slowed for 1 turn.</summary>
    public bool SlowEnemies;

    public WorldshaperEffect(int radius = 3, int damagePerTile = 3, int elementCount = 1)
    {
        Radius = radius;
        DamagePerTile = damagePerTile;
        ElementCount = elementCount;
    }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.Grid == null)
            return;
        var casterUnit = FindCasterUnit(s, caster);
        if (casterUnit?.CurrentTile == null)
            return;

        var attunement = casterUnit.Attunement as ElementalAttunement;
        var elements = GetTopElements(attunement, ElementCount);

        var center = casterUnit.CurrentTile.Axial;
        var imbued = new HashSet<Vector2I>();
        int tileIndex = 0;

        foreach (var kvp in s.Grid.Tiles)
        {
            if (s.Grid.Distance(center, kvp.Key) > Radius)
                continue;
            var tile = kvp.Value;
            if (tile == null)
                continue;

            // Cycle through the chosen elements when ElementCount > 1
            var element = elements[tileIndex % elements.Count];
            tileIndex++;

            TileElementType tileElement = MapToTileElement(element);
            ElementReactions.Imbue(tile, tileElement, 1.0f, casterUnit);
            imbued.Add(kvp.Key);
        }

        s.Log($"[Worldshaper] Imbued {imbued.Count} tiles within {Radius} " +
              $"with {string.Join(", ", elements)}.");

        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !unit.Stats.IsAlive || unit.CurrentTile == null || unit.TeamId == casterUnit.TeamId)
                continue;
            int touching = ElementPick.Touching(s, unit, imbued);
            bool standsOnIt = imbued.Contains(unit.CurrentTile.Axial);
            if (touching > 0 && DamagePerTile > 0)
            {
                int totalDmg = SpellDamage(s, caster, snap, touching * DamagePerTile);
                unit.ApplyDamage(totalDmg, casterUnit, Delivery.Burst);
                s.Log($"[Worldshaper] {unit.Name} takes {totalDmg} damage ({touching} tiles x {DamagePerTile}).");
            }
            if (SlowEnemies && standsOnIt && unit.Stats.IsAlive)
                unit.ApplyStatus("slowed", 1);
        }
    }

    internal static List<ElementTag> GetTopElements(ElementalAttunement attunement, int count)
    {
        // Default to Fire if no attunement available
        if (attunement == null)
            return new List<ElementTag> { ElementTag.Fire };

        // Sort all four elements by charge count descending
        var sorted = new List<(ElementTag element, int charges)>
        {
            (ElementTag.Fire,  attunement.Charges[ElementTag.Fire]),
            (ElementTag.Ice,   attunement.Charges[ElementTag.Ice]),
            (ElementTag.Storm, attunement.Charges[ElementTag.Storm]),
            (ElementTag.Earth, attunement.Charges[ElementTag.Earth]),
        };
        sorted.Sort((a, b) => b.charges.CompareTo(a.charges));

        var result = new List<ElementTag>();
        for (int i = 0; i < Math.Min(count, sorted.Count); i++)
        {
            // An element with no charge is skipped, unless the spell asks for all four
            if (i > 0 && sorted[i].charges == 0 && count < sorted.Count)
                break;
            result.Add(sorted[i].element);
        }

        // Always return at least one element
        if (result.Count == 0)
            result.Add(ElementTag.Fire);

        return result;
    }

    private static TileElementType MapToTileElement(ElementTag element) => element switch
    {
        ElementTag.Fire => TileElementType.Fire,
        ElementTag.Ice => TileElementType.Frost,
        ElementTag.Storm => TileElementType.Lightning,
        ElementTag.Earth => TileElementType.Earth,
        _ => TileElementType.None
    };
}

/// <summary>
/// Rotating storm zone. Each tick: imbues every tile in radius with Lightning, deals
/// <see cref="Damage"/> to every enemy in radius, and pushes each surviving enemy one
/// tile in the current rotation direction (advances through the 6 hex directions over
/// successive ticks). When <see cref="Freezes"/> is set, also applies the frozen status.
/// </summary>
public class MaelstromEffect : PersistentEffect
{
    public Vector2I Center;
    public int Radius;
    public int Damage;
    public bool Freezes;
    public Unit OwnerUnit;
    /// <summary>Shield its caster gains each time it turns.</summary>
    public int ShieldPerTurn;

    // Track rotation direction (0-5, one of the 6 hex directions)
    private int _rotationStep = 0;

    private static readonly Vector2I[] HexDirs =
    {
        new Vector2I(1, 0),  new Vector2I(1, -1), new Vector2I(0, -1),
        new Vector2I(-1, 0), new Vector2I(-1, 1), new Vector2I(0, 1)
    };

    public MaelstromEffect(Vector2I center, int radius, int damage,
        int turns, Entity owner, bool freezes = false)
    {
        Center = center;
        Radius = radius;
        Damage = damage;
        TurnsRemaining = turns;
        Owner = owner;
        Freezes = freezes;
    }

    public override void Tick(GameState s)
    {
        if (s?.Grid == null)
            return;

        var ownerUnit = OwnerUnit != null && GodotObject.IsInstanceValid(OwnerUnit) ? OwnerUnit
            : Owner == s.PlayerA ? s.PlayerUnit : s.EnemyUnit;
        if (ShieldPerTurn > 0 && ownerUnit != null && ownerUnit.Stats.IsAlive)
        {
            ownerUnit.Stats.Shield += ShieldPerTurn;
            ownerUnit.RefreshHealthBar();
        }

        // Get current rotation direction
        var rotDir = HexDirs[_rotationStep % 6];

        // Imbue all tiles in radius with storm
        foreach (var kvp in s.Grid.Tiles)
        {
            if (s.Grid.Distance(Center, kvp.Key) > Radius)
                continue;
            var tile = kvp.Value;
            if (tile == null)
                continue;
            ElementReactions.Imbue(tile, TileElementType.Lightning);
            s.Grid.ApplyVisualToTile(tile);
        }

        // Deal damage and push enemies clockwise
        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !Godot.GodotObject.IsInstanceValid(unit))
                continue;
            if (!unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;
            if (ownerUnit != null && unit.TeamId == ownerUnit.TeamId)
                continue;

            int dist = s.Grid.Distance(Center, unit.CurrentTile.Axial);
            if (dist > Radius)
                continue;

            // Deal damage
            unit.ApplyDamage(Damage);
            s.Log($"[Maelstrom] {unit.Name} takes {Damage} damage.");

            // Re-check after damage, since the unit may have died and CurrentTile nulled
            if (!Godot.GodotObject.IsInstanceValid(unit) || !unit.Stats.IsAlive || unit.CurrentTile == null)
                continue;

            // Push clockwise: find the neighbor in the rotation direction
            var current = unit.CurrentTile.Axial;
            var pushTarget = current + rotDir;
            var pushTile = s.Grid.GetTile(pushTarget);

            if (pushTile != null && pushTile.CanEnter(unit))
            {
                unit.CurrentTile.ClearOccupant(unit);
                unit.PlaceOnTile(pushTile);
                s.Log($"[Maelstrom] {unit.Name} pushed clockwise.");
            }

            if (Freezes)
            {
                unit.ApplyStatus("frozen", 1);
                s.Log($"[Maelstrom] {unit.Name} frozen.");
            }
        }

        // Advance rotation
        _rotationStep = (_rotationStep + 1) % 6;
        TurnsRemaining--;

        s.Log($"[Maelstrom] Ticked. {TurnsRemaining} turns remaining.");
    }
}

/// <summary>
/// Spell-cast aura created by <c>AvatarTransformEffect</c>. While active, every spell cast by
/// the owner gets +<see cref="BonusDamage"/> (queried by <c>DealDamageEffect</c> via
/// <c>GameState.GetActiveEffect&lt;AvatarAuraEffect&gt;</c>), and <see cref="OnSpellCast"/>
/// random-imbues each spell's target tile.
/// </summary>
public class AvatarAuraEffect : PersistentEffect
{
    /// <summary>Bonus damage added to every spell cast while this aura is active.</summary>
    public int BonusDamage;
    public Action WhenExpired;
    public bool AttunementOnImbue;

    public override void OnExpired(GameState s) => WhenExpired?.Invoke();

    public AvatarAuraEffect(int turns, int bonusDamage, Entity owner)
    {
        TurnsRemaining = turns;
        BonusDamage = bonusDamage;
        Owner = owner;
    }

    public override void Tick(GameState s)
    {
        TurnsRemaining--;
        s.Log($"[Avatar] Aura ticking. {TurnsRemaining} turns remaining.");
    }

    /// <summary>Hook invoked by the combat runner after every successful spell resolution by the owner. Imbues each target tile with the element the owner last cast, and logs the bonus damage application.</summary>
    public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (s?.Grid == null || targets == null)
            return;

        // Imbue the element last cast (deterministic; class_identity_elementalist_v1 §4)
        var element = ElementPick.LastCast(casterUnit);
        bool imbuedAny = false;

        foreach (var obj in targets.Items)
        {
            TileData tile = null;
            if (obj is TileData td)
                tile = td;
            else if (obj is HexTile tv)
                tile = s.Grid.GetTile(tv.Axial);
            else if (obj is Unit u && u.CurrentTile != null)
                tile = u.CurrentTile;

            if (tile != null)
            {
                ElementPick.Imbue(tile, element, casterUnit);
                imbuedAny = true;
                s.Log($"[Avatar] Imbued {tile.Axial} with {element}.");
            }
        }

        if (imbuedAny && AttunementOnImbue && casterUnit.Attunement is ElementalAttunement att)
            att.GainCharge(att.LastCastElement ?? att.HighestElement(), 1);

        s.Log($"[Avatar] Spell deals +{BonusDamage} bonus damage.");
    }
}


/// <summary>
/// Elemental Sight / Grand Confluence (Worldshaper tiers 3-4): reads the land and
/// gains one attunement charge per distinct element imbued on tiles within
/// radius of the caster. Bypasses cast-driven opposition reduction (it is a
/// reading, not a casting) via ElementalAttunement.GainCharge.
/// JSON: { "type": "attunement_per_nearby_element", "radius": 3 }
/// </summary>
public sealed class AttunementPerNearbyElementEffect : EffectBase
{
	public int Radius;
	public AttunementPerNearbyElementEffect(int radius) { Radius = radius; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Grid == null)
			return;
		if (casterUnit.Attunement is not ElementalAttunement attunement)
		{
			s.Log("[ElementalSight] Caster has no elemental attunement.");
			return;
		}

		var center = casterUnit.CurrentTile.Axial;
		var found = new HashSet<ElementTag>();
		foreach (var kvp in s.Grid.Tiles)
		{
			if (s.Grid.Distance(center, kvp.Key) > Radius)
				continue;
			ElementTag? tag = kvp.Value.ElementType switch
			{
				TileElementType.Fire => ElementTag.Fire,
				TileElementType.Frost => ElementTag.Ice,
				TileElementType.Lightning => ElementTag.Storm,
				TileElementType.Earth => ElementTag.Earth,
				_ => null
			};
			if (tag.HasValue)
				found.Add(tag.Value);
		}

		foreach (var tag in found)
			attunement.GainCharge(tag, 1);

		s.Log($"[ElementalSight] {found.Count} element(s) read from the land, +1 charge each.");
	}
}
