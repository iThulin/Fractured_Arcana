using Godot;
using System.Collections.Generic;

// ============================================================
// SortieResume.cs
//
// Purpose:        The outing a closed game left open, seen from outside
//                 the field map: finding it, sending a load back into
//                 it, and holding a finished fight's result until the
//                 field map pays it out. Freezing and thawing the run
//                 itself is ExpeditionManager's (its Sortie part).
// Layer:          System
// Collaborators:  CycleState (PlayingPartyId), SortieState,
//                 StrategicView (routes back on load), EncounterRouter
//                 (records and gets back the result),
//                 CardRewardScreen (settles the card)
// See:            docs/save_and_session_v1.md
// ============================================================

public static class SortieResume
{
    public const string FieldScenePath = "res://Scenes/Overworld/ExpeditionScene.tscn";
    private const string CardRewardScenePath = "res://Scenes/UI/CardRewardScreen.tscn";

    /// <summary>The party whose outing the player is in, or null.</summary>
    public static FieldParty PlayingParty(CycleState cycle)
    {
        if (cycle?.FieldParties == null || string.IsNullOrEmpty(cycle.PlayingPartyId))
        {
            return null;
        }
        FieldParty party = cycle.FieldParties.Find(p => p != null && p.Id == cycle.PlayingPartyId);
        return party?.Sortie != null && party.Sortie.IsLive() ? party : null;
    }

    /// <summary>Set up the way back into an open outing. Returns the scene to go to, or null when the
    /// strategic map is where this save stands.</summary>
    public static string Route(CycleState cycle)
    {
        FieldParty party = PlayingParty(cycle);
        if (party == null)
        {
            return null;
        }
        SortieState slot = party.Sortie;
        PlayerSession.ExpeditionStagingCol = slot.StagingX;
        PlayerSession.ExpeditionStagingRow = slot.StagingY;
        PlayerSession.ExpeditionWindowRadius = slot.WindowRadius;
        PlayerSession.ExpeditionRunKind = ExpeditionRunKind.Field;
        PlayerSession.ExpeditionFieldPartyId = party.Id;
        PlayerSession.ExpeditionTableSwitch = false;
        PlayerSession.AudienceEncounterId = "";
        PlayerSession.AudienceKingdomId = "";
        PlayerSession.StartInCityOnOpen = false;
        PlayerSession.IsOnExpedition = true;

        if (slot.Return.Present && slot.Return.CardOwed && EncounterRouter.Instance != null)
        {
            // The reward screen reads its line from the router and goes on to the field map.
            Restore(EncounterRouter.Instance, slot);
            return CardRewardScenePath;
        }
        return FieldScenePath;
    }

    /// <summary>Write a finished expedition fight into the save. Does nothing for a fight that returns
    /// anywhere else.</summary>
    public static void Record(EncounterRouter router, bool withdrew, bool cardOwed)
    {
        FieldParty party = string.IsNullOrEmpty(router.ReturnSceneOverride)
            ? PlayingParty(SaveManager.ActiveSave?.Cycle) : null;
        if (party == null)
        {
            return;
        }
        SortieState slot = party.Sortie;
        slot.Return = new SortieReturn
        {
            Present = true,
            Won = router.CombatWon,
            Withdrew = withdrew,
            CardOwed = cardOwed,
            Gold = router.GoldReward,
            Splinters = router.SplinterReward,
            Materials = router.MaterialReward,
            DamageTaken = router.DamageTaken,
            Tier = (int)router.CurrentTier,
            HexX = router.SavedCombatHexCoord.X,
            HexY = router.SavedCombatHexCoord.Y,
            PatrolAmbush = router.SavedCombatWasPatrolAmbush,
            PatrolArchmageId = router.SavedCombatPatrolArchmageId,
            ArchmageId = router.SavedCombatArchmageId,
            ResolutionArchmageId = router.SavedResolutionArchmageId,
            GuardianKey = router.SavedCombatGuardianKey,
            GuardApproach = router.GuardApproach,
            FamilyKills = new Dictionary<string, int>(router.SavedCombatFamilyKills),
        };
        // The fight is over, and what it did to the wizard goes with it.
        slot.Detail.PendingKind = "";
        slot.Detail.WizardHP = PlayerSession.WizardExpeditionHP;
        slot.Detail.WizardMaxHP = PlayerSession.WizardExpeditionMaxHP;
        slot.Detail.WeatherAttunement = SchoolSeats.FreezeWeatherCarry();
        SaveManager.MarkDirty();
    }

    /// <summary>Hand a recorded result back to the router, with the run's numbers, so the field map's own
    /// return path pays it out. The party's tile is the caller's to set: it needs the window.</summary>
    public static void Restore(EncounterRouter router, SortieState slot)
    {
        SortieReturn r = slot.Return;
        router.ReturnSceneOverride = "";
        router.CombatWon = r.Won;
        router.LastOutcome = r.Withdrew ? new CombatOutcome { Result = CombatResult.Withdrawn } : null;
        router.GoldReward = r.Gold;
        router.SplinterReward = r.Splinters;
        router.MaterialReward = r.Materials;
        router.DamageTaken = r.DamageTaken;
        router.SetCurrentTier((EncounterTier)r.Tier);
        router.SavedCombatHexCoord = new Vector2I(r.HexX, r.HexY);
        router.SavedCombatWasPatrolAmbush = r.PatrolAmbush;
        router.SavedCombatPatrolArchmageId = r.PatrolArchmageId;
        router.SavedCombatArchmageId = r.ArchmageId;
        router.SavedResolutionArchmageId = r.ResolutionArchmageId;
        router.SavedCombatGuardianKey = r.GuardianKey;
        router.GuardApproach = r.GuardApproach;
        router.SavedCombatFamilyKills = new Dictionary<string, int>(r.FamilyKills);
        router.SavedStepsRemaining = slot.StepsRemaining;
        router.SavedCurrentHP = slot.CurrentHP;
        router.SavedGoldEarned = slot.GoldEarned;
        router.SavedSplinterEarned = slot.SplinterEarned;
        router.SavedMaterialEarned = slot.MaterialEarned;
        router.SavedSuppliesEarned = slot.SuppliesEarned;
        router.SavedEncountersWon = slot.EncountersWon;
    }

    /// <summary>The card was taken or skipped: a load from here goes straight to the field map.</summary>
    public static void CardSettled(GuildSaveData save)
    {
        FieldParty party = PlayingParty(save?.Cycle);
        if (party != null && party.Sortie.Return.CardOwed)
        {
            party.Sortie.Return.CardOwed = false;
            SaveManager.MarkDirty();
        }
    }
}
