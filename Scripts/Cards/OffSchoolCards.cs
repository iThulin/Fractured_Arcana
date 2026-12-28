using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

// ============================================================
// OffSchoolCards.cs
//
// Purpose:        What an Adept may be offered from another school, and
//                 what such a card needs from the board.
//                 A card is left out when either half reads, spends or
//                 gains a resource only its own school has: for an Adept
//                 that half would do less than it says. The rules text
//                 names the resource in nearly every case. The effect
//                 types in ResourceTypes cover the halves whose text
//                 does not.
// Layer:          Data
// Collaborators:  CardRewardScreen.cs (the last draft slot),
//                 CardDatabase.cs (the pool this filters),
//                 JsonCardLoader.cs (card source),
//                 CompanionRoster.cs and SchoolMasteryService.cs
//                 (which schools are open)
// See:            docs/class_identity_adept_v1.md section 9
// ============================================================

/// <summary>The rules for the Adept's off-school draft slot.</summary>
public static class OffSchoolCards
{
    private static readonly Regex ResourceWords = new(
        @"\b(?:Charges?|Foresight|Overdraft|Overdrawn|Overcharged?|Time Bank|Wilding|Weave(?! Mirror)|Riot|Grief|Flood|"
        + @"[Aa]ttunement|[Hh]ighest element|Schematics|Heat|Pen|Grimoire|leaf|spells? you have cast)\b");

    /// <summary>Effects and predicates that read a school's own state without the text naming it.</summary>
    private static readonly HashSet<string> ResourceTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "damage_per_spell_cast", "move_per_spell_cast", "has_cast_spell_this_turn", "disintegrate",
        "worldshaper", "alchemy_of_ruin", "imbue_highest", "primordial_surge", "terraform",
        "free_leaf_cast", "pen", "memorize", "recite_oldest", "master_schematic", "fast_forward",
    };

    /// <summary>Sentences that only add to a half that works without them.</summary>
    private static readonly Regex BonusSentence = new(
        @"^If | mature by |, or \d+ if|, \+\d|^Your glyphs on its path|^When you summon there");

    private static readonly (string Name, Regex Words)[] Needs =
    {
        ("memorials", new Regex(@"(?<!leave a )(?<!leaves a )(?<!leaves a Strong )(?<!Create a )(?<!Memorial Ground, a )\bmemorials?\b")),
        ("spirits", new Regex(@"\b[Yy]our spirits|of your spirits|[Tt]arget spirit|a spirit or memorial|memorial or spirit")),
        ("risen enemies", new Regex(@"risen enem")),
        ("living ground", new Regex(@"living (?:ground|tiles)|Old Growth|Thickets|growth under|each growth stage")),
        ("wildlife", new Regex(@"[Yy]our (?:other )?wildlife|: wildlife deals|nearest Boar")),
        ("glyphs", new Regex(@"your (?:prepared |spent )?glyphs|all prepared glyphs|glyphs? you control")),
        ("a Named unit", new Regex(@"\bNamed\b|your Names")),
        ("a construct", new Regex(@"constructs? you control|\b[Yy]our (?:sturdiest )?constructs?|[Tt]arget construct|next construct|[Ff]riendly constructs|your (?:turrets|Capacitor)|[Aa] construct within")),
        ("Linked units", new Regex(@"every Linked|newest Conduit Link")),
        ("a structure", new Regex(@"your structures")),
        ("a scheduled spell", new Regex(@"scheduled spell")),
        ("imbued tiles", new Regex(@"Requires an? \w+ tile|^Destroy an? \w+ tile|reaction on the board")),
    };

    private static readonly Dictionary<string, bool> _usesResource = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The schools an Adept may be offered cards from: those of the arcane companions in the
    /// active party, and those with enough mastery to unlock. In enum order, so a seeded draft repeats.</summary>
    public static List<CardSchool> OpenSchools(GuildSaveData save)
    {
        var party = CompanionRoster.GetActiveParty();
        return Enum.GetValues<CardSchool>()
            .Where(school => school != CardSchool.Adept
                && (party.Any(c => string.Equals(c.School, school.ToString(), StringComparison.OrdinalIgnoreCase))
                    || SchoolMasteryService.Points(save, school.ToString()) >= SchoolMasteryService.DeclarableThreshold))
            .ToList();
    }

    /// <summary>The weighted draft pool of each open school, holding only cards an Adept can use in full.</summary>
    public static List<List<CardBlueprint>> OpenPools(GuildSaveData save)
        => OpenSchools(save)
            .Select(school => CardDatabase.WeightedDraftPool(school, save).Where(bp => !UsesSchoolResource(bp.Id)).ToList())
            .Where(pool => pool.Count > 0)
            .ToList();

    /// <summary>True when either half needs, spends or gains a resource that only the card's own school has.</summary>
    public static bool UsesSchoolResource(string cardId)
    {
        if (_usesResource.TryGetValue(cardId, out bool known))
            return known;

        bool uses = false;
        using (var doc = Source(cardId))
        {
            if (doc != null)
                foreach (string half in new[] { "top", "bottom" })
                    if (doc.RootElement.TryGetProperty(half, out var node))
                        uses |= ResourceWords.IsMatch(RulesText(node)) || HasResourceType(node);
        }
        return _usesResource[cardId] = uses;
    }

    /// <summary>One plain line on what the card needs before it works, or an empty string.</summary>
    public static string NeedsLine(string cardId)
    {
        using var doc = Source(cardId);
        if (doc == null)
            return "";

        string top = HalfNeeds(doc.RootElement, "top");
        string bottom = HalfNeeds(doc.RootElement, "bottom");
        if (top == bottom)
            return top == "" ? "" : $"Needs {top}";
        if (bottom == "")
            return $"Top half needs {top}";
        return top == "" ? $"Bottom half needs {bottom}" : $"Top half needs {top}\nBottom half needs {bottom}";
    }

    private static string HalfNeeds(JsonElement card, string half)
    {
        if (!card.TryGetProperty(half, out var node))
            return "";
        var sentences = Regex.Split(RulesText(node), @"(?<=\.)\s+").Where(s => !BonusSentence.IsMatch(s)).ToList();
        return string.Join(" or ", Needs.Where(n => sentences.Any(n.Words.IsMatch)).Select(n => n.Name));
    }

    private static JsonDocument Source(string cardId)
    {
        string json = JsonCardLoader.SourceOf(cardId);
        return json == null ? null : JsonDocument.Parse(json);
    }

    private static string RulesText(JsonElement half)
        => half.TryGetProperty("rules_text", out var text) ? text.GetString() ?? "" : "";

    private static bool HasResourceType(JsonElement node) => node.ValueKind switch
    {
        JsonValueKind.Object => node.EnumerateObject().Any(p =>
            p.Name == "type" && p.Value.ValueKind == JsonValueKind.String
                ? ResourceTypes.Contains(p.Value.GetString())
                : HasResourceType(p.Value)),
        JsonValueKind.Array => node.EnumerateArray().Any(HasResourceType),
        _ => false,
    };
}
