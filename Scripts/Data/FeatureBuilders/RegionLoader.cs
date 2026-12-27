using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// RegionLoader.cs
//
// Purpose:        Lazy loader and cache for RegionDefinition
//                 JSON files. <see cref="LoadOrDefault"/> falls
//                 back to "frontier_wilds" if the requested
//                 region is missing.
// Layer:          Loader
// Collaborators:  RegionDefinition.cs (the schema),
//                 OverworldHexGrid.cs, POIGenerator.cs,
//                 OverworldRunManager.cs (consumers)
// See:            README §4.2 (Adding a Region)
// ============================================================

/// <summary>Lazy loader + per-session cache for region JSON. Each region file is read at most once per process.</summary>
public static class RegionLoader
{
    private const string REGIONS_DIR = "res://Data/Regions/";
    private const string DEFAULT_REGION = "frontier_wilds";

    private static readonly Dictionary<string, RegionDefinition> _cache = new();

    /// <summary>
    /// Load a region by id. Returns null if not found.
    /// </summary>
    public static RegionDefinition Load(string regionId)
    {
        if (string.IsNullOrEmpty(regionId)) return null;
        if (_cache.TryGetValue(regionId, out var cached)) return cached;

        string path = $"{REGIONS_DIR}{regionId}.json";
        var region = JsonData.Read<RegionDefinition>(path, "RegionLoader", optional: true);
        if (region == null) return null;

        _cache[regionId] = region;
        GD.Print($"RegionLoader: Loaded '{region.DisplayName}' from {path}");
        return region;
    }

    /// <summary>
    /// Load with fallback to the default region if not found.
    /// </summary>
    public static RegionDefinition LoadOrDefault(string regionId)
    {
        var region = Load(regionId);
        if (region != null) return region;

        GD.Print($"RegionLoader: Falling back to '{DEFAULT_REGION}'");
        return Load(DEFAULT_REGION);
    }

    public static List<RegionDefinition> LoadAll()
    {
        var results = new List<RegionDefinition>();

        foreach (string filename in JsonData.Files(REGIONS_DIR, "RegionLoader"))
        {
            var region = Load(filename.Replace(".json", ""));
            if (region != null) results.Add(region);
        }

        GD.Print($"RegionLoader: Loaded {results.Count} regions.");
        return results;
    }

    public static void ClearCache() => _cache.Clear();
}