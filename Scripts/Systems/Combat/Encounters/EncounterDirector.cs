using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// EncounterDirector.cs
//
// Purpose:        Procedural combat stage PC1. Picks one encounter
//                 template for a fight and writes its choices into the
//                 fields the three independent rolls already write
//                 (objective, recipe, pressure), plus the obstruction
//                 and the deployment. When it stands down, those rolls
//                 run exactly as before.
// Layer:          System (data lookup)
// Collaborators:  CombatManager.ConfigureAndGenerateMap (calls Resolve
//                   first, then reads Active* while it configures),
//                 CombatManager.Obstructions.cs (ActiveObstruction),
//                 BattlefieldRoster.cs (terrain fit, BuildPressure),
//                 EncounterPoolLoader.cs (BuildObjective),
//                 CombatDebugLauncher (PlayerSession.DebugTemplateId)
// See:            docs/procedural_combat_pc1_templates_v1.md
// ============================================================

public static class EncounterDirector
{
    private const string TemplatesPath = "res://Data/Encounters/encounter_templates.json";

    /// <summary>The launcher's "pick as a real fight would" choice.</summary>
    public const string DebugRoll = "(roll)";
    public const string DebugNone = "(none)";

    private static readonly List<EncounterTemplate> _templates = new();
    private static readonly List<string> _history = new();
    private static bool _loaded;
    private static float _templateChance = 0.34f;
    private static int _historyWindow = 2;

    // ── This fight ──────────────────────────────────────────────────────────

    /// <summary>The template this fight is using. Null when the director stood down.</summary>
    public static EncounterTemplate Active { get; private set; }

    /// <summary>Its id, or empty.</summary>
    public static string ActiveId => Active == null ? "" : Active.Id;

    /// <summary>The deployment the template forces on the picked recipe, or empty.</summary>
    public static string ActiveDeployment { get; private set; } = "";

    /// <summary>"none" or "barrier" when the template decides the obstruction.
    /// Empty when it leaves the roll alone, or when no template is active.</summary>
    public static string ActiveObstruction =>
        Active == null || Active.Obstruction == EncounterTemplate.ObstructionRoll ? "" : Active.Obstruction;

    /// <summary>The obstacle kind the template's barrier is built from, or empty
    /// for the grid's default.</summary>
    public static string ActiveBarrierWall => Active == null ? "" : Active.BarrierWall;

    /// <summary>True when the template, not the pressure roll, decides this fight's pressure.</summary>
    public static bool DecidesPressure =>
        Active != null && Active.PressureMode != EncounterTemplate.PressureRoll;

    /// <summary>Appended to the encounter id in combat telemetry, so a fight's row
    /// says which template it used without a new column in the file.</summary>
    public static string TelemetrySuffix => Active == null ? "" : $"+tpl:{Active.Id}";

    // ── Public API ──────────────────────────────────────────────────────────

    /// <summary>Called once at the top of CombatManager.ConfigureAndGenerateMap,
    /// before the objective roll. Either leaves Active null (the three rolls run as
    /// before) or picks a template and writes its objective and recipe onto
    /// EncounterContextCarrier.Current, so the existing "only roll when empty"
    /// checks skip on their own.</summary>
    public static void Resolve(bool scriptedOrExam)
    {
        Active = null;
        ActiveDeployment = "";

        if (!EncounterContextCarrier.HasEncounter || scriptedOrExam)
            return;

        bool debug = PlayerSession.DebugCombat;
        string forcedId = debug ? PlayerSession.DebugTemplateId : null;
        if (debug && string.IsNullOrEmpty(forcedId))
            return;   // a debug fight uses a template only when the launcher names one

        if (!string.IsNullOrEmpty(EncounterContextCarrier.Current.SetPieceId))
            return;   // a set piece is complete as it stands

        EnsureLoaded();
        if (_templates.Count == 0)
            return;

        bool roll = !debug || forcedId == DebugRoll;
        if (!debug && GD.Randf() >= _templateChance)
        {
            GD.Print("[Director] no template this fight (chance roll).");
            return;
        }

        var cur = EncounterContextCarrier.Current;
        var tier = EncounterContextCarrier.Tier;
        string terrain = EncounterContextCarrier.SourceTerrain;

        // A fight built by hand outside a region's pools (the Convergence hall, a
        // campus fight) names no region. Templates are for field fights.
        if (!debug && string.IsNullOrEmpty(cur.RegionId))
            return;

        var eligible = new List<EncounterTemplate>();
        var eligibleRecipes = new List<List<string>>();
        foreach (var t in _templates)
        {
            if (!roll && !string.Equals(t.Id, forcedId, StringComparison.OrdinalIgnoreCase))
                continue;
            var recipes = RecipesFor(t, cur, tier, terrain, strict: roll, out string why);
            if (recipes == null)
            {
                if (!roll)
                    GD.Print($"[Director] template '{t.Id}' cannot be used here: {why}");
                continue;
            }
            eligible.Add(t);
            eligibleRecipes.Add(recipes);
        }
        if (eligible.Count == 0)
        {
            GD.Print("[Director] no eligible template. The fight rolls as before.");
            return;
        }

        int pick = WeightedIndex(eligible);
        var chosen = eligible[pick];
        var chosenRecipes = eligibleRecipes[pick];
        string recipe = chosenRecipes[(int)(GD.Randi() % (uint)chosenRecipes.Count)];

        if (chosen.SetPiece.Length > 0)
        {
            SetPieceRegistry.Apply(cur, SetPieceRegistry.Get(chosen.SetPiece), cur.DifficultyMult);
            EncounterContextCarrier.SetContext(cur.TerrainType, EncounterTier.Boss, EncounterContextCarrier.NeighborTerrains);
        }
        else if (cur.Objective == null)
        {
            var def = EncounterPoolLoader.BuildObjective(chosen.Objective, $"template:{chosen.Id}");
            if (def == null && !IsAnnihilate(chosen.Objective.Kind))
            {
                GD.PrintErr($"[Director] template '{chosen.Id}': its objective could not be built. The fight rolls as before.");
                return;
            }
            cur.Objective = def;
        }
        cur.MapRecipe = recipe;

        Active = chosen;
        var recipeDef = MapRecipeRegistry.Get(recipe);
        if (!string.IsNullOrEmpty(chosen.Deployment) && recipeDef != null)
            foreach (var d in recipeDef.Deployments)
                if (string.Equals(d.Id, chosen.Deployment, StringComparison.OrdinalIgnoreCase))
                { ActiveDeployment = d.Id; break; }

        if (!debug)
        {
            _history.Add(chosen.Id);
            while (_history.Count > _historyWindow)
                _history.RemoveAt(0);
        }

        GD.Print($"[Director] template '{chosen.Id}' on recipe '{recipe}'" +
                 $" (objective {(cur.Objective == null ? "annihilate" : cur.Objective.Kind)}," +
                 $" obstruction {chosen.Obstruction}, pressure {chosen.PressureMode}" +
                 $"{(string.IsNullOrEmpty(ActiveDeployment) ? "" : $", deployment {ActiveDeployment}")}).");
    }

    /// <summary>The template's pressure for this fight, as a map event. Null when
    /// the template says "none", or when nothing could be drawn to arrive. Only
    /// meaningful while DecidesPressure is true.</summary>
    public static MapEventDef BuildPressure(EncounterDefinition cur)
    {
        if (Active == null || cur == null || Active.PressureMode != EncounterTemplate.PressureInline
            || Active.Pressure == null)
            return null;

        // A debug fight's region has no encounter pool to draw arrivals from, so
        // the fight's own roster stands in.
        var fallback = new List<string>();
        if (cur.Enemies != null)
            foreach (var slot in cur.Enemies)
                if (!string.IsNullOrEmpty(slot.UnitId))
                    fallback.Add(slot.UnitId);

        return BattlefieldRoster.BuildPressure(
            Active.Pressure, cur.RegionId, cur.Tier.ToString().ToLowerInvariant(), cur.DifficultyMult,
            cur.Objective == null ? CombatObjectiveDef.KindAnnihilate : cur.Objective.Kind, fallback);
    }

    /// <summary>The launcher's dropdown: (none), (roll), then every template id.</summary>
    public static string[] DebugChoices()
    {
        EnsureLoaded();
        var items = new List<string> { DebugNone, DebugRoll };
        foreach (var t in _templates)
            items.Add(t.Id);
        return items.ToArray();
    }

    internal static EncounterTemplate DebugTemplate(string id)
    {
        EnsureLoaded();
        return _templates.Find(t => t.Id == id);
    }

    /// <summary>Loaded encounters for a map recipe, before eligibility and history filtering.</summary>
    internal static List<EncounterTemplate> TemplatesForRecipe(string recipe)
    {
        EnsureLoaded();
        return _templates.FindAll(t => t.Recipes.Contains(recipe));
    }

    // ── Eligibility ─────────────────────────────────────────────────────────

    /// <summary>The recipes this template could be fought on in this fight, or null
    /// with a reason when the template does not fit. `strict` is a real pick: tier,
    /// terrain, roster and history all count. A template the launcher names skips
    /// those, and keeps only the rules that would otherwise contradict the fight.</summary>
    private static List<string> RecipesFor(EncounterTemplate t, EncounterDefinition cur, EncounterTier tier,
                                           string terrain, bool strict, out string why)
    {
        why = "";
        string tierKey = tier.ToString().ToLowerInvariant();
        string kind = (t.Objective.Kind ?? "").Trim().ToLowerInvariant();

        if (cur.Objective != null && !string.Equals(cur.Objective.Kind, kind, StringComparison.OrdinalIgnoreCase))
        {
            why = $"the fight already has objective '{cur.Objective.Kind}', the template is '{kind}'.";
            return null;
        }

        int enemies = cur.Enemies == null ? 0 : cur.Enemies.Count;
        if (kind == CombatObjectiveDef.KindSeize && CompanionRoster.GetActiveParty().Count == 0)
        {
            why = "two caches need the wizard and at least one companion.";
            return null;
        }
        if (kind == CombatObjectiveDef.KindSlay && cur.Objective == null && enemies < 3)
        {
            why = "a slay fight needs three or more enemies.";
            return null;
        }

        if (strict)
        {
            if (t.SetPiece.Length > 0)
            {
                why = "only an archmage's own fight uses it.";
                return null;
            }
            if (t.Tiers.Count > 0 && !t.Tiers.Contains(tierKey))
            {
                why = $"tier '{tierKey}' is not one of its tiers.";
                return null;
            }
            if (_history.Contains(t.Id))
            {
                why = "it was used in one of the last fights.";
                return null;
            }
            if (enemies < t.MinEnemies)
            {
                why = $"it needs {t.MinEnemies} enemies, the fight has {enemies}.";
                return null;
            }
            if (t.AnyBehavior.Count > 0 && !RosterHasBehavior(cur, t.AnyBehavior))
            {
                why = "no enemy in the roster has one of its behaviours.";
                return null;
            }
        }

        var recipes = new List<string>();
        if (!string.IsNullOrEmpty(cur.MapRecipe))
        {
            // The fight names its own map. The template may ride along only when
            // that map is one of its own.
            foreach (var r in t.Recipes)
                if (string.Equals(r, cur.MapRecipe, StringComparison.OrdinalIgnoreCase))
                    recipes.Add(cur.MapRecipe);
            if (recipes.Count == 0)
            {
                why = $"the fight's map '{cur.MapRecipe}' is not one of its recipes.";
                return null;
            }
            return recipes;
        }

        if (!strict)
        {
            recipes.AddRange(t.Recipes);
            return recipes;
        }

        if (t.Terrains.Count > 0)
        {
            // The template names its own terrains; its recipes are built for it.
            if (string.IsNullOrEmpty(terrain) || !t.Terrains.Contains(terrain))
            {
                why = $"terrain '{terrain}' is not one of its terrains.";
                return null;
            }
            recipes.AddRange(t.Recipes);
        }
        else
        {
            foreach (var r in t.Recipes)
                if (BattlefieldRoster.RecipeFitsTerrain(cur.RegionId, tier, terrain, r))
                    recipes.Add(r);
        }
        if (recipes.Count == 0)
        {
            why = $"none of its recipes fits terrain '{terrain}'.";
            return null;
        }
        var fresh = recipes.FindAll(r => !BattlefieldRoster.WasRecent(r));
        return fresh.Count > 0 ? fresh : recipes;
    }

    private static bool RosterHasBehavior(EncounterDefinition cur, List<string> keys)
    {
        if (cur.Enemies == null)
            return false;
        foreach (var slot in cur.Enemies)
        {
            var def = UnitRegistry.Get(slot.UnitId);
            if (def == null || string.IsNullOrEmpty(def.BehaviorKey))
                continue;
            foreach (var k in keys)
                if (string.Equals(def.BehaviorKey, k, StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        return false;
    }

    private static int WeightedIndex(List<EncounterTemplate> pool)
    {
        float total = 0f;
        foreach (var t in pool)
            total += Mathf.Max(0f, t.Weight);
        if (total <= 0f)
            return 0;
        float roll = GD.Randf() * total;
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= Mathf.Max(0f, pool[i].Weight);
            if (roll <= 0f)
                return i;
        }
        return pool.Count - 1;
    }

    private static bool IsAnnihilate(string kind) =>
        string.IsNullOrEmpty(kind) ||
        string.Equals(kind.Trim(), CombatObjectiveDef.KindAnnihilate, StringComparison.OrdinalIgnoreCase);

    // ── Loading ─────────────────────────────────────────────────────────────

    private static void EnsureLoaded()
    {
        if (_loaded)
            return;
        _loaded = true;
        _templates.Clear();

        using var fa = FileAccess.Open(TemplatesPath, FileAccess.ModeFlags.Read);
        if (fa == null)
        {
            GD.Print($"[Director] No {TemplatesPath}. Every fight rolls as before.");
            return;
        }

        try
        {
            MapRecipeRegistry.EnsureLoaded();
            using var doc = JsonDocument.Parse(fa.GetAsText());
            var root = doc.RootElement;
            _templateChance = Mathf.Clamp(ReadFloat(root, "template_chance", 0.34f), 0f, 1f);
            _historyWindow = Math.Max(0, ReadInt(root, "history_window", 2));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("templates", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    var t = ParseTemplate(item);
                    if (t == null)
                        continue;
                    if (!seen.Add(t.Id))
                    {
                        GD.PushWarning($"[Director] template id '{t.Id}' appears twice; the second is skipped.");
                        continue;
                    }
                    _templates.Add(t);
                }
            }
            GD.Print($"[Director] Loaded {_templates.Count} template(s), chance {_templateChance:0.00}, " +
                     $"history window {_historyWindow}.");
        }
        catch (Exception e)
        {
            _templates.Clear();
            GD.PushError($"[Director] Parse error in {TemplatesPath}: {e.Message}");
        }
    }

    /// <summary>One template, validated. Null (with a warning) when it cannot be used.</summary>
    private static EncounterTemplate ParseTemplate(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return null;

        var t = new EncounterTemplate
        {
            Id = ReadString(item, "id", "").Trim(),
            DisplayName = ReadString(item, "display_name", ""),
            Deployment = ReadString(item, "deployment", ""),
            Obstruction = ReadString(item, "obstruction", EncounterTemplate.ObstructionRoll).Trim().ToLowerInvariant(),
            Weight = ReadFloat(item, "weight", 1f),
        };
        if (string.IsNullOrEmpty(t.Id))
        {
            GD.PushWarning("[Director] a template has no id; skipped.");
            return null;
        }

        t.SetPiece = ReadString(item, "set_piece", "").Trim();
        if (t.SetPiece.Length > 0 && SetPieceRegistry.Get(t.SetPiece) == null)
        {
            GD.PushWarning($"[Director] template '{t.Id}': no set piece '{t.SetPiece}'; skipped.");
            return null;
        }

        t.BarrierWall = ReadString(item, "barrier_wall", "").Trim();
        if (item.TryGetProperty("terrains", out var terrains) && terrains.ValueKind == JsonValueKind.Array)
            foreach (var tr in terrains.EnumerateArray())
                if (tr.ValueKind == JsonValueKind.String)
                    t.Terrains.Add((tr.GetString() ?? "").Trim());

        if (item.TryGetProperty("tiers", out var tiers) && tiers.ValueKind == JsonValueKind.Array)
            foreach (var tier in tiers.EnumerateArray())
                if (tier.ValueKind == JsonValueKind.String)
                    t.Tiers.Add((tier.GetString() ?? "").Trim().ToLowerInvariant());

        // Objective: the same fields an objective pool entry carries.
        if (item.TryGetProperty("objective", out var obj) && obj.ValueKind == JsonValueKind.Object)
        {
            t.Objective = new ObjectiveData
            {
                Kind = ReadString(obj, "kind", "annihilate").Trim().ToLowerInvariant(),
                Rounds = ReadInt(obj, "rounds", 0),
                WardUnitId = ReadString(obj, "wardUnitId", ""),
                BreachLimit = ReadInt(obj, "breachLimit", 2),
                ZoneAnchor = ReadString(obj, "zoneAnchor", "player_spawn"),
                ZoneRadius = ReadInt(obj, "zoneRadius", 2),
                Description = ReadString(obj, "description", ""),
            };
        }
        string kind = t.Objective.Kind;
        if (!CombatObjectiveDef.IsKnownKind(kind))
        {
            GD.PushWarning($"[Director] template '{t.Id}': objective kind '{kind}' is not one this build plays; skipped.");
            return null;
        }

        if (item.TryGetProperty("recipes", out var recipes) && recipes.ValueKind == JsonValueKind.Array)
        {
            foreach (var r in recipes.EnumerateArray())
            {
                if (r.ValueKind != JsonValueKind.String)
                    continue;
                string id = (r.GetString() ?? "").Trim();
                if (MapRecipeRegistry.Get(id) == null)
                {
                    GD.PushWarning($"[Director] template '{t.Id}': no recipe '{id}'; that recipe is dropped.");
                    continue;
                }
                t.Recipes.Add(id);
            }
        }
        if (t.Recipes.Count == 0)
        {
            GD.PushWarning($"[Director] template '{t.Id}' has no usable recipe; skipped.");
            return null;
        }

        if (t.Obstruction != EncounterTemplate.ObstructionRoll &&
            t.Obstruction != EncounterTemplate.ObstructionNone &&
            t.Obstruction != EncounterTemplate.ObstructionBarrier)
        {
            GD.PushWarning($"[Director] template '{t.Id}': unknown obstruction '{t.Obstruction}'; treated as roll.");
            t.Obstruction = EncounterTemplate.ObstructionRoll;
        }
        // A wall through the middle would cut these objectives in two (the rule
        // CombatManager.ConfigureGridObstruction already applies to a rolled barrier).
        if (t.Obstruction == EncounterTemplate.ObstructionBarrier &&
            (kind == CombatObjectiveDef.KindReach || kind == CombatObjectiveDef.KindHoldZone ||
             kind == CombatObjectiveDef.KindProtect))
        {
            GD.PushWarning($"[Director] template '{t.Id}': a barrier is not allowed on a '{kind}' fight; skipped.");
            return null;
        }

        if (item.TryGetProperty("pressure", out var pr))
        {
            if (pr.ValueKind == JsonValueKind.String)
            {
                string mode = (pr.GetString() ?? "").Trim().ToLowerInvariant();
                t.PressureMode = mode == EncounterTemplate.PressureNone
                    ? EncounterTemplate.PressureNone
                    : EncounterTemplate.PressureRoll;
            }
            else if (pr.ValueKind == JsonValueKind.Object)
            {
                string pk = ReadString(pr, "kind", "none").Trim().ToLowerInvariant();
                if (pk == "roll")
                    t.PressureMode = EncounterTemplate.PressureRoll;
                else if (pk == "none")
                    t.PressureMode = EncounterTemplate.PressureNone;
                else if (pk == "arrival" || pk == "turn")
                {
                    t.PressureMode = EncounterTemplate.PressureInline;
                    t.Pressure = ParsePressure(pr, pk);
                }
                else
                {
                    GD.PushWarning($"[Director] template '{t.Id}': unknown pressure kind '{pk}'; treated as none.");
                    t.PressureMode = EncounterTemplate.PressureNone;
                }
            }
        }

        if (item.TryGetProperty("requires", out var req) && req.ValueKind == JsonValueKind.Object)
        {
            t.MinEnemies = ReadInt(req, "min_enemies", 0);
            if (req.TryGetProperty("any_behavior", out var beh) && beh.ValueKind == JsonValueKind.Array)
                foreach (var b in beh.EnumerateArray())
                    if (b.ValueKind == JsonValueKind.String)
                        t.AnyBehavior.Add((b.GetString() ?? "").Trim());
        }

        return t;
    }

    /// <summary>An inline pressure entry, in the shape and key names of a
    /// pressure_pools entry in battlefield_rotation.json.</summary>
    private static BattlefieldRoster.PressureEntry ParsePressure(JsonElement item, string kind)
    {
        var e = new BattlefieldRoster.PressureEntry
        {
            Kind = kind,
            Id = ReadString(item, "id", ""),
            Round = ReadInt(item, "round", 3),
            RepeatEvery = ReadInt(item, "repeat_every", 0),
            Telegraph = ReadInt(item, "telegraph", 1),
            When = ReadString(item, "when", ""),
            At = ReadString(item, "at", "flank:3"),
            Count = ReadInt(item, "count", 2),
            Pool = ReadString(item, "pool", ""),
            Announce = ReadString(item, "announce", ""),
            Wake = ReadString(item, "wake", ""),
            From = ReadString(item, "from", "annihilate"),
            To = ReadString(item, "to", "survive"),
            Rounds = ReadInt(item, "rounds", 0),
            ZoneAnchor = ReadString(item, "zoneAnchor", "midpoint"),
            ZoneRadius = ReadInt(item, "zoneRadius", 2),
            BreachLimit = ReadInt(item, "breachLimit", 2),
            Description = ReadString(item, "description", ""),
        };
        if (item.TryGetProperty("lever", out var lv) && lv.ValueKind == JsonValueKind.Object)
        {
            e.LeverAt = ReadString(lv, "at", "midpoint");
            e.LeverMode = ReadString(lv, "mode", "hold");
            e.LeverAmount = ReadInt(lv, "amount", 1);
        }
        return e;
    }

    // ── Small helpers ───────────────────────────────────────────────────────

    private static string ReadString(JsonElement o, string key, string def) =>
        o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? def) : def;

    private static int ReadInt(JsonElement o, string key, int def) =>
        o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : def;

    private static float ReadFloat(JsonElement o, string key, float def) =>
        o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : def;
}
