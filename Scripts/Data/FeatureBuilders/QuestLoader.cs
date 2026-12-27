using Godot;
using System.Collections.Generic;

// ============================================================
// QuestLoader.cs. Loads QuestDefinitions from Data/Quests/*.json.
// Mirrors ItemDatabase/NarrativeEncounterLoader (camelCase, fields).
// ============================================================

/// <summary>Process-wide loader for quest definitions.</summary>
public static class QuestLoader
{
    private const string QUESTS_DIR = "res://Data/Quests/";
    private static List<QuestDefinition> _cache;

    public static List<QuestDefinition> LoadAll()
    {
        if (_cache != null) return _cache;
        _cache = new List<QuestDefinition>();

        foreach (string filename in JsonData.Files(QUESTS_DIR, "QuestLoader"))
        {
            var list = JsonData.Read<List<QuestDefinition>>($"{QUESTS_DIR}{filename}", "QuestLoader");
            if (list != null)
            {
                _cache.AddRange(list);
            }
        }

        GD.Print($"QuestLoader: loaded {_cache.Count} quest(s).");
        return _cache;
    }

    public static void ClearCache() => _cache = null;
}
