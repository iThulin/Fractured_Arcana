using Godot;

// ============================================================
// NarrativeOutcome.cs
//
// Purpose:        A narrative panel's choice, applied to the save away
//                 from an expedition: gold, the event marked done, flags
//                 and meta flags, an item, a companion, reputation, lore,
//                 a companion arc's step and the chronicle's sway, then a
//                 save. The city's panels and the hall seen again
//                 (HallStage) both apply their choices here, so the two
//                 can never drift. Moved out of StrategicView (S3,
//                 docs/sundering_long_second_founding_v1.md section 5).
//                 Spells, cards and map reveals are granted here too. HP and
//                 rations do not exist off an expedition: a city event turns
//                 them into gold first (ForCity). ResolutionKind and
//                 LaunchGuardian choices must not come here (the Council
//                 panel keeps its own, and FitsCity keeps guardians out).
// Layer:          Systems (static)
// Collaborators:  StrategicView.ApplyNarrativeOutcome, HallStage,
//                 CompanionArcTracker, ChronicleScheduler.ApplySway,
//                 SaveManager
// ============================================================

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

    /// <summary>Applies <paramref name="choice"/> of <paramref name="enc"/> to the active save and
    /// saves. Returns the companion arc's step when the choice moved one (the caller shows it), else
    /// null. <paramref name="kingdomId"/> is where a map reveal lands. Rewards the panel does not
    /// list itself are added to <paramref name="gained"/> for the caller to show.</summary>
    public static CompanionArcStatus Apply(NarrativeEncounterData enc, EncounterChoice choice,
        string kingdomId = "", System.Collections.Generic.List<string> gained = null)
    {
        var save = SaveManager.ActiveSave;
        if (choice == null || save == null)
            return null;

        if (choice.GoldDelta != 0)
            save.Gold = Mathf.Max(0, save.Gold + choice.GoldDelta);

        if (enc != null && !string.IsNullOrEmpty(enc.Id) && !choice.KeepsOpen
            && !save.CompletedEvents.Contains(enc.Id))
            save.CompletedEvents.Add(enc.Id);

        if (choice.SetFlags != null)
            foreach (var flag in choice.SetFlags)
                if (!string.IsNullOrEmpty(flag))
                    save.SetFlag(flag);

        if (choice.SetMetaFlags != null && save.Ledger != null)
            foreach (var flag in choice.SetMetaFlags)
                if (!string.IsNullOrEmpty(flag) && !save.Ledger.MetaNarrativeFlags.Contains(flag))
                    save.Ledger.MetaNarrativeFlags.Add(flag);

        if (!string.IsNullOrEmpty(choice.ItemReward))
        {
            var item = ItemDatabase.Get(choice.ItemReward);
            if (item != null)
                save.Armory.AddItem(item);
        }

        if (!string.IsNullOrEmpty(choice.CompanionUnlock))
            CompanionRoster.GrantFromEncounter(choice.CompanionUnlock);

        if (!string.IsNullOrEmpty(choice.ReputationFactionId) && choice.ReputationAmount != 0)
        {
            save.FactionReputation.TryGetValue(choice.ReputationFactionId, out int current);
            save.FactionReputation[choice.ReputationFactionId] = current + choice.ReputationAmount;
        }

        if (!string.IsNullOrEmpty(choice.LoreId) && !save.UnlockedLoreEntries.Contains(choice.LoreId))
            save.UnlockedLoreEntries.Add(choice.LoreId);

        if (!string.IsNullOrEmpty(choice.SpellReward) && save.Cycle?.Grimoire != null
            && SpellAcquisition.Learn(save.Cycle.Grimoire, choice.SpellReward))
        {
            gained?.Add($"You learn {OverworldSpellRegistry.Get(choice.SpellReward)?.Name ?? choice.SpellReward}.");
        }

        string card = "";
        if (!string.IsNullOrEmpty(choice.CardReward))
            card = CardAcquisition.Discover(save, choice.CardReward);
        else if (choice.CardCodex)
            card = CardAcquisition.Discover(save,
                CardAcquisition.RollUnknownInSchoolRare(save, save.Cycle?.SelectedSchool));
        if (!string.IsNullOrEmpty(card))
            gained?.Add($"{card} is added to your card library.");

        if (choice.RevealPois > 0)
        {
            int marked = ShadowTick.RevealPois(save.Cycle?.World, kingdomId, choice.RevealPois);
            gained?.Add(marked > 0
                ? $"{marked} site{(marked == 1 ? "" : "s")} marked on the map."
                : "You already know every site in this realm.");
        }

        var arc = CompanionArcTracker.TryCompleteByEncounter(enc?.Id, save);

        // C5: the choice's sway, after its other effects.
        ChronicleScheduler.ApplySway(choice);

        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        return arc;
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
