using Godot;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// ============================================================
// CardVerifier.Tiers.cs
//
// Purpose:        The half of the card checker that looks at what a
//                 card DOES at each upgrade tier, not only whether
//                 it loads. Builds every half as the game would sell
//                 it (base, then tiers 1 to 4) and reports:
//                   - keys the effect, targeter or condition never
//                     reads, so the author's number does nothing
//                   - upgrade steps that change nothing, patch a
//                     path that is not there, patch the other half,
//                     or carry a tier the shop can never sell
//                   - an effect that changed under unchanged text
//                   - damage, armor and similar amounts the text
//                     does not mention
//                   - "requires" keys the cast check does not know
// Layer:          Dev tooling
// Collaborators:  CardVerifier.cs (entry point, node walks, report),
//                 CardUpgradeApplier.cs (the patcher the game uses),
//                 CardScriptRegistry (the factories under test)
// ============================================================

public static partial class CardVerifier
{
    private const int MaxTier = 4;

    /// <summary>Keys CombatManager.CheckCastRequirements has a case for. Any other key
    /// passes at cast time, so the card has no gate at all.</summary>
    private static readonly HashSet<string> KnownRequires = new(StringComparer.OrdinalIgnoreCase)
    {
        "stone_tile", "ice_tile", "fire_tile", "storm_tile", "enemy_casting", "non_elite_target",
        "friendly_glyph_tile", "empty_tile", "memorial_tile", "memorial_or_spirit_tile",
        "any_memorial", "two_memorials_nearby", "memorial_or_spirit_nearby", "any_spirit",
        "spirit_or_memorial", "memorial_within_1", "memorial_within_2", "memorial_near_target",
        "memorial_by_target", "spirit_pair", "spirit_by_ally", "discard_pile",
        "enemy_died_this_turn", "any_risen", "growth_tile", "old_growth_tile", "any_growth",
        "part_room", "attacker_part_room", "part_on_target", "setup_target",
        "overheated_target", "heated_target", "linked_target", "any_construct",
        "any_turret", "any_linked_enemy", "any_linked_construct", "charged_capacitor",
        "construct_in_hand", "lost_construct",
        "any_harvest", "adjacent_growth", "growth_within_3", "any_old_growth", "old_growth_near_target",
        "ally_on_young_growth", "any_deadwood", "any_carcass", "any_wildlife", "wildlife_nearby",
        "alpha_target", "boar_can_charge", "painted_ally_on_growth", "ally_with_deck"
    };

    /// <summary>Keys JsonCardLoader.BuildHalf reads from a half.</summary>
    private static readonly HashSet<string> KnownHalfKeys = new()
    {
        "name", "mana", "speed", "rules_text", "glyph_text", "glyph_trigger", "tags", "targeting",
        "effect", "requires", "vfx", "can_channel", "once_per_fight"
    };

    /// <summary>Effect type and the key whose number the rules text has to show.</summary>
    private static readonly Dictionary<string, string> TextNumbers = new()
    {
        { "damage", "amount" }, { "self_damage", "amount" }, { "armor", "amount" },
        { "grant_armor", "amount" }, { "shield", "amount" }, { "heal", "amount" },
        { "draw", "count" }, { "gain_mana", "amount" }, { "push", "tiles" }, { "pull", "tiles" },
        { "push_aimed", "tiles" }
    };

    private enum NodeKind { Effect, Targeter, Predicate }

    // ── Tier walk ───────────────────────────────────────────────────

    /// <summary>Checks both halves of a card at every tier.</summary>
    private static void VerifyTiers(string json, string file, bool ready, RunState run)
    {
        // A card still marked wip or stub is allowed to be unfinished, so these are only
        // warnings on it.
        var sink = ready ? run.Errors : run.Warnings;

        var root = JsonNode.Parse(json);
        var steps = root["upgrades"] as JsonArray ?? new JsonArray();
        VerifySteps(steps, file, sink);
        if (steps.Count > 0 && !SharedStepDoesSomething(root, FindStep(steps, "top", 1)))
            sink.Add($"{file} T1: the shared step changes nothing on either half");

        foreach (string half in new[] { "top", "bottom" })
        {
            if (root[half] is not JsonObject)
                continue;

            var seen = new HashSet<string>();
            var state = root.DeepClone();
            CheckHalfState(state[half], $"{file}:{half}", "base", seen, sink, run);

            bool ended = false;
            for (int tier = 1; tier <= MaxTier; tier++)
            {
                var step = FindStep(steps, half, tier);
                if (step == null)
                {
                    if (!ended)
                        run.LastTier[tier - 1] = run.LastTier.GetValueOrDefault(tier - 1) + 1;
                    ended = true;
                    continue;
                }
                if (ended)
                    sink.Add($"{file}:{half} T{tier}: a tier before this one is not written, so this one cannot be bought");

                var before = state[half].DeepClone();
                foreach (var change in step["changes"] as JsonArray ?? new JsonArray())
                {
                    string target = Str(change?["half"]);
                    string field = Str(change?["field"]);
                    if (target != half || string.IsNullOrEmpty(field) || change["value"] == null)
                        continue;   // VerifySteps reports the malformed ones
                    if (!CardUpgradeApplier.ApplyPatch(state[half], field, change["value"]))
                        sink.Add($"{file}:{half} T{tier}: '{field}' is not a path on this card, so the change is lost");
                }

                bool played = !SameKeys(before, state[half], "effect", "targeting", "mana", "speed",
                    "requires", "can_channel", "once_per_fight");
                bool ruled = !SameKeys(before, state[half], "effect", "targeting", "requires");
                bool reworded = !SameKeys(before, state[half], "rules_text");

                if (!played && tier == 1)
                    run.Warnings.Add($"{file}:{half} T1: the shared step changes nothing on this half");
                else if (!played)
                    sink.Add($"{file}:{half} T{tier}: the step changes nothing in play");
                else if (ruled && !reworded)
                    run.Warnings.Add($"{file}:{half} T{tier}: the effect changed but the rules text did not");

                CheckHalfState(state[half], $"{file}:{half}", $"T{tier}", seen, sink, run);
            }
            if (!ended)
                run.LastTier[MaxTier] = run.LastTier.GetValueOrDefault(MaxTier) + 1;
        }
    }

    private static bool SharedStepDoesSomething(JsonNode root, JsonNode step)
    {
        foreach (var change in step?["changes"] as JsonArray ?? new JsonArray())
        {
            string half = Str(change?["half"]);
            string field = Str(change?["field"]);
            if (half is not ("top" or "bottom") || field is null or "rules_text" || root[half] == null)
                continue;
            var after = root[half].DeepClone();
            if (CardUpgradeApplier.ApplyPatch(after, field, change["value"]) && !JsonNode.DeepEquals(after, root[half]))
                return true;
        }
        return false;
    }

    /// <summary>The step the game applies: tier 1 is shared, tiers 2 to 4 belong to a half.</summary>
    private static JsonNode FindStep(JsonArray steps, string half, int tier)
    {
        string wanted = tier == 1 ? "both" : half;
        foreach (var step in steps)
            if (Int(step?["tier"]) == tier && Str(step["half"]) == wanted)
                return step;
        return null;
    }

    private static void VerifySteps(JsonArray steps, string file, List<string> sink)
    {
        var sold = new HashSet<string>();
        foreach (var step in steps)
        {
            int tier = Int(step?["tier"]);
            string half = Str(step?["half"]);
            string where = $"{file}:upgrades tier {tier} '{half}'";

            bool sellable = tier == 1 ? half == "both" : tier <= MaxTier && tier > 1 && half is "top" or "bottom";
            if (!sellable)
                sink.Add($"{where}: this step can never be bought (tier 1 is 'both', tiers 2 to {MaxTier} are 'top' or 'bottom')");
            else if (!sold.Add($"{tier}{half}"))
                sink.Add($"{where}: written twice, only the first is used");

            foreach (var change in step?["changes"] as JsonArray ?? new JsonArray())
            {
                string target = Str(change?["half"]);
                string field = Str(change?["field"]);
                if (target is not ("top" or "bottom") || string.IsNullOrEmpty(field) || change["value"] == null)
                    sink.Add($"{where}: a change needs 'half', 'field' and 'value' ({field})");
                else if (half != "both" && target != half)
                    sink.Add($"{where}: changes '{field}' on the other half");
            }
        }
    }

    // ── One half at one tier ────────────────────────────────────────

    private static void CheckHalfState(JsonNode half, string where, string tier, HashSet<string> seen,
        List<string> sink, RunState run)
    {
        // Each fault is reported once, at the first tier that has it.
        void Report(List<string> list, string message)
        {
            if (seen.Add(message))
                list.Add($"{where} {tier}: {message}");
        }

        var element = JsonDocument.Parse(half.ToJsonString()).RootElement;

        // The load checks run on the finished tier, so a node patched in is walked too.
        var scratch = new RunState();
        VerifyHalf(element, "", scratch);
        foreach (string e in scratch.Errors)
            Report(run.Errors, e.TrimStart('.', ':', ' '));
        foreach (string w in scratch.Warnings)
            Report(run.Warnings, w.TrimStart('.', ':', ' '));
        if (tier == "base")
        {
            Merge(run.StatusInventory, scratch.StatusInventory);
            Merge(run.SummonInventory, scratch.SummonInventory);
        }

        foreach (var p in element.EnumerateObject())
            if (!KnownHalfKeys.Contains(p.Name) && !p.Name.StartsWith('_'))
                Report(sink, $"the loader never reads '{p.Name}' on a half");

        if (string.IsNullOrWhiteSpace(GetString(element, "rules_text")))
            Report(sink, "the rules text is missing or is not text");

        if (element.TryGetProperty("requires", out var requires) && requires.ValueKind == JsonValueKind.Array)
            foreach (var r in requires.EnumerateArray())
                if (!KnownRequires.Contains(r.GetString() ?? ""))
                    Report(sink, $"unknown requires key '{r.GetString()}', so the card has no gate");

        if (element.TryGetProperty("targeting", out var targeting))
            FindUnreadKeys(targeting, NodeKind.Targeter, m => Report(sink, m));
        if (element.TryGetProperty("effect", out var effect))
        {
            FindUnreadKeys(effect, NodeKind.Effect, m => Report(sink, m));
            CheckTextNumbers(effect, GetString(element, "rules_text") ?? "", m => Report(run.Warnings, m));
        }
    }

    private static void Merge(Dictionary<string, int> into, Dictionary<string, int> from)
    {
        foreach (var kv in from)
            into[kv.Key] = into.GetValueOrDefault(kv.Key) + kv.Value;
    }

    /// <summary>Warns when a plain amount in the effect is not a number the player can read.</summary>
    private static void CheckTextNumbers(JsonElement node, string text, Action<string> report)
    {
        if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in node.EnumerateArray())
                CheckTextNumbers(child, text, report);
            return;
        }
        if (node.ValueKind != JsonValueKind.Object)
            return;

        string type = GetString(node, "type")?.ToLowerInvariant();
        if (type != null && TextNumbers.TryGetValue(type, out string key)
            && node.TryGetProperty(key, out var amount) && amount.ValueKind == JsonValueKind.Number
            && amount.TryGetInt32(out int n) && n > 0
            && !Regex.IsMatch(text, $@"(?<!\d){n}(?!\d)")
            && !(n == 1 && Regex.IsMatch(text, @"\b(a|an|another|one)\b", RegexOptions.IgnoreCase)))
            report($"'{type}' uses {n}, but the rules text never says {n}");

        foreach (var p in node.EnumerateObject())
            CheckTextNumbers(p.Value, text, report);
    }

    // ── Keys nothing reads ──────────────────────────────────────────

    /// <summary>Findings per distinct node, so the same node at five tiers is built once.</summary>
    private static readonly Dictionary<string, List<string>> _unreadCache = new();

    /// <summary>
    /// Reports each key on a typed node that its factory ignores. The factory is run on the
    /// node as written, then with the key removed and with other values in its place. If the
    /// built object never differs and never fails, the key does nothing.
    /// </summary>
    private static void FindUnreadKeys(JsonElement node, NodeKind kind, Action<string> report)
    {
        if (node.ValueKind != JsonValueKind.Object || GetString(node, "type") is not string type
            || !IsRegistered(type, kind))
            return;   // the node walk reports these

        string cacheKey = $"{kind}|{node.GetRawText()}";
        if (!_unreadCache.TryGetValue(cacheKey, out var unread))
        {
            unread = new List<string>();
            _unreadCache[cacheKey] = unread;
            string built = TryBuild(node, kind);
            // A node that cannot be built is already an error, and one that builds
            // differently each time cannot be compared.
            if (built != null && built == TryBuild(node, kind))
                ProbeKeys(JsonNode.Parse(node.GetRawText()), built, kind, type, unread);
        }
        foreach (string key in unread)
            report($"'{type}' never reads '{key}'");

        VisitTypedChildren(node, (child, childKind) => FindUnreadKeys(child, childKind, report));
    }

    private static void ProbeKeys(JsonNode root, string built, NodeKind kind, string type, List<string> unread)
    {
        var paths = new List<string>();
        CollectKeyPaths(root, "", paths);
        foreach (string path in paths)
        {
            bool read = false;
            foreach (var variant in Variants(root, path))
            {
                if (TryBuild(JsonDocument.Parse(variant.ToJsonString()).RootElement, kind) != built)
                {
                    read = true;
                    break;
                }
            }
            if (!read)
                unread.Add(path);
        }
    }

    /// <summary>Every key on the node, including those of nested objects with no type of
    /// their own. A nested typed node is probed on its own.</summary>
    private static void CollectKeyPaths(JsonNode node, string prefix, List<string> into)
    {
        if (node is not JsonObject obj)
            return;
        foreach (var kv in obj)
        {
            if (kv.Key == "type" && prefix == "" || kv.Key.StartsWith('_'))
                continue;
            into.Add(prefix + kv.Key);
            if (kv.Value is JsonObject inner && inner["type"] == null)
                CollectKeyPaths(inner, prefix + kv.Key + ".", into);
        }
    }

    /// <summary>The node with one key removed, then with other values in its place.</summary>
    private static IEnumerable<JsonNode> Variants(JsonNode root, string path)
    {
        string[] keys = path.Split('.');
        JsonNode With(JsonNode value, bool remove)
        {
            var copy = root.DeepClone();
            var at = copy;
            for (int i = 0; i < keys.Length - 1; i++)
                at = at[keys[i]];
            if (remove)
                at.AsObject().Remove(keys[^1]);
            else
                at[keys[^1]] = value;
            return copy;
        }

        JsonNode current = root;
        foreach (string key in keys)
            current = current[key];

        yield return With(null, true);
        switch (current?.GetValueKind())
        {
            case JsonValueKind.Number:
                yield return With(current.GetValue<double>() + 7, false);
                yield return With(0, false);
                break;
            case JsonValueKind.True:
                yield return With(false, false);
                break;
            case JsonValueKind.False:
                yield return With(true, false);
                break;
            case JsonValueKind.String:
                // A word that matches the default builds the same thing as no word at all,
                // so try one that is nonsense, then every word any card uses.
                yield return With("?", false);
                foreach (string word in _words)
                    yield return With(word, false);
                break;
            case JsonValueKind.Array:
                yield return With(new JsonArray(), false);
                break;
        }
    }

    /// <summary>Every one-word text value the cards use (elements, statuses, strengths).</summary>
    private static readonly HashSet<string> _words = new();

    private static void CollectWords(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Array)
            foreach (var child in node.EnumerateArray())
                CollectWords(child);
        else if (node.ValueKind == JsonValueKind.Object)
            foreach (var p in node.EnumerateObject())
                CollectWords(p.Value);
        else if (node.ValueKind == JsonValueKind.String && !node.GetString().Contains(' '))
            _words.Add(node.GetString());
    }

    // ── Building and comparing nodes ────────────────────────────────

    private static bool IsRegistered(string type, NodeKind kind) => kind switch
    {
        NodeKind.Effect => CardScriptRegistry.HasEffect(type),
        NodeKind.Targeter => CardScriptRegistry.HasTargeter(type),
        _ => CardScriptRegistry.HasPredicate(type),
    };

    /// <summary>What the factory made of the node, as text. Null when it refused the node.</summary>
    private static string TryBuild(JsonElement node, NodeKind kind)
    {
        try
        {
            object made = kind switch
            {
                NodeKind.Effect => CardScriptRegistry.BuildEffect(node),
                NodeKind.Targeter => CardScriptRegistry.BuildTargeter(node),
                _ => CardScriptRegistry.BuildPredicate(node),
            };
            var sb = new StringBuilder();
            Describe(made, sb, new HashSet<object>(ReferenceEqualityComparer.Instance));
            return sb.ToString();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Writes out an object field by field, so two built effects can be compared.</summary>
    private static void Describe(object o, StringBuilder sb, HashSet<object> seen)
    {
        if (o == null)
        {
            sb.Append("null;");
            return;
        }
        var type = o.GetType();
        if (type.IsPrimitive || type.IsEnum || o is string || o is decimal)
        {
            sb.Append(o).Append(';');
            return;
        }
        if (o is GodotObject or MemberInfo or JsonElement)
        {
            sb.Append(type.Name).Append(';');
            return;
        }
        if (!type.IsValueType && !seen.Add(o))
        {
            sb.Append("seen;");
            return;
        }

        sb.Append(type.Name).Append('{');
        if (o is Delegate d)
        {
            sb.Append(d.Method.Name).Append(';');
            Describe(d.Target, sb, seen);
        }
        else if (o is IEnumerable items)
        {
            foreach (object item in items)
                Describe(item, sb, seen);
        }
        else
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    sb.Append(f.Name).Append('=');
                    Describe(f.GetValue(o), sb, seen);
                }
        }
        sb.Append('}');
    }

    /// <summary>Calls back for each typed node directly inside this one: an effect in any key,
    /// a targeter under "targeting", a condition under "if", "predicate" or "predicates".</summary>
    private static void VisitTypedChildren(JsonElement node, Action<JsonElement, NodeKind> visit)
    {
        foreach (var p in node.EnumerateObject())
        {
            var kind = p.Name switch
            {
                "targeting" => NodeKind.Targeter,
                "if" or "predicate" or "predicates" => NodeKind.Predicate,
                _ => NodeKind.Effect,
            };
            VisitTyped(p.Value, kind, visit);
        }
    }

    private static void VisitTyped(JsonElement value, NodeKind kind, Action<JsonElement, NodeKind> visit)
    {
        if (value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray())
                VisitTyped(item, kind, visit);
        else if (value.ValueKind == JsonValueKind.Object)
        {
            if (GetString(value, "type") != null)
                visit(value, kind);
            else
                VisitTypedChildren(value, visit);
        }
    }

    // ── Small readers ───────────────────────────────────────────────

    private static bool SameKeys(JsonNode a, JsonNode b, params string[] keys)
    {
        foreach (string key in keys)
            if (!JsonNode.DeepEquals(a[key], b[key]))
                return false;
        return true;
    }

    private static string Str(JsonNode n)
        => n is JsonValue v && v.TryGetValue(out string s) ? s : null;

    private static int Int(JsonNode n)
        => n is JsonValue v && v.TryGetValue(out int i) ? i : 0;
}
