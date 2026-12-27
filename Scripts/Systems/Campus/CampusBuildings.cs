// ============================================================
// CampusBuildings.cs
//
// Purpose:        The one place that finds a campus building in the save
//                 and says what tier it is. There were about a dozen
//                 copies, and a rule added to one (an overrun building
//                 stops working) had to be added to each (audit
//                 CAMPUS-43).
//
//                 Two questions, and they are not the same one:
//                   WorkingTier  what the building DOES. 0 while it is
//                                unbuilt, unsited or overrun. Anything
//                                that reads a building's effect uses it.
//                   BuiltTier    what the guild OWNS, working or not:
//                                build costs, damage, and the few rules
//                                that say why they ignore blight.
// Layer:          Systems (static)
// Collaborators:  GuildSaveData.Buildings, BuildingSaveData.IsFunctional,
//                 CampusBlight.cs (what overruns one)
// ============================================================

/// <summary>Finds campus buildings and their tiers (see the file header).</summary>
public static class CampusBuildings
{
    /// <summary>The save's record of a building, or null.</summary>
    public static BuildingSaveData Find(GuildSaveData save, string buildingId)
        => save?.Ledger?.Buildings?.Find(b => b != null && b.Id == buildingId);

    /// <summary>The building's tier while it works: 0 when unbuilt, unsited or overrun.</summary>
    public static int WorkingTier(GuildSaveData save, string buildingId)
        => Find(save, buildingId) is { IsFunctional: true } b ? b.Tier : 0;

    /// <summary>The tier the guild has paid for, working or not. 0 when unbuilt.</summary>
    public static int BuiltTier(GuildSaveData save, string buildingId)
        => Find(save, buildingId)?.Tier ?? 0;
}
