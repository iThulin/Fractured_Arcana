using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CompanionArcLoader.cs
//
// Purpose:        Loads companion arc definitions from JSON.
//                 Each companion has its own arc file at
//                 Data/Companions/Arcs/<companionId>.json.
// Layer:          Loader
// Collaborators:  CompanionArcData.cs (schema),
//                 CompanionArcTracker.cs (consumer)
// See:            quest_hooks_compendium_v1.md §3
// ============================================================

/// <summary>Loads and caches companion arc definitions from JSON files.</summary>
public static class CompanionArcLoader
{
    private const string ARCS_DIR = "res://Data/Companions/Arcs/";

    private static readonly Dictionary<string, CompanionArcData> _cache = new();
    private static bool _allLoaded = false;

    /// <summary>Load a single companion's arc definition by companion id.</summary>
    public static CompanionArcData Load(string companionId)
    {
        if (string.IsNullOrEmpty(companionId)) return null;
        if (_cache.TryGetValue(companionId, out var cached)) return cached;

        var arc = JsonData.Read<CompanionArcData>($"{ARCS_DIR}{companionId}.json", "CompanionArcLoader", optional: true);
        if (arc != null)
        {
            _cache[companionId] = arc;
            GD.Print($"CompanionArcLoader: loaded arc for '{companionId}' " +
                     $"({arc.Stages?.Count ?? 0} stages)");
        }
        return arc;
    }

    /// <summary>Load all arc definitions from the arcs directory. Returns
    /// every successfully loaded arc, keyed by companion id.</summary>
    public static Dictionary<string, CompanionArcData> LoadAll()
    {
        if (_allLoaded) return _cache;

        foreach (string fileName in JsonData.Files(ARCS_DIR, "CompanionArcLoader"))
        {
            string companionId = fileName.Replace(".json", "");
            if (!_cache.ContainsKey(companionId))
                Load(companionId);
        }

        _allLoaded = true;
        GD.Print($"CompanionArcLoader: {_cache.Count} arc(s) loaded total.");
        return _cache;
    }

    public static void ClearCache()
    {
        _cache.Clear();
        _allLoaded = false;
    }
}
