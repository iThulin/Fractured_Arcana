using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CampusMeals.cs
//
// Purpose:        What the restored Refectory does. The guild picks one
//                 standing order at its door, and every party that sets
//                 out carries that meal: lunch heals once after the first
//                 fight won, supper heals less after each of the first
//                 two. Nobody who is down gets up for it.
// Layer:          Systems (campus)
// Collaborators:  CycleState.MealPlan and PartyMeals (the state),
//                 ExpeditionManager.CampusProjects.cs (packs and serves),
//                 StrategicView.CampusProjects.cs (the picker)
// See:            docs/eternal_academy_v1.md section 7
// ============================================================

/// <summary>The Refectory's meals (see the file header).</summary>
public static class CampusMeals
{
    public const string RestoredFlag = "campus_refectory_complete";
    public const string Lunch = "lunch";
    public const string Supper = "supper";

    /// <summary>Percent of each fighter's full health one serving heals, and how many servings.</summary>
    public static (int percent, int servings) Of(string plan) => plan switch
    {
        Lunch => (10, 1),
        Supper => (5, 2),
        _ => (0, 0),
    };

    public static string NameOf(string plan) => plan switch
    {
        Lunch => "Packed Lunch",
        Supper => "Hot Supper",
        _ => "no meal",
    };

    public static bool Open(GuildSaveData save) => save?.HasFlag(RestoredFlag) == true;

    /// <summary>A party sets out: it carries the standing order, if there is one.</summary>
    public static void Pack(GuildSaveData save, string partyId)
    {
        if (save?.Cycle == null || string.IsNullOrEmpty(partyId))
        {
            return;
        }
        save.Cycle.PartyMeals ??= new Dictionary<string, string>();
        save.Cycle.PartyMeals.Remove(partyId);
        var (_, servings) = Of(save.Cycle.MealPlan);
        if (Open(save) && servings > 0)
        {
            save.Cycle.PartyMeals[partyId] = $"{save.Cycle.MealPlan}:{servings}";
        }
        SaveManager.MarkDirty();
    }

    /// <summary>The meal a party still carries, and its servings. ("", 0) for none.</summary>
    public static (string plan, int left) Carried(CycleState cycle, string partyId)
    {
        if (cycle?.PartyMeals == null || partyId == null || !cycle.PartyMeals.TryGetValue(partyId, out string text))
        {
            return ("", 0);
        }
        string[] f = (text ?? "").Split(':');
        return f.Length == 2 && int.TryParse(f[1], out int left) && left > 0 ? (f[0], left) : ("", 0);
    }

    /// <summary>A fight was won: use one serving. Returns the percent to heal, 0 when none is left.</summary>
    public static int Serve(CycleState cycle, string partyId)
    {
        var (plan, left) = Carried(cycle, partyId);
        if (left <= 0)
        {
            return 0;
        }
        if (left == 1)
        {
            cycle.PartyMeals.Remove(partyId);
        }
        else
        {
            cycle.PartyMeals[partyId] = $"{plan}:{left - 1}";
        }
        SaveManager.MarkDirty();
        return Of(plan).percent;
    }

    /// <summary>Health after one serving: rounded up, never past the maximum, and nothing for someone
    /// who is down (0) or unhurt (below 0).</summary>
    public static int Healed(int health, int max, int percent)
        => health <= 0 ? health : Math.Min(max, health + (max * percent + 99) / 100);

    /// <summary>The picker, as a page: the two meals and none.</summary>
    public static NarrativeEncounterData Picker(GuildSaveData save)
    {
        var page = new NarrativeEncounterData
        {
            Id = "campus_meal_picker",
            Title = "The Refectory",
            Body = "The ovens are lit. Choose what every party takes with it. You can change this here at any time. "
                   + $"A party already in the field keeps what it left with.\n\nNow: {NameOf(save?.Cycle?.MealPlan)}.",
        };
        page.Choices.Add(new EncounterChoice { Label = "Packed Lunch: after the first fight won, everyone still standing heals 10% of their full health." });
        page.Choices.Add(new EncounterChoice { Label = "Hot Supper: after each of the first two fights won, everyone still standing heals 5% of their full health." });
        page.Choices.Add(new EncounterChoice { Label = "No meals" });
        return page;
    }

    /// <summary>The plan the picker's choice stands for.</summary>
    public static string PlanAt(int index) => index switch { 0 => Lunch, 1 => Supper, _ => "" };
}
