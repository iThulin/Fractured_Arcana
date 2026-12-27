using Godot;
using System.Collections.Generic;

// ============================================================
// MapRecipeRegistry.cs
//
// Purpose:        Loads and stores JSON map recipes, keyed by id.
//                 Mirrors the card/effect registry pattern. Lazy:
//                 EnsureLoaded() loads once on first use.
// Layer:          System
// Collaborators:  MapRecipe (parsed instances), HexGridManager.Recipes
// Notes:          Uses DirAccess on res:// which works in the editor and
//                 most exports. If your card loader uses a manifest for
//                 exported builds, point this at the same mechanism.
// ============================================================

public static class MapRecipeRegistry
{
    private static readonly Dictionary<string, MapRecipe> _recipes = new();
    private static bool _loaded;

    /// <summary>The last recipe a launcher built in memory. A saved fight carries it (SceneMoments), because
    /// no file has it after a restart.</summary>
    private static MapRecipe _made;

    public static void EnsureLoaded(string dir = "res://Data/Maps")
    {
        if (_loaded)
            return;

        LoadAll(dir);
        _loaded = true;
    }

#if DEBUG
    /// <summary>Forget what a restart forgets: the recipes built in memory (SceneMomentDrill).</summary>
    internal static void Restart()
    {
        _loaded = false;
        _made = null;
        EnsureLoaded();
    }
#endif

    public static MapRecipe Get(string id) =>
        _recipes.TryGetValue(id, out var r) ? r : _made?.Id == id ? _made : null;

    /// <summary>Registers a runtime-compiled recipe (CityBattlemapCompiler
    /// siege windows). Forces the lazy file load FIRST so a later
    /// EnsureLoaded cannot Clear() this entry away. Same-id re-registration
    /// overwrites. Compiled ids embed their seed, so collisions are
    /// deliberate recompiles.</summary>
    public static void Register(MapRecipe recipe)
    {
        if (recipe == null || string.IsNullOrEmpty(recipe.Id))
        {
            GD.PushWarning("[MapRecipeRegistry] Register called with null/id-less recipe.");
            return;
        }
        EnsureLoaded();
        _recipes[recipe.Id] = recipe;
        _made = recipe;
    }

    private static void LoadAll(string dir)
    {
        _recipes.Clear();

        using var da = DirAccess.Open(dir);
        if (da == null)
        {
            GD.PushWarning($"[MapRecipeRegistry] Directory not found: {dir}");
            return;
        }

        foreach (var file in da.GetFiles())
        {
            if (!file.EndsWith(".json"))
                continue;
            if (file == "terrain_map.json")
                continue;

            string path = dir.TrimEnd('/') + "/" + file;

            using var fa = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (fa == null)
            {
                GD.PushWarning($"[MapRecipeRegistry] Could not open {path}");
                continue;
            }

            var json = new Json();
            if (json.Parse(fa.GetAsText()) != Error.Ok)
            {
                GD.PushError($"[MapRecipeRegistry] Parse error in {path}: {json.GetErrorMessage()} (line {json.GetErrorLine()})");
                continue;
            }

            var recipe = MapRecipe.FromDict(json.Data.AsGodotDictionary());
            if (string.IsNullOrEmpty(recipe.Id))
            {
                GD.PushWarning($"[MapRecipeRegistry] {path} has no \"id\"; skipped.");
                continue;
            }

            _recipes[recipe.Id] = recipe;
        }

        GD.Print($"[MapRecipeRegistry] Loaded {_recipes.Count} map recipe(s) from {dir}.");
    }
}
