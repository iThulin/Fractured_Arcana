using System.Collections.Generic;
using Godot;

// ============================================================
// FactionStanding.cs
//
// Purpose:        The one reader and writer of the guild's standing with a
//                 faction (GuildSaveData.FactionReputation). Story choices
//                 change it by 5 to 15, and only for the five primary
//                 factions, which hold the realms. A clause at a table
//                 changes it by 1 or 2. Both land on one scale per faction:
//                 a primary faction counts in points and opens a table one
//                 step better at every threshold; a free faction (a town
//                 guard, a guild) counts in steps.
// Layer:          System
// Collaborators:  NegotiationManager.cs (opening goodwill), ExpeditionManager
//                 and NarrativeOutcome.cs (credit), FactionDefinition.cs
// ============================================================

public static class FactionStanding
{
    /// <summary>Points with a primary faction at which its tables open one step better, and
    /// two steps better. The same distance below zero opens them worse.</summary>
    public const int FirstStepAt = 10;
    public const int SecondStepAt = 25;

    /// <summary>What one step of a table clause is worth in points with a primary faction.</summary>
    public const int PointsPerClauseStep = 5;

    private static bool IsPrimary(string factionId) => FactionRegistry.Get(factionId) != null;

    /// <summary>The faction's name for the player, from the registry or its id in words.</summary>
    public static string NameOf(string factionId)
    {
        if (string.IsNullOrEmpty(factionId))
        {
            return "their people";
        }
        return IsPrimary(factionId) ? FactionRegistry.NameOf(factionId) : factionId.Replace('_', ' ').Capitalize();
    }

    /// <summary>Standing as the table's -2 to +2 step.</summary>
    public static int Step(GuildSaveData save, string factionId)
    {
        if (save?.FactionReputation == null || string.IsNullOrEmpty(factionId)
            || !save.FactionReputation.TryGetValue(factionId, out int standing))
        {
            return 0;
        }
        if (!IsPrimary(factionId))
        {
            return Mathf.Clamp(standing, -2, 2);
        }
        int size = Mathf.Abs(standing);
        int step = size >= SecondStepAt ? 2 : size >= FirstStepAt ? 1 : 0;
        return standing < 0 ? -step : step;
    }

    /// <summary>Add points directly, as a story choice does.</summary>
    public static void Add(GuildSaveData save, string factionId, int amount)
    {
        if (save?.FactionReputation == null || string.IsNullOrEmpty(factionId) || amount == 0)
        {
            return;
        }
        save.FactionReputation.TryGetValue(factionId, out int current);
        save.FactionReputation[factionId] = current + amount;
        SaveManager.MarkDirty();
    }

    /// <summary>Add what a signed clause is worth: its steps, in this faction's own scale.</summary>
    public static void AddClauseSteps(GuildSaveData save, string factionId, int steps)
        => Add(save, factionId, IsPrimary(factionId) ? steps * PointsPerClauseStep : steps);

    /// <summary>Pay every faction the signed deal named.</summary>
    public static void PayDeal(GuildSaveData save, Dictionary<string, int> stepsByFaction)
    {
        foreach (var kvp in stepsByFaction)
        {
            AddClauseSteps(save, kvp.Key, kvp.Value);
        }
    }
}
