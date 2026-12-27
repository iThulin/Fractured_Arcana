using System.Collections.Generic;

// ============================================================
// CampusFightReturn.cs
//
// Purpose:        Settles a fight launched from the campus (a guardian trial
//                 or the overthrow of an archmage) when it comes back: the
//                 rewards, the trial flag or the archmage's fall with their
//                 relic, and the Marginalia tally. The campus overlay sits
//                 inside the strategic scene, so its fights return there; the
//                 standalone campus scene still takes its own. Both call this.
// Layer:          System (static)
// Collaborators:  CampusScreen.LaunchCampusCombat (the launch),
//                 StrategicView and CampusScreen (the callers),
//                 EncounterRouter, ArchmageRelics, MarginaliaService
// ============================================================

/// <summary>Consumes a campus-launched fight's return (see the file header).</summary>
public static class CampusFightReturn
{
    /// <summary>One toast for the caller to show.</summary>
    public readonly record struct Line(string Text, QuestToastKind Kind);

    /// <summary>Settle the fight and return what to say. Null when no campus fight is waiting
    /// on the router for <paramref name="scenePath"/>.</summary>
    public static List<Line> Consume(string scenePath)
    {
        var router = EncounterRouter.Instance;
        if (router == null || !router.HasPendingReturn || router.ReturnSceneOverride != scenePath)
        {
            return null;
        }
        string guardianKey = router.SavedCombatGuardianKey;
        string resolutionId = router.SavedResolutionArchmageId;
        if (string.IsNullOrEmpty(guardianKey) && string.IsNullOrEmpty(resolutionId))
        {
            return null;
        }

        bool won = router.CombatWon;
        router.HasPendingReturn = false;
        router.ReturnSceneOverride = "";
        router.SavedCombatGuardianKey = "";
        router.SavedResolutionArchmageId = "";

        var lines = new List<Line>();
        var save = SaveManager.ActiveSave;
        if (save == null)
        {
            return lines;
        }
        var before = QuestNotifier.Snapshot(save);

        if (won)
        {
            save.Gold += router.GoldReward;
            save.ArcaneSplinters += router.SplinterReward;
            save.BuildMaterials += router.MaterialReward;

            if (!string.IsNullOrEmpty(guardianKey) && save.Ledger != null
                && !save.Ledger.MetaNarrativeFlags.Contains($"{guardianKey}_trial_passed"))
            {
                save.Ledger.MetaNarrativeFlags.Add($"{guardianKey}_trial_passed");
                lines.Add(new Line("You beat the warden and passed the trial.", QuestToastKind.Progress));
            }

            if (!string.IsNullOrEmpty(resolutionId))
            {
                var campaign = save.Cycle?.Campaign;
                var def = ArchmageRegistry.Get(resolutionId);
                if (campaign != null)
                {
                    campaign.SetDisposition(resolutionId, ArchmageDisposition.Overthrown);
                    string region = campaign.GetRegionForArchmage(resolutionId);
                    foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageOverthrown, region, resolutionId))
                    {
                        lines.Add(new Line(qt.Text, qt.Kind));
                    }
                }
                lines.Add(new Line($"{def?.DisplayName ?? "The archmage"} is overthrown. Their shard answers you now.",
                                   QuestToastKind.Progress));
                string relic = ArchmageRelics.TryGrant(resolutionId, "torn from the fallen seat");
                if (relic != null)
                {
                    lines.Add(new Line(relic, QuestToastKind.Unlock));
                }
            }
            CommitFamilyKills(save, lines);
        }
        else
        {
            lines.Add(new Line("You lost the fight. You can try it again from the campus.", QuestToastKind.Progress));
        }

        // Won or lost, no tally stays armed on the scene-persistent router.
        router.SavedCombatFamilyKills = new Dictionary<string, int>();
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        foreach (var qt in QuestNotifier.NotifyNew(before, save))
        {
            lines.Add(new Line(qt.Text, qt.Kind));
        }
        return lines;
    }

    /// <summary>Marginalia: credit the won fight's family kills and clear the tally. A lost fight
    /// leaves an empty tally (CombatManager.DeclareDefeat), so this is safe to call on any
    /// return. Used for the campus's fights and for every fight launched from the map.</summary>
    public static void CommitFamilyKills(GuildSaveData save, List<Line> lines)
    {
        var router = EncounterRouter.Instance;
        if (save == null || router?.SavedCombatFamilyKills == null || router.SavedCombatFamilyKills.Count == 0)
        {
            return;
        }
        var tally = router.SavedCombatFamilyKills;
        router.SavedCombatFamilyKills = new Dictionary<string, int>();
        foreach (var adv in MarginaliaService.CommitKills(save, tally))
        {
            if (adv.CompletedNow)
            {
                string gained = string.IsNullOrEmpty(adv.CardName) ? "entry settled" : adv.CardName + " unlocked";
                lines?.Add(new Line($"Marginalia complete: {adv.FactionName}, {gained}.", QuestToastKind.Unlock));
            }
            else if (adv.Threshold > 0)
            {
                lines?.Add(new Line($"Marginalia: {adv.FactionName}, {adv.Kills}/{adv.Threshold} defeated.",
                                    QuestToastKind.Progress));
            }
        }
        SaveManager.MarkDirty();
    }
}
