using Godot;

// ============================================================
// OverworldHex.cs
//
// Purpose:        One loaded tile of the expedition window: terrain, fog,
//                 POI and river/road edges, plus the enums the rest of
//                 the game uses for them. It draws nothing. The player
//                 sees the 3D view (ExpeditionWindow3D).
// Layer:          Data (as a node under the grid)
// Collaborators:  OverworldHexGrid.cs (parent grid),
//                 WorldWindowBuilder.cs (creates it),
//                 FogOfWarManager.cs (sets Fog)
// See:            README §3 (overworld layer)
// ============================================================

/// <summary>One loaded tile of the expedition window. Holds its axial coord, terrain type, fog state and POI assignment.</summary>
public partial class OverworldHex : Node2D
{
    // ── Data ────────────────────────────────────────────────────────────

    public enum TerrainType { Grassland, Forest, Road, Ruins, Mountain, Swamp, ArcaneGround, Volcanic, Water, Hills, Coast, Lake, Desert, Tundra, Snow, Marsh }
    public bool IsWater => TerrainClass.IsWater(Terrain);
    public bool IsLand => TerrainClass.IsLand(Terrain);
    public TerrainType Terrain { get; set; } = TerrainType.Grassland;

    public enum FogState { Hidden, Silhouette, Revealed }
    public FogState Fog { get; set; } = FogState.Hidden;

    // S4.2: Settlement/Seat appended (world-scale POIs, previously invisible
    // on the expedition map). SupplyCache appended 2026-08-05 (supply_cache
    // spec v1.1: caches must READ as an important resource in the window,
    // not an anonymous revealed hex). APPEND-ONLY. Debug
    // ForceNextEncounterType casts ints to this enum, so existing values
    // must keep their order.
    public enum POIType { None, Combat, Rest, Objective, Narrative, Negotiation, Outpost, Prison, Settlement, Seat, SupplyCache, Stash, Shrine }
    public POIType POI { get; set; } = POIType.None;
    public bool POIConsumed { get; set; } = false;

    /// <summary>Force-revealed as a secondary-landmark frontier lure. The 3D
    /// view draws it as a distant point of interest. Set by FogOfWarManager.RevealSecondaryLandmarks.</summary>
    public bool IsLandmark { get; set; } = false;

    /// <summary>True when this tile belongs to one of the two provinces in the
    /// warfront the party deployed into, the ground the war is actually over.
    /// Painted by ExpeditionManager.PaintContestedGround at deploy and on every
    /// window slide. Purely informational: it does not gate movement, spawns, or fog.</summary>
    public bool Contested { get; set; } = false;

    /// <summary>This tile is the expedition's OBJECTIVE, currently only the
    /// warfront's besieging stronghold (ExpeditionManager.StampStronghold).
    /// Deliberately a flag rather than a POIType: POIType.Objective exists and is
    /// gold, but the POI-entry switch in ExpeditionManager has no case for it, so
    /// retyping the stronghold would have made walking onto it do nothing at all.
    /// As a flag it rides on TOP of POIType.Combat (the fight still routes), and
    /// it will extend to escort destinations and ward tiles when the O-track
    /// (docs/combat_objectives_spec_v1) needs them.</summary>
    public bool IsObjective { get; set; } = false;

}
