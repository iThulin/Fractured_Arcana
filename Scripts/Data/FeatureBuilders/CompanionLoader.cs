using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CompanionLoader.cs
//
// Purpose:        Loads companion templates from
//                 Data/Companions/*.json. One file per companion.
//                 Pure read-only template fetch; runtime state
//                 (recruitment, arc, loyalty) lives in save data.
// Layer:          Loader
// Collaborators:  CompanionDefinition.cs (Companion model),
//                 CompanionRoster.cs (backfills templates into
//                 the save), CampusScreen.cs
// See:            README §4.5 (Adding a Companion)
// ============================================================

/// <summary>Loader and cache for companion JSON templates. Templates are read-only blueprints; runtime state lives in <c>GuildSaveData.Companions</c>.</summary>
public static class CompanionLoader
{
    private const string COMPANIONS_DIR = "res://Data/Companions/";

    private static List<Companion> _cache;

    /// <summary>
    /// Load all companion definitions. Returns the master list.
    /// These are the static templates. Runtime state lives in GuildSaveData.
    /// </summary>
    public static List<Companion> LoadAll()
    {
        if (_cache != null) return _cache;
        _cache = new List<Companion>();

        foreach (string filename in JsonData.Files(COMPANIONS_DIR, "CompanionLoader"))
        {
            var companion = JsonData.Read<Companion>($"{COMPANIONS_DIR}{filename}", "CompanionLoader");
            if (companion != null)
            {
                _cache.Add(companion);
            }
        }

        GD.Print($"CompanionLoader: Loaded {_cache.Count} companions.");
        return _cache;
    }

    public static void ClearCache() => _cache = null;
}