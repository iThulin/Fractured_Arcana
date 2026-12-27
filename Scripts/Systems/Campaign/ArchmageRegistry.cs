using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// ArchmageRegistry.cs
//
// Purpose:        Lazy loader and per-session cache for
//                 ArchmageDefinition JSON files. Mirrors the
//                 pattern of RegionLoader: load once, cache,
//                 expose by id. Loaded from Data/Archmagi/.
// Layer:          System
// Collaborators:  ArchmageDefinition.cs (the schema),
//                 CampaignGenerator.cs (enumerates all),
//                 CampaignState.cs (looks up by id),
//                 CampusMentorPanel.cs (mentor dialogue),
//                 OverworldFactionManager.cs (faction data)
// ============================================================

/// <summary>Lazy loader and per-session cache for archmage definitions. Load once per process; clear on hot-reload.</summary>
public static class ArchmageRegistry
{
    private const string ARCHMAGI_DIR = "res://Data/Archmagi/";

    private static readonly Dictionary<string, ArchmageDefinition> _cache = new();
    private static bool _loaded = false;

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>All loaded archmagi. Triggers load on first access.</summary>
    public static IReadOnlyDictionary<string, ArchmageDefinition> All
    {
        get { EnsureLoaded(); return _cache; }
    }

    /// <summary>Get one archmage by id. Returns null if not found.</summary>
    public static ArchmageDefinition Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        EnsureLoaded();
        return _cache.TryGetValue(id, out var def) ? def : null;
    }

    /// <summary>All archmagi that can be placed in regions (excludes villain factions).</summary>
    public static List<ArchmageDefinition> GetPlaceable()
    {
        EnsureLoaded();
        var result = new List<ArchmageDefinition>();
        foreach (var def in _cache.Values)
            if (!def.IsVillainFaction)
                result.Add(def);
        return result;
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        LoadAll();
        _loaded = true;
    }

    public static void Reload()
    {
        _loaded = false;
        _cache.Clear();
        EnsureLoaded();
    }

    public static void ClearCache()
    {
        _cache.Clear();
        _loaded = false;
    }

    // ── Internal ──────────────────────────────────────────────────────────

    private static void LoadAll()
    {
        _cache.Clear();

        foreach (string filename in JsonData.Files(ARCHMAGI_DIR, "ArchmageRegistry", sorted: true))
        {
            var def = JsonData.Read<ArchmageDefinition>(ARCHMAGI_DIR + filename, "ArchmageRegistry");
            if (def == null)
            {
                continue;
            }
            if (string.IsNullOrEmpty(def.Id))
            {
                GD.PushWarning($"[ArchmageRegistry] {filename} has no 'id'; skipped.");
                continue;
            }
            _cache[def.Id] = def;
        }

        GD.Print($"[ArchmageRegistry] Loaded {_cache.Count} archmage definition(s).");
    }
}
