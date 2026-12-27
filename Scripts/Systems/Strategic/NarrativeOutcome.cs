using Godot;

// ============================================================
// NarrativeOutcome.cs
//
// Purpose:        A narrative panel's choice, applied to the save. Every
//                 panel in the game comes through here: the field's
//                 (ExpeditionManager), the campus's (CampusScreen), the
//                 city's (StrategicView) and the hall seen again
//                 (HallStage, FoundingStage). There were three copies and
//                 they had drifted (audit STORY-08).
//
//                 ApplyToGuild is what every host shares: the event marked
//                 done, flags and meta flags, an item, a companion,
//                 standing, lore, a spell, a card, a companion arc's step
//                 and the chronicle's sway. It returns what the guild got,
//                 and each host words it its own way.
//
//                 Gold, health, rations and map reveals belong to the host,
//                 because an expedition keeps its own until it is home.
//                 Apply is the host for everywhere else: gold from the
//                 guild's stores, reveals on the world map, then a save.
//                 Health and rations do not exist off an expedition: a city
//                 event turns them into gold first (ForCity). ResolutionKind
//                 and LaunchGuardian choices are the host's to catch before
//                 it calls either (FitsCity keeps guardians out of a city).
// Layer:          Systems (static)
// Collaborators:  ExpeditionManager.OnNarrativeCompleted,
//                 CampusScreen.OnCampusNarrativeCompleted,
//                 StrategicView.ApplyNarrativeOutcome, HallStage,
//                 FoundingStage, CompanionArcTracker, ChronicleScheduler.ApplySway,
//                 SaveManager
// ============================================================

/// <summary>What the guild got from a choice (NarrativeOutcome.ApplyToGuild), for the host to
/// word. Every name is one the player can read, and empty when there was none.</summary>
public sealed class NarrativeGains
{
    /// <summary>The companion arc's step, when the choice moved one.</summary>
    public CompanionArcStatus Arc;
    /// <summary>The spell learned, by id.</summary>
    public string SpellId = "";
    public string CardName = "";
    public string ItemName = "";
    public string CompanionName = "";
    public bool LoreFound;
}

/// <summary>Applies a narrative choice to the save (see the file header).</summary>
public static class NarrativeOutcome
{
    /// <summary>Gold for four rations, the wayside trader's price (ExpeditionManager's rest offers:
    /// 5 gold for 4 rations, 20 gold for 20 health). Health trades one for one.</summary>
    private const float GoldPerRation = 1.25f;

    /// <summary>True when a city can host the encounter: nothing in it starts a guardian fight,
    /// which needs a battlefield the city event has no way to launch.</summary>
    public static bool FitsCity(NarrativeEncounterData enc)
        => enc != null && (enc.Choices == null
            || !enc.Choices.Exists(c => c != null && !string.IsNullOrEmpty(c.LaunchGuardian)));

    /// <summary>The encounter as a city plays it: health and ration changes become gold at the
    /// wayside trader's prices, because there is no party on the road to carry them. Copies what
    /// it changes, so the cached pool is untouched and the panel shows the real cost.</summary>
    public static NarrativeEncounterData ForCity(NarrativeEncounterData enc)
    {
        if (enc?.Choices == null || !enc.Choices.Exists(c => c != null && (c.HPDelta != 0 || c.StepDelta != 0)))
        {
            return enc;
        }
        var choices = new System.Collections.Generic.List<EncounterChoice>(enc.Choices.Count);
        foreach (var c in enc.Choices)
        {
            if (c == null || (c.HPDelta == 0 && c.StepDelta == 0))
            {
                choices.Add(c);
                continue;
            }
            var copy = c.Clone();
            copy.GoldDelta += c.HPDelta + Mathf.RoundToInt(c.StepDelta * GoldPerRation);
            copy.HPDelta = 0;
            copy.StepDelta = 0;
            choices.Add(copy);
        }
        return new NarrativeEncounterData
        {
            Id = enc.Id,
            Title = enc.Title,
            Body = enc.Body,
            TerrainTags = enc.TerrainTags,
            RegionTags = enc.RegionTags,
            RequiredFlag = enc.RequiredFlag,
            ExcludedFlag = enc.ExcludedFlag,
            ArchmageId = enc.ArchmageId,
            Choices = choices,
        };
    }

    /// <summary>Everything a choice does to the guild itself, the same wherever it was made (see the
    /// file header for what stays with the host). Marks the save dirty and does not write it.</summary>
    public static NarrativeGains ApplyToGuild(NarrativeEncounterData enc, EncounterChoice choice)
    {
        var gains = new NarrativeGains();
        var save = SaveManager.ActiveSave;
        if (choice == null || save == null)
            return gains;

        if (enc != null && !string.IsNullOrEmpty(enc.Id) && !choice.KeepsOpen
            && !save.CompletedEvents.Contains(enc.Id))
            save.CompletedEvents.Add(enc.Id);

        if (choice.SetFlags != null)
            foreach (var flag in choice.SetFlags)
                if (!string.IsNullOrEmpty(flag))
                    save.SetFlag(flag);

        // Permanent story flags ride the ledger, so they survive the timeline's end.
        if (choice.SetMetaFlags != null && save.Ledger != null)
            foreach (var flag in choice.SetMetaFlags)
                if (!string.IsNullOrEmpty(flag) && !save.Ledger.MetaNarrativeFlags.Contains(flag))
                    save.Ledger.MetaNarrativeFlags.Add(flag);

        if (!string.IsNullOrEmpty(choice.ItemReward))
        {
            var item = ItemDatabase.Get(choice.ItemReward);
            if (item != null)
            {
                save.Armory.AddItem(item);
                gains.ItemName = item.Name;
            }
            else
            {
                GD.PrintErr($"[Encounter] ItemReward '{choice.ItemReward}' not in ItemDatabase.");
            }
        }

        if (!string.IsNullOrEmpty(choice.CompanionUnlock))
            gains.CompanionName = CompanionRoster.GrantFromEncounter(choice.CompanionUnlock) ?? "";

        FactionStanding.Add(save, choice.ReputationFactionId, choice.ReputationAmount);

        if (!string.IsNullOrEmpty(choice.LoreId) && !save.UnlockedLoreEntries.Contains(choice.LoreId))
        {
            save.UnlockedLoreEntries.Add(choice.LoreId);
            gains.LoreFound = true;
        }

        if (!string.IsNullOrEmpty(choice.SpellReward) && save.Cycle?.Grimoire != null
            && SpellAcquisition.Learn(save.Cycle.Grimoire, choice.SpellReward))
        {
            gains.SpellId = choice.SpellReward;
        }

        // A card found this way is known in every timeline: it goes on the ledger.
        if (!string.IsNullOrEmpty(choice.CardReward))
            gains.CardName = CardAcquisition.Discover(save, choice.CardReward);
        else if (choice.CardCodex)
            gains.CardName = CardAcquisition.Discover(save,
                CardAcquisition.RollUnknownInSchoolRare(save, save.Cycle?.SelectedSchool));

        gains.Arc = CompanionArcTracker.TryCompleteByEncounter(enc?.Id, save);

        // C5: the choice's sway, after its other effects.
        ChronicleScheduler.ApplySway(choice);

        SaveManager.MarkDirty();
        return gains;
    }

    /// <summary>Applies <paramref name="choice"/> of <paramref name="enc"/> away from an expedition,
    /// and saves. Returns the companion arc's step when the choice moved one (the caller shows it),
    /// else null. <paramref name="kingdomId"/> is where a map reveal lands. Rewards the panel does not
    /// list itself are added to <paramref name="gained"/> for the caller to show.</summary>
    public static CompanionArcStatus Apply(NarrativeEncounterData enc, EncounterChoice choice,
        string kingdomId = "", System.Collections.Generic.List<string> gained = null)
    {
        var save = SaveManager.ActiveSave;
        if (choice == null || save == null)
            return null;

        if (choice.GoldDelta != 0)
            save.Gold = Mathf.Max(0, save.Gold + choice.GoldDelta);

        var gains = ApplyToGuild(enc, choice);
        if (gains.SpellId != "")
            gained?.Add($"You learn {OverworldSpellRegistry.Get(gains.SpellId)?.Name ?? gains.SpellId}.");
        if (!string.IsNullOrEmpty(gains.CardName))
            gained?.Add($"{gains.CardName} is added to your card library.");

        if (choice.RevealPois > 0)
        {
            int marked = ShadowTick.RevealPois(save.Cycle?.World, kingdomId, choice.RevealPois);
            gained?.Add(marked > 0
                ? $"{marked} site{(marked == 1 ? "" : "s")} marked on the map."
                : "You already know every site in this realm.");
        }

        SaveManager.SaveIfDirty();
        return gains.Arc;
    }

    /// <summary>The line for a companion arc's step: complete, or how far it has come.</summary>
    public static string ArcLine(CompanionArcStatus arc)
    {
        if (arc == null)
            return "";
        return arc.IsComplete
            ? $"{arc.CompanionName}: \"{arc.ArcName}\" complete."
            : $"{arc.CompanionName}: \"{arc.ArcName}\" advances ({arc.CurrentStage}/{arc.TotalStages}).";
    }
}
