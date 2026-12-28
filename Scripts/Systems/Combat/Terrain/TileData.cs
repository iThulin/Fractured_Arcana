using Godot;
using System;
using System.Runtime.CompilerServices;

// ============================================================
// TileData.cs
//
// Purpose:        Pure-data model for a single hex tile: terrain
//                 type, imbued element, occupancy, height, glyph,
//                 and pathfinding cost. Paired 1:1 with HexTile,
//                 the visual Node3D representation.
// Layer:          Data
// Collaborators:  HexTile.cs (TileView back-pointer + visual),
//                 HexGridManager.cs (owns the TileData grid),
//                 Unit.cs (Occupant), GlyphData.cs (Glyph)
// See:            README §3 (Architecture. The hex grid is the
//                 spatial substrate for combat.)
// ============================================================

/// <summary>Terrain types a tile can have. Affects movement cost, line-of-sight, and which terrain-tagged predicates apply.</summary>
public enum TileTerrainType
{
    Grass,
    Water,
    Lava,
    Forest,
    Stone,
    Arcane,
    Ice,
    // APPEND ONLY: the ordinal is the texture-array layer index
    // (TerrainTextureLibrary) and is stored in saves, so never reorder.
    Sand,
    // Snow (docs/snow_ice_ground_v1.md): plain winter ground, no rule. Ice is the
    // ground that slides. Layer 8, drawn by the snow_ground block of the splat shader.
    Snow
}

/// <summary>Elemental imbuement currently applied to a tile. <see cref="None"/> means the tile has no active imbuement.</summary>
public enum TileElementType
{
    None,
    Fire,
    Water,
    Earth,
    Air,
    Arcane,
    Frost,
    Shadow,
    Lightning
}

/// <summary>How much protection a tile gives to a unit standing NEXT to it, on the
/// side facing away from the attacker. Cover is a property of the obstacle tile, not of
/// the defender's tile. See HexGridManager.Cover.cs for the directional rule.</summary>
public enum CoverKind
{
    /// <summary>Open ground, or an obstacle too low to matter.</summary>
    None,
    /// <summary>Waist-high: a low wall, rubble, a brazier, a cask. Does not block sight.
    /// Bolts (arrows, martial ranged, straight-flying spells) lose damage to it; arcs
    /// (lobbed or willed magic) ignore it; bursts spread through it one step slower.</summary>
    Low,
    /// <summary>Full height: a wall, a rock, a tree, a pillar. Blocks sight, so it also
    /// stops every targeted delivery from that side. Bursts do not spread through it.</summary>
    High
}

/// <summary>
/// Pure-data representation of one tile on the combat hex grid. Holds terrain, occupancy,
/// imbuement, glyph, height, and pathfinding metadata. The companion <see cref="HexTile"/>
/// Node3D handles all rendering, and <see cref="TileView"/> is the back-pointer.
/// </summary>
public class TileData
{
    /// <summary>Axial hex coordinate (q, r) identifying this tile's grid position.</summary>
    public Vector2I Axial;

    /// <summary>Back-pointer to the visual Node3D representing this tile. May be null in headless contexts (tests, save loading).</summary>
    public HexTile TileView = null;

    // ── Tile properties ─────────────────────────────────────────────────────

    /// <summary>True when units may traverse this tile under normal conditions.</summary>
    public bool IsWalkable = true;

    /// <summary>True when an obstacle (rubble, wall, etc.) physically blocks entry. Overrides <see cref="IsWalkable"/>.</summary>
    public bool IsBlocked = false;

    /// <summary>True when the tile's height delta from neighbours blocks movement (e.g. raised by raise_terrain).</summary>
    public bool BlocksMovementByHeight = false;

    /// <summary>True when this tile blocks line-of-sight checks for targeting and ranged effects.</summary>
    public bool BlocksLineOfSight = false;

    /// <summary>Authored low cover on this tile (a low wall from a recipe, rubble). Only
    /// <see cref="CoverKind.Low"/> is ever stored here: High cover is derived from
    /// <see cref="BlocksLineOfSight"/>, and map objects derive theirs from the occupant.
    /// Read the effective value through HexGridManager.CoverAt, never this field.</summary>
    public CoverKind AuthoredCover = CoverKind.None;

    /// <summary>Remaining hit points of a breakable obstacle on this tile (map_pressure_v2).
    /// 0 = indestructible or no obstacle. Set by ApplyObstacle from the catalog.</summary>
    public int ObstacleHp = 0;

    /// <summary>True when standing on this tile damages the unit each turn (lava, scorched ground, etc.).</summary>
    public bool IsHazardous = false;

    /// <summary>Optional persistent modifier string ("rubble", "scorched", "frozen", ...). Applied via <see cref="ApplyTerrainModifier"/>.</summary>
    public string TerrainModifier = "";

    /// <summary>Glyph currently placed on this tile, if any. Null when no glyph is active.</summary>
    public GlyphData Glyph;

    // ── Layout and pathfinding ──────────────────────────────────────────────

    // Expiration only clears the original element, even after a same-element spell.
    internal int FieldRevision;

    /// <summary>Current movement cost in points. Modified by <see cref="ApplyTerrainModifier"/>.</summary>
    public int MoveCost = 1;

    /// <summary>Saved original movement cost so terrain modifier changes can be reverted.</summary>
    public int BaseMoveCost = 1;

    /// <summary>Tile height in integer steps. 0 is ground; positive values are raised terrain.</summary>
    public int Height = 0;

    /// <summary>Out-of-bounds dressing tiles only: how far this tile's ring has faded toward
    /// the horizon, 0 (innermost ring) to 1 (outermost). Below 0 on every playable tile.
    /// The continuous ground blends it between tiles so the fade has no steps.</summary>
    public float VistaHorizon = -1f;

    /// <summary>Out-of-bounds tiles only: which ring out from the board this tile is in,
    /// 0 beside the board. Below 0 on every playable tile.</summary>
    public int VistaRing = -1;

    // ── Gameplay properties ─────────────────────────────────────────────────

    /// <summary>Underlying terrain biome. Distinct from <see cref="ElementType"/>, which is a per-cast imbuement layered on top.</summary>
    public TileTerrainType TerrainType = TileTerrainType.Grass;

    /// <summary>Currently imbued element. <see cref="TileElementType.None"/> means no imbuement.</summary>
    public TileElementType ElementType = TileElementType.None;

    /// <summary>A unit that steps here keeps sliding the way it came. True for Frost ground
    /// and for Ice terrain, so the dark ice the player sees is the ground that slides
    /// (docs/snow_ice_ground_v1.md section 3.4).</summary>
    public bool IsSlick => ElementType == TileElementType.Frost || TerrainType == TileTerrainType.Ice;

    /// <summary>Magnitude of the current imbuement (0..1 typical). Used by element-aware effects to scale.</summary>
    public float ElementStrength = 0f;

    /// <summary>Team of the unit that imbued the element, or -1 for the map's own. The Oath
    /// of the Pyre spreads only its side's Fire.</summary>
    public int ElementTeam = -1;

    /// <summary>Left by a spell that arms the ground it imbues: the caster's enemies take
    /// <see cref="EntryDamage"/> and can be Slowed as they step on. Holds while the tile keeps
    /// <see cref="EntryElement"/>, so any change of element clears it.</summary>
    public int EntryDamage;
    public bool EntrySlows;
    public int EntryTeam = -1;
    public TileElementType EntryElement = TileElementType.None;

    /// <summary>Arms this tile against <paramref name="caster"/>'s enemies.</summary>
    public void ArmEntry(Unit caster, int damage, bool slows)
    {
        if (CombatSim.Active || caster == null || (damage <= 0 && !slows))
            return;
        EntryDamage = damage;
        EntrySlows = slows;
        EntryTeam = caster.TeamId;
        EntryElement = ElementType;
    }

    /// <summary>Element reaction standing on this tile (Steam, Magma, ...). Written only by
    /// <see cref="ElementReactions"/>; see docs/class_identity_elementalist_v1.md §2.</summary>
    public ElementReaction Reaction = ElementReaction.None;

    /// <summary>Rounds the reaction has left. -1 = permanent (Fulgurite).</summary>
    public int ReactionRounds = 0;

    /// <summary>Team of the unit whose imbue caused the reaction, or -1. Wildfire spreads toward this team's enemies.</summary>
    public int ReactionTeam = -1;

    // ── Occupancy ───────────────────────────────────────────────────────────

    /// <summary>Free-text key identifying any obstacle on the tile ("boulder", "wall", etc.). Empty when no obstacle.</summary>
    public string ObstacleKind = "";

    /// <summary>The scar the tile shows ("" for none; see HexTile.SetTerrainScar).</summary>
    public string Scar = "";

    /// <summary>The unit currently standing on this tile, if any. Null means unoccupied.</summary>
    public Unit Occupant = null;

    /// <summary>Convenience accessor: true when <see cref="Occupant"/> is non-null.</summary>
    public bool IsOccupied => Occupant != null;

    /// <summary>Returns true when the given unit may step onto this tile (walkable, unblocked, unoccupied). Does not actually move the unit.</summary>
    public bool CanEnter(Unit unit)
    {
        return IsWalkable && !IsBlocked && !IsOccupied;
    }

    /// <summary>Attempts to claim the tile for the given unit. Returns true on success, false if the tile is already occupied or impassable.</summary>
    public bool TrySetOccupant(Unit unit)
    {
        if (unit == null)
            return false;
        if (Occupant != null)
            return false;
        if (!CanEnter(unit))
            return false;

        Occupant = unit;
        return true;
    }

    /// <summary>Clears the occupant only if it matches <paramref name="unit"/>. Defensive against double-release bugs.</summary>
    public void ClearOccupant(Unit unit)
    {
        if (unit != null && Occupant == unit)
            Occupant = null;
    }

    // ── Memorial data for necromancy and flavor ─────────────────────────────
    /// <summary>
    /// When a unit dies on this tile, a MemorialData instance is created to track the source, strength, and age of the death.
    /// </summary>
    public MemorialData Memorial = null;

    /// <summary>
    /// Convenience accessor: true when a memorial is present and has not been consumed by a card effect this turn. Note that a memorial may be present but "consumed" (flagged for removal at end of turn) if a card effect has interacted with it, so this accessor checks both conditions.
    /// </summary>
    public bool HasMemorial => Memorial != null && !Memorial.ConsumedThisTurn;
    public bool IsHallowed => HasMemorial && Memorial.State == MemorialState.Hallowed;

    // ── Druid living-terrain (Wilding) ──────────────────────────────────────
    /// <summary>Growth stage: 0 none, 1 sapling, 2 thicket, 3 old growth. Orthogonal to ElementType, because the Druid never writes ElementType.</summary>
    public int GrowthStage = 0;

    /// <summary>Ticks spent at the current growth stage; drives auto-advance in GrowthManager.</summary>
    public int GrowthAge = 0;

    /// <summary>Whose side this growth favours (spread bonus, heal, root). May be null.</summary>
    public Unit GrowthOwner = null;

    /// <summary>A fallen Old Growth lies here (GrowthStage is 0). Difficult terrain that poisons
    /// the enemies of <see cref="GrowthOwner"/> who start their turn on it. It neither spreads nor
    /// advances, nothing takes root on it, and harvesting it leaves carcass ground.</summary>
    public bool IsDeadwood = false;

    /// <summary>Remaining ticks this tile counts as fertile carcass ground (spread bonus + crow draw). 0 = none.</summary>
    public int CarcassTicks = 0;

    /// <summary>
    /// Applies a named persistent terrain modifier ("rubble", "scorched", "frozen") that
    /// changes move cost and hazard state. Passing "none" reverts to the saved base cost.
    /// Modifiers do NOT stack. Applying a new one replaces the prior modifier.
    /// </summary>
    public void ApplyTerrainModifier(string modifier)
    {
        // Save the plain cost once. A second modifier must not save the first one's cost.
        if (string.IsNullOrEmpty(TerrainModifier))
            BaseMoveCost = MoveCost;
        TerrainModifier = modifier;

        switch (modifier)
        {
            case "rubble":
                MoveCost = 2;
                TerrainType = TileTerrainType.Stone;
                break;
            case "scorched":
                MoveCost = 2;
                IsHazardous = true;
                break;
            case "frozen":
                MoveCost = 1;
                TerrainType = TileTerrainType.Ice;
                break;
            case "none":
                MoveCost = BaseMoveCost;
                IsHazardous = false;
                TerrainModifier = "";
                break;
        }
    }
}
