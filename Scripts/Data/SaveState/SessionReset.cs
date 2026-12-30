// ============================================================
// SessionReset.cs
//
// Purpose:        One place that drops everything the process remembers
//                 about the guild in play. Return to Title keeps the
//                 process and its statics alive, so without this the
//                 next guild loaded or founded inherited the last one's
//                 unfinished fight, weather, spells, wizard health,
//                 expedition result and patrol positions.
//
//                 A new static that describes the guild or its current
//                 outing is cleared here. Player settings, debug
//                 switches and the hand-offs a menu sets just before
//                 founding (the slot, the scenario) are not.
// Layer:          System
// Collaborators:  SaveManager.cs (Load, NewGame, DeleteSlot call it),
//                 PlayerSession.cs, EncounterRouter.cs, ExpeditionManager
// See:            docs/save_and_session_v1.md
// ============================================================

public static class SessionReset
{
    public static void Run()
    {
        // The outing and its hand-offs.
        PlayerSession.ClearRunState();
        PlayerSession.IsOnExpedition = false;
        PlayerSession.WizardExpeditionHP = -1;
        PlayerSession.ScryingPortentSpentThisSortie = false;
        PlayerSession.AmbushWizardDelayReduction = 0;
        PlayerSession.ExpeditionStagingCol = -1;
        PlayerSession.ExpeditionStagingRow = -1;
        PlayerSession.ExpeditionWindowRadius = 0;
        PlayerSession.ExpeditionFieldPartyId = "";
        PlayerSession.ExpeditionTableSwitch = false;
        PlayerSession.AudienceEncounterId = "";
        PlayerSession.AudienceKingdomId = "";
        ExpeditionManager.ForgetSession();
        OverworldSpellEffects.Clear();
        WeatherSystem.Reset();
        VisionModifiers.Reset();
        CorruptionSpread.Reset();
        KingdomTickSimulation.Reset();

        // The fight or the table, and what came of it.
        SceneMoments.Forget();
        EncounterRouter.Instance?.Forget();
        EncounterContextCarrier.Clear();
        NegotiationContext.Clear();
        RunResultData.Clear();
        PlayerSession.ScriptedParty = null;
        ReliefDrill.Forget();
        SiegeBlightReport.Clear();
        ConvergenceState.LastFightParty = null;
        ConvergenceState.UsedThisFight.Clear();
        CombatManager.NextCombatIsCastleDefense = false;
        CastMasteryTracker.DropInterval();
        SchoolSeats.ClearWeatherCarry();

        // The debug deck stands in for whichever guild's deck is open.
        PlayerDeckSave.UseDebugDeck = false;
    }
}
