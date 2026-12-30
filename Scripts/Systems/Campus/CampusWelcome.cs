using System.Collections.Generic;

// ============================================================
// CampusWelcome.cs
//
// Purpose:        The one page that introduces the campus, after a
//                 guild's first expedition: three goals worth having
//                 first, the whole build list, or nothing. A hall that
//                 stands is offered as its next step. The page buys
//                 nothing; it only says where to go.
// Layer:          Systems (campus)
// Collaborators:  CampusConstruction.cs and CampusProjects.cs (prices and
//                 what comes next), CampusDevelopment.cs (WelcomeSeen),
//                 StrategicView.CampusWelcome.cs (shows it, and goes)
// See:            docs/eternal_academy_v1.md section 18
// ============================================================

/// <summary>The introduction to the campus (see the file header). Stateless.</summary>
public static class CampusWelcome
{
    public const string RefectoryId = "refectory";

    /// <summary>Where a choice on the page leads.</summary>
    public enum Goal
    {
        /// <summary>Close the page.</summary>
        Nothing,
        /// <summary>Turn on Build. With a building id, say which one to look for.</summary>
        Build,
        /// <summary>Open the card of a hall that stands.</summary>
        Hall,
        /// <summary>Open a landmark's page.</summary>
        Landmark,
    }

    /// <summary>The page, and where each of its choices leads.</summary>
    public sealed class Page
    {
        public NarrativeEncounterData Story;
        public Dictionary<EncounterChoice, (Goal goal, string id)> Goals = new();
    }

    private static readonly string[] _halls = { "arcane_library", "training_grounds" };

    /// <summary>The page is owed: the first timeline, an expedition behind it, and not shown before. A guild
    /// that skipped the tutorial knows the way.</summary>
    public static bool Due(GuildSaveData save)
        => save?.Cycle != null && save.Ledger?.Campus?.WelcomeSeen == false
           && save.Cycle.CycleNumber <= 1 && save.TotalRuns > 0
           && !FirstLunation.Skipped(save) && !Interval.DoorShut(save.Cycle);

    public static Page Build(GuildSaveData save)
    {
        var page = new Page
        {
            Story = new NarrativeEncounterData
            {
                Id = "campus_welcome",
                Title = "The Campus Is Yours",
                Body = "What you build here stays when a timeline ends. Expeditions bring home the gold and building materials for it.\n\n"
                       + CampusFunds.Line(save) + " These are good first goals, and none of them has to come before your next expedition.",
            },
        };
        foreach (string id in _halls)
        {
            AddHall(page, save, id);
        }
        var refectory = CampusLandmarkRegistry.Get(RefectoryId);
        if (!save.HasFlag(refectory.RestoredFlag))
        {
            Add(page, $"Restore {Lower(refectory.DisplayName)}, so that every party sets out with a meal that heals it after a won fight. {RefectoryStep(save)}",
                Goal.Landmark, RefectoryId);
        }
        Add(page, "See everything you can build.", Goal.Build, "");
        Add(page, "Not now. The Build button in your city is always there.", Goal.Nothing, "");
        return page;
    }

    /// <summary>The hall to look for in the build list, or null when the page named none. The Build button
    /// says by itself to click open ground.</summary>
    public static string BuildHint(string buildingId)
        => BuildingDatabase.GetTemplate(buildingId) is { } hall ? $"Then choose {hall.Name} from the list." : null;

    // The last step takes 15 gold, or what there is: an empty purse never stops it (NarrativeOutcome).
    private static string RefectoryStep(GuildSaveData save)
        => !save.HasFlag("campus_refectory_b1") ? "Clearing the hall is free. Then find the kitchen ledger on an expedition."
         : !save.HasFlag(IntervalStore.KitchenOrderFlag) ? "Next, find the kitchen ledger on an expedition."
         : "You have the kitchen ledger. Delivering its order takes up to 15 gold, and works with less.";

    private static void AddHall(Page page, GuildSaveData save, string id)
    {
        var hall = BuildingDatabase.GetTemplate(id);
        if (hall == null)
        {
            return;
        }
        if (CampusBuildings.BuiltTier(save, id) == 0)
        {
            var tier = hall.Tiers.Find(t => t.Tier == 1);
            string missing = CampusConstruction.CannotBuildReason(save, id);
            Add(page, $"Raise the {hall.Name}: {tier.GoldCost} gold and {tier.EffectiveMaterialsCost} materials. {tier.Description}"
                      + (missing == null ? "" : $" Not yet: {missing}"), Goal.Build, id);
            return;
        }
        // It stands, so its next step is the useful one.
        var next = CampusProjects.NextFor(save, id);
        if (next != null)
        {
            Add(page, $"Go to the {hall.Name}. Its next project is {next.Name}: {next.RewardSummary} Pin it, and expeditions look for what it needs.",
                Goal.Hall, id);
        }
    }

    private static void Add(Page page, string label, Goal goal, string id)
    {
        var choice = new EncounterChoice { Label = label };
        page.Story.Choices.Add(choice);
        page.Goals[choice] = (goal, id);
    }

    private static string Lower(string name) => name.StartsWith("The ") ? "the " + name[4..] : name;
}
