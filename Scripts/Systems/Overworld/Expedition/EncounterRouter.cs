using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// EncounterRouter.cs
//
// Purpose:        Orchestrates overworld ↔ combat scene swaps.
//                 Saves overworld state (HP, gold, party coord,
//                 RNG seed) before switching to combat; restores
//                 it after. Full scene swap rather than additive
//                 loading to avoid camera/viewport conflicts.
// Layer:          System
// Collaborators:  EncounterContext.cs (data carrier),
//                 OverworldRunManager.cs (state source),
//                 CombatManager.cs (combat-side consumer),
//                 NegotiationManager.cs (alternate target),
//                 NarrativeEncounterPanel.cs (alternate target)
// See:            README §3, Architecture (scene swap pattern)
// ============================================================

/// <summary>Process-wide router for transitions between overworld, combat, narrative, and negotiation scenes. Owns the saved overworld state across scene swaps and exposes a deterministic seed so the map regenerates identically on return.</summary>
public partial class EncounterRouter : Node
{
    [Export] public string CombatScenePath = "res://Scenes/Combat/Battlefield.tscn";
    [Export] public string OverworldScenePath = "res://Scenes/Overworld/ExpeditionScene.tscn";

    /// <summary>Step 9 (campus → combat round trip): when non-empty, combat
    /// returns to this scene instead of OverworldScenePath. Set by campus-side
    /// launchers before the scene swap; consumed (and cleared) by the return
    /// host when it processes HasPendingReturn. CardRewardScreen also routes
    /// through <see cref="ReturnScenePath"/> so drafting doesn't strand the
    /// player on the expedition map after a campus-launched fight.</summary>
    public string ReturnSceneOverride = "";

    /// <summary>The scene combat actually returns to: the override when set,
    /// else the overworld.</summary>
    public string ReturnScenePath =>
        string.IsNullOrEmpty(ReturnSceneOverride) ? OverworldScenePath : ReturnSceneOverride;

    public static EncounterRouter Instance { get; private set; }

    public bool HasPendingReturn { get; set; } = false;

    /// <summary>Set by CombatManager's spawn gate: the player's wizard is on the board in
    /// the fight now running. Read once when the fight ends (TimelineAnchors).</summary>
    public bool WizardFieldedThisFight = false;
    public bool CombatWon { get; set; }
    public int GoldReward { get; set; }
    public int DamageTaken { get; set; }
    public int SplinterReward { get; set; }
    /// <summary>Build materials salvaged from a won fight (2026-09-29): the
    /// first in-play materials faucet. Paid by every site that pays
    /// GoldReward.</summary>
    public int MaterialReward { get; set; }
    public int SavedSplinterEarned { get; set; }
    public int SavedMaterialEarned { get; set; }
    public int SavedSuppliesEarned { get; set; }
    private EncounterTier _currentTier = EncounterTier.Battle;

    public int SavedStepsRemaining;
    public int SavedCurrentHP;
    public int SavedGoldEarned;
    public int SavedEncountersWon;
    public Vector2I SavedPartyCoord;
    public Vector2I SavedCombatHexCoord;

    /// <summary>Weather over the combat tile at launch (Mobile Fortress W3).
    /// The battlefield injects a matching weather_turns hazard from this. Set by
    /// ExpeditionManager.CommitCombat; cleared on combat finish so a later
    /// non-overworld fight (debug, city gate) never inherits stale weather.</summary>
    public WeatherType SavedWeather = WeatherType.Clear;

    /// <summary>True when the pending combat was a patrol ambush (C4 deed).</summary>
    public bool SavedCombatWasPatrolAmbush = false;

    /// <summary>True when the ambush caught the castle MID-STRIDE (Mobile Fortress
    /// §3.4). The F6 "Defend the Castle" combat reads this to add +1 round to the
    /// wizard's teleport delay (the castle was unbraced). Inert until F6 ships.</summary>
    public bool SavedStrideAmbush = false;

    /// <summary>Owner archmage of the ambushing patrol ("wilds" for the
    /// generic pursuer).</summary>
    public string SavedCombatPatrolArchmageId = "";

    /// <summary>Non-empty when the pending combat is a fragment guardian (the
    /// fragment key). On a win, ExpeditionManager sets &lt;key&gt;_trial_passed.</summary>
    public string SavedCombatGuardianKey = "";

    /// <summary>H1 (shardfall_v1, S2): the next fight's gold is multiplied by this. Set by the
    /// expedition for a fight in a seeped province, and put back to 1 when the gold is rolled.</summary>
    public float SavedGoldMult = 1f;

    /// <summary>Owner archmage of a POI combat whose composition was drawn from
    /// that archmage's own pool ("" for region-pool fights). On a win,
    /// ExpeditionManager advances the archmage's dossier (DossierService).
    /// Patrol ambushes carry attribution via SavedCombatPatrolArchmageId
    /// instead. Reset by CommitCombat; set AFTER it (the patrol pattern).</summary>
    public string SavedCombatArchmageId = "";

    /// <summary>Non-empty when the pending combat is an archmage RESOLUTION
    /// boss fight (the Overthrow verb, Step 9). On a win, the return host sets
    /// the archmage's disposition to Overthrown. Reset alongside the other
    /// attribution fields; set by the launcher just before the scene swap.</summary>
    public string SavedResolutionArchmageId = "";

    /// <summary>Marginalia (marginalia_spec_v1 R2): the won fight's kill tally by
    /// enemy FactionId. Written by CombatManager at VICTORY only (cleared at
    /// defeat), consumed-and-cleared by ExpeditionManager.EmitCombatDeed, which
    /// commits it to EternalLedger.DeedCounts as marginalia_kill_&lt;family&gt;.</summary>
    public System.Collections.Generic.Dictionary<string, int> SavedCombatFamilyKills = new();

    // ── Seed for deterministic map regeneration after combat ────────────
    public int SavedRunSeed;
    public bool HasSavedSeed = false;

    public System.Collections.Generic.Dictionary<Vector2I, OverworldHex.FogState> SavedFogStates = new();
    public System.Collections.Generic.Dictionary<Vector2I, bool> SavedPOIConsumed = new();

    // Patrol positions saved before entering combat; restored on return.
    public System.Collections.Generic.List<Vector2I> SavedPatrolPositions = new();
    public List<int> SavedPatrolCooldowns = new();
    public string SavedPatrolArchmageId = "";

    // ── Scripted fights (C4, docs/prologue_script_v1.md section 7) ────────
    // Set by PrologueDirector.Launch; read by CombatManager.Scripted.cs and by the hall.
    /// <summary>DefinitionId of every enemy that died in the last fight, in order. Cleared
    /// at combat start (CombatManager.InitObjectiveState).</summary>
    public List<string> FallenEnemyUnitIds = new();
    /// <summary>When set, the fight is won the moment the enemy with this DefinitionId
    /// falls (hook d): a practical ends when the apparatus breaks.</summary>
    public string EndOnUnitFall = "";
    /// <summary>A scripted fight: no gold, splinters, materials or card draft, and either
    /// outcome returns to <see cref="ReturnScenePath"/> (P-1, noDefeat).</summary>
    public bool SuppressRewards = false;
    /// <summary>The scripted fight's id, for the host that consumes the return.</summary>
    public string ScriptedFightId = "";
    /// <summary>The transition card's title on a scripted fight's way back.</summary>
    public string ScriptedReturnTitle = "";
    /// <summary>The candidate yielded a checklist fight from the pause menu (PauseMenu, ruled
    /// 2026-10-27). Those fights have no round cap, so a yield is how a stuck attempt ends,
    /// and the director reads it as the bell, not the floor. Cleared at every scripted launch
    /// and with the scripted session.</summary>
    public bool ScriptedFightYielded = false;
    /// <summary>The wizard's health when the last fight ended, or -1 when the wizard was
    /// not on the field. The duel's clean verdict reads it.</summary>
    public int LastWizardHealth = -1;
    public int LastWizardMaxHealth = -1;
    /// <summary>E4 (2026-10-26): a declaration exam's apparatus fitted to the wizard
    /// (DisciplineExam, ExamScaling), applied at spawn by CombatManager.Exam.cs. Null for every
    /// other fight: PrologueDirector sets it at every scripted launch and clears it with the
    /// scripted session.</summary>
    public ExamScaling ExamFitting;

    /// <summary>C1: how the last fight ended (CombatOutcome.cs). Written by CombatManager just
    /// before CombatCompleted, null for a fight that ended some other way (the pause menu's
    /// forfeit, a debug fight). Transient, never saved. CombatWon still means a victory.</summary>
    public CombatOutcome LastOutcome;

    /// <summary>C2b: how the party chose to take a guard held by an archmage's own soldiers
    /// (ExpeditionManager.GuardApproaches.cs): "force_realm", "slip", or empty for every other
    /// fight. Cleared by CommitCombat and set by the scout report after it.</summary>
    public string GuardApproach = "";

    public override void _Ready()
    {
        Instance = this;
        // This node persists across scene changes
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>Drop everything one guild's fights left here (SessionReset). The router outlives scenes, so
    /// the next guild loaded would otherwise be handed the last one's return.</summary>
    public void Forget()
    {
        ClearReturn();
        ReturnSceneOverride = "";
        CombatWon = false;
        LastOutcome = null;
        SavedPatrolPositions.Clear();
        SavedPatrolCooldowns.Clear();
        SavedPatrolArchmageId = "";
        SavedWeather = WeatherType.Clear;
        SavedStrideAmbush = false;
        SavedGoldMult = 1f;
        HasSavedSeed = false;
        SuppressRewards = false;
        ScriptedFightId = "";
        ScriptedReturnTitle = "";
        ScriptedFightYielded = false;
        EndOnUnitFall = "";
        ExamFitting = null;
        FallenEnemyUnitIds.Clear();
        LastWizardHealth = LastWizardMaxHealth = -1;
        WizardFieldedThisFight = false;
    }

    /// <summary>No return is waiting, and no archmage, guardian or patrol is attributed to one.</summary>
    private void ClearReturn()
    {
        HasPendingReturn = false;
        SavedCombatWasPatrolAmbush = false;
        SavedCombatPatrolArchmageId = "";
        SavedCombatGuardianKey = "";
        SavedCombatArchmageId = "";
        SavedResolutionArchmageId = "";
        SavedCombatFamilyKills.Clear();
        GuardApproach = "";
    }

    /// <summary>
    /// Called by GameRunner (via signal) when combat ends.
    /// Stores the result and swaps back to the overworld.
    /// </summary>
    public void OnCombatFinished(bool playerWon)
    {
        if (PrologueDirector.SunderingRehearsal)
        {
            // Rehearse the Sundering (J7): whatever the outcome, nothing is kept and no host reads a return.
            PrologueDirector.EndSunderingRehearsal(GetTree());
            return;
        }
        if (HasPendingReturn)
        {
            // The fight has already ended and its way back is on a timer. The pause menu's forfeit
            // in that moment would turn a win into a loss, or end the fight twice.
            GD.Print("EncounterRouter: The fight has already ended. A second result is ignored.");
            return;
        }
        EncounterContextCarrier.Clear();
        CombatWon = playerWon;
        bool wizardFielded = WizardFieldedThisFight;
        // C1: a withdrawal comes back as a fight not won, and it spends no Anchor.
        bool withdrew = !playerWon && LastOutcome != null && LastOutcome.Result == CombatResult.Withdrawn;
        WizardFieldedThisFight = false;
        // C1: on_combat_end, won or lost, for every fight that comes back through the router
        // (the expedition's, the campus's and the strategic map's alike). Debug fights never
        // reach here, and the scheduler is silent through the prologue's.
        ChronicleScheduler.RaiseCombatEnd(playerWon, AttributedArchmageId());
        SavedWeather = WeatherType.Clear; // W3: don't leak weather into the next fight
        SavedStrideAmbush = false;        // §3.4: clear the stride-ambush flag too
        GoldReward = Mathf.RoundToInt(CalculateGoldRewardForTier(_currentTier) * SavedGoldMult);
        if (playerWon && LastOutcome != null)
            GoldReward += LastOutcome.CargoGold;
        SavedGoldMult = 1f;   // H1: one fight's worth
        SplinterReward = SplinterDropTable.Combat(_currentTier);
        MaterialReward = CalculateMaterialRewardForTier(_currentTier);
        HasPendingReturn = true;
        if (SuppressRewards)
        {
            // C4 (P-1): a scripted fight pays nothing.
            GoldReward = 0;
            SplinterReward = 0;
            MaterialReward = 0;
        }

        GD.Print($"EncounterRouter: Combat finished. Won: {playerWon}. " +
                $"Gold: {GoldReward}, Splinters: {SplinterReward}, Materials: {MaterialReward}.");

        // Every way out below writes the mid-run state (cast counts, etc.) and, on an expedition, the
        // result itself, once its rewards are final (SortieResume.Record).
        if (SuppressRewards)
        {
            SaveManager.SaveIfDirty();
            // C4: a scripted fight has no reward screen, and a loss is not a defeat
            // (noDefeat): either way it goes back to its host, which reads the outcome.
            string title = ScriptedReturnTitle ?? "";
            GetTree().CreateTimer(2.0f).Timeout += () =>
                SceneTransition.Go(GetTree(), ReturnScenePath, title);
            return;
        }

        if (playerWon && GuardApproach == ExpeditionManager.GuardApproachSlip)
        {
            // C2b: slipping past a guard pays nothing and drafts nothing.
            GoldReward = 0;
            SplinterReward = 0;
            MaterialReward = 0;
            SortieResume.Record(this, withdrew: false, cardOwed: false);
            SaveManager.SaveIfDirty();
            GetTree().CreateTimer(2.0f).Timeout += () =>
                SceneTransition.Go(GetTree(), ReturnScenePath, "Past the guard",
                    "You got past the guard. No rewards. No standing lost.");
            return;
        }

        if (playerWon)
        {
            // Adept ruling (2026-07-10): the generalist never drafts on the road.
            // Instead the splinter reward is DOUBLED (the Academy stipend) and
            // deck building happens back at the campus (upgrades now; a splinter
            // card-acquisition screen is the planned follow-on).
            if (Enum.TryParse<CardSchool>(SaveManager.ActiveSave?.SelectedSchool,
                    ignoreCase: true, out var schoolForReward)
                && schoolForReward == CardSchool.Adept)
            {
                SplinterReward *= 2;
                SortieResume.Record(this, withdrew: false, cardOwed: false);
                SaveManager.SaveIfDirty();
                GD.Print($"EncounterRouter: Adept stipend. No draft, splinters doubled to {SplinterReward}.");
                GetTree().CreateTimer(2.0f).Timeout += () =>
                    SceneTransition.Go(GetTree(), ReturnScenePath, "Victory",
                        $"You gain {GoldReward} gold and {SplinterReward} Arcane Splinters. Adepts get double splinters instead of a card.");
            }
            else
            {
                SortieResume.Record(this, withdrew: false, cardOwed: true);
                SaveManager.SaveIfDirty();
                // Show card reward screen. It routes to ReturnScenePath when done.
                SceneTransition.Go(GetTree(), "res://Scenes/UI/CardRewardScreen.tscn", "Victory",
                    $"You gain {GoldReward} gold and {SplinterReward} Arcane Splinters. Choose a card to add to your deck.");
            }
        }
        else
        {
            // Loss: skip reward. A fight lost with the wizard on the board spends an Anchor,
            // and with none left the timeline is unmade (TimelineAnchors). Exams and the
            // Convergence keep their own endings; scripted fights returned above.
            var lossSave = SaveManager.ActiveSave;
            string lossLine = withdrew
                ? "You withdrew from the fight. No rewards. No Anchor was spent."
                : "You lost the fight. No rewards.";
            bool unmade = false;
            if (!withdrew && wizardFielded && ExamFitting == null && lossSave?.Cycle?.Convergence?.InProgress != true
                && !Interval.Walking(lossSave?.Cycle))
            {
                unmade = TimelineAnchors.SpendOnDefeat(lossSave, out lossLine);
            }
            if (!unmade)
                SortieResume.Record(this, withdrew, cardOwed: false);
            SaveManager.SaveIfDirty();
            if (unmade)
            {
                // The end-of-timeline screen is the only way on, as after the Conjunction.
                HasPendingReturn = false;
                PlayerSession.CycleEndedByConjunction = true;
                PlayerSession.IsOnExpedition = false;      // the run died with its timeline
                PlayerSession.WizardExpeditionHP = -1;
                GetTree().CreateTimer(2.0f).Timeout += () =>
                    SceneTransition.Go(GetTree(), TimelineEndScreen.ScenePath, "Timeline Lost", lossLine);
                return;
            }
            GetTree().CreateTimer(2.0f).Timeout += () =>
                SceneTransition.Go(GetTree(), ReturnScenePath, withdrew ? "Withdrawn" : "Defeat", lossLine);
        }
    }

    /// <summary>
    /// Called by OverworldRunManager.CommitCombat when bypassing StartCombat
    /// with a pre-built EncounterDefinition from the scout panel.
    /// </summary>
    public void SetCurrentTier(EncounterTier tier) => _currentTier = tier;

    /// <summary>The archmage a fight is attributed to: the patrol's on an ambush, else the
    /// fight's own, else the audience's. Empty for none.</summary>
    private string AttributedArchmageId() =>
        SavedCombatWasPatrolAmbush ? SavedCombatPatrolArchmageId
        : !string.IsNullOrEmpty(SavedCombatArchmageId) ? SavedCombatArchmageId
        : SavedResolutionArchmageId;

    /// <summary>K2 (§5b): boss contexts roll death at 40%. The expedition
    /// return path reads the tier of the combat it's returning from.</summary>
    public EncounterTier CurrentTier => _currentTier;

    /// <summary>The gold a won fight of this tier pays, as a range. One table: the roll below
    /// and the field's site card (ExpeditionManager.SiteCard) both read it.</summary>
    public static (int Min, int Max) GoldRangeForTier(EncounterTier tier) => tier switch
    {
        EncounterTier.Skirmish => (8, 15),
        EncounterTier.Battle => (18, 30),
        EncounterTier.Siege => (40, 60),
        // Ambush sits between Skirmish and Battle.
        EncounterTier.Ambush => (15, 25),
        _ => (15, 25),
    };

    private int CalculateGoldRewardForTier(EncounterTier tier)
    {
        var (min, max) = GoldRangeForTier(tier);
        return (int)GD.RandRange(min, max);
    }

    /// <summary>Salvage from the field: arms, harness, timber, iron. Starting
    /// values (2026-09-29), about three quarters of the gold band, so a fight
    /// alone pays for a building a little slower than it pays for its gold.
    /// Held supply caches are the other faucet (SupplyCacheSystem).</summary>
    private int CalculateMaterialRewardForTier(EncounterTier tier) => tier switch
    {
        EncounterTier.Skirmish => (int)GD.RandRange(6, 11),
        EncounterTier.Battle => (int)GD.RandRange(14, 22),
        EncounterTier.Siege => (int)GD.RandRange(30, 45),
        EncounterTier.Ambush => (int)GD.RandRange(11, 19),
        _ => (int)GD.RandRange(11, 19),
    };

    public static HexGridManager.MapDensityPreset DensityForTier(EncounterTier tier) => tier switch
    {
        EncounterTier.Skirmish => HexGridManager.MapDensityPreset.Sparse,
        EncounterTier.Battle => HexGridManager.MapDensityPreset.Standard,
        EncounterTier.Siege => HexGridManager.MapDensityPreset.Dense,
        EncounterTier.Ambush => HexGridManager.MapDensityPreset.Standard,
        _ => HexGridManager.MapDensityPreset.Standard,
    };
}