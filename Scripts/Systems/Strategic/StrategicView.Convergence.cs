using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// StrategicView.Convergence.cs  (partial of StrategicView)
//
// Purpose:        The finale's director (C6), launch scope, stage 1:
//                 walk the Convergence step by step, raise
//                 on_convergence for each with its arguments, show the
//                 panel that comes back, launch the finale's fights
//                 and take their returns. Replaces the I1 placeholder
//                 flow (OpenAnchorhold, ConsumeConvergenceReturn).
// Layer:          UI + orchestration (strategic)
// Collaborators:  StrategicView.cs (_Ready, ShowConjunction's gate,
//                 ChronicleQuiet, ShowFloatedPanelNarrative,
//                 ResolveConvergence), ChronicleScheduler.cs (Raise,
//                 Line), ConvergenceState.cs (Step, Phase, Path),
//                 EncounterRouter.cs (the fight round trip),
//                 TimelineAnchors.cs (a lost finale fight)
// See:            docs/convergence_finale_v3_siege.md,
//                 docs/chronicle_finale_v1.md (How it plays, Appendix D)
//
// Built so far: every panel step, the path choice with the Restoration
// gate, the Fracture, the Reckoning (stage 2), and the Walls:
// three front fights on windows compiled from the player's campus, their
// results, and a Fracture whose reinforcements come only through lost
// fronts (docs/convergence_finale_v3_siege.md, stage 2, first increment),
// and the posting and the order of the fronts (second increment; the
// screen is StrategicView.ConvergencePosting.cs).
// The wizard's health carries from fight to fight (an Anchor spent
// restores it), and a wall can be withdrawn from (third increment).
// Pressure by order, a breach only when outnumbered on the line, and
// companions: damage carried, the downed out, a lost front's survivors
// falling back to the hall and the muster that chooses among them
// (fourth and fifth increments).
// The council, dissent, the seventh light, the fates and the minutes
// (StrategicView.ConvergenceCouncil.cs, spec stage 1).
// ============================================================

public partial class StrategicView
{
    private const string ConvergenceFile = "chronicle_finale";
    private const string ConvergenceHook = "on_convergence";
    private const string ConvergenceStageName = "ConvergenceStageUI";
    /// <summary>Just under the city narrative layer (45), which hosts the panels.</summary>
    private const int ConvergenceStageLayer = 44;
    /// <summary>The hall as the Sundering staged it: the party at the lectern end.</summary>
    private const string ConvergenceHallRecipe = "ceremony_hall_sundering";

    private const string FightFrontPrefix = ConvergenceState.FrontFightPrefix;
    private const string FightFracture = ConvergenceState.FractureFight;
    private const string FightThreshold = ConvergenceState.ThresholdFight;
    private const string FightReckoning = ConvergenceState.ReckoningFight;
    private const string FightReckoningSecond = ConvergenceState.ReckoningSecondFight;

    // CF3-13: the wall is fixed (R-F1). No year escalation is applied.
    private const float WallMult = 1.6f;
    private const float FractureMult = 2.0f;
    private const float ThresholdMult = 2.2f;
    private const float ReckoningMult = 2.4f;
    /// <summary>F-17: added to the Reckoning for each of Synthesis's three questions answered
    /// without what the question asks for.</summary>
    private const float MissedAnswerMult = 0.1f;
    /// <summary>S6, revised: a wall is a six-round hold. It ends sooner if the attackers break.</summary>
    private const int WallHoldRounds = 6;

    /// <summary>The finale in order. A panel step that returns nothing is skipped, and so is a
    /// fight step this build has no fight for.</summary>
    private static readonly string[] ConvergenceSteps =
    {
        "gathering", "council", "commit", "dissent", "nod",
        "ledger", "walls", "posting", FightFrontPrefix + "1", FightFrontPrefix + "2", FightFrontPrefix + "3", "muster",
        "fracture", "mirror", FightFracture, "fracture_won",
        "threshold", FightThreshold, "question_1", "question_2", "question_3",
        "reckoning", FightReckoning, "reckoning_mid", FightReckoningSecond, "reckoning_won",
        "aftermath", "anchor", "fates", "conferral", "minutes",
    };

    /// <summary>The seats the finale's lines are keyed on, by archmage id. The Astrologer's is
    /// his own and has no line.</summary>
    private static readonly string[] ConvergenceSeats =
    {
        "wenna", "aurel", "hess", "joren", "namer", "conductor", "engineer",
    };

    /// <summary>The three fronts, by the ids the chronicle's front lines are keyed on: the
    /// Long Stair (the gate), the Observatory Approach and the Provost's Door (two breaches).
    /// This is also the default order they are fought in.</summary>
    private static readonly string[] ConvergenceFronts = { "stair", "observatory", "door" };

    /// <summary>A Corrupted seat's column: the faction's advancing line unit, sent twice with
    /// the opening force, and its elite, sent with the last group. To move into
    /// Data/Encounters/convergence.json with the rest of the finale's rosters.</summary>
    private static readonly Dictionary<string, (string line, string elite)> ConvergenceColumns = new()
    {
        ["wenna"] = ("wenna_invigilator", "wenna_curriculum"),
        ["aurel"] = ("aurel_marginalia", "aurel_second_verse"),
        ["hess"] = ("hess_watching_pack", "hess_old_growth"),
        ["joren"] = ("joren_fires_argument", "joren_storms_argument"),
        ["namer"] = ("namer_first_layer", "namer_seventh_layer"),
        ["conductor"] = ("conductor_honored_dead", "conductor_final_service"),
        ["engineer"] = ("engineer_half_finished", "engineer_grand_turret"),
    };

    private static readonly string[] ConvergenceShardKeys =
    {
        Pinnacles.Athenaeum, Pinnacles.Oathhall, Pinnacles.Ossuary,
        Pinnacles.StilledHour, Pinnacles.PatternFoundry, Pinnacles.Hearth,
    };

    /// <summary>The finale owns the screen. ChronicleQuiet and ShowConjunction read it.</summary>
    private bool _convergenceActive;
    private bool _convergenceReturnWon;
    private bool _convergenceWizardFielded;
    private bool _convergenceWithdrew;
    private bool _convergenceWizardFell;
    /// <summary>The fight declared a result. False for a forfeit, which reports nothing.</summary>
    private bool _convergenceReturnDeclared;
    private CanvasLayer _convergenceStage;

    // ══════════════════════════════════════════════════════════════════════
    //  Entry points
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>The gate's button: begin the finale, or resume it at the step it was left on.</summary>
    private void ConvergenceEnter()
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv == null)
        {
            return;
        }
        GetNodeOrNull<CanvasLayer>(ConjunctionPanelName)?.QueueFree();
        if (conv.Phase < 1)
        {
            conv.Phase = 1;
            conv.Outcome = "";
            conv.Step = "";
            conv.FrontResults = new Dictionary<string, string>();
            conv.Postings = new Dictionary<string, List<string>>();
            conv.ArchmagePostings = new Dictionary<string, List<string>>();
            conv.PowersSpent = new Dictionary<string, int>();
            conv.ClearAttrition();
            SaveManager.MarkDirty();
        }
        // The siege's seed and order, also for a finale entered part-way (a debug jump, or a
        // save from before the walls existed).
        if (conv.SiegeSeed == 0)
        {
            conv.SiegeSeed = ((ulong)(uint)(SaveManager.ActiveSave.Cycle.Campaign?.CampaignSeed ?? 0) ^ 0x5EA1EDUL) | 1UL;
            SaveManager.MarkDirty();
        }
        if (conv.FrontOrder == null || conv.FrontOrder.Count != ConvergenceFronts.Length)
        {
            conv.FrontOrder = new List<string>(ConvergenceFronts);
            SaveManager.MarkDirty();
        }
        ConvergenceStage(true);
        ConvergenceRunIndex(ConvergenceIndexOf(conv.Step));
    }

    /// <summary>From _Ready, before anything renders: a finale fight came back. Keyed on the
    /// router's return override being this scene, as the I1 consumer was. The step goes on at
    /// the first deferred moment, once the scene's own setup has run.</summary>
    private void ConvergenceOnReturn(CycleState cycle)
    {
        if (cycle?.Convergence == null || !cycle.Convergence.InProgress
            || !EncounterRouter.TakeReturn(StrategicScenePath, out var router))
        {
            return;
        }
        _convergenceReturnWon = router.CombatWon;
        _convergenceReturnDeclared = router.LastOutcome != null;
        // -1 means the wizard was not on the field (EncounterRouter.LastWizardHealth).
        // The wizard leads every finale fight, so a lost one is lost with the wizard fielded,
        // a forfeit from the pause menu included (the router's own rule for any lost fight).
        _convergenceWizardFielded = true;
        CombatOutcome outcome = router.LastOutcome;   // null for a forfeit: the fight declared no result
        _convergenceWithdrew = !router.CombatWon && outcome != null
            && outcome.Result == CombatResult.Withdrawn;
        // The wizard fell: the fight ended with the wizard at nothing (0 while still in the
        // unit list, -1 once the fall took it off). Read only
        // beside a declared result, because the health is recorded with it: after a forfeit
        // it is stale, and a stale -1 once read as a fall and ended a timeline (2026-12-14).
        // A wizard who withdrew before the rest went down reports the health they left with
        // (RecordWizardEndHealth), so a party that fell behind them is not the wizard's fall.
        _convergenceWizardFell = !router.CombatWon && outcome != null && !_convergenceWithdrew
            && router.LastWizardHealth <= 0;
        // Attrition: what the wizard had left is what the next fight starts with. Recorded
        // only beside a declared result (a forfeit leaves it as it was before the fight). A
        // wizard who ended a fight down, in a fight that still counts, goes on at 1.
        if (outcome != null)
        {
            cycle.Convergence.WizardHealth = Math.Max(1, router.LastWizardHealth);
            if (router.LastWizardHealth > 0 && router.LastWizardMaxHealth > 0)
            {
                cycle.Convergence.WizardMaxHealth = router.LastWizardMaxHealth;
            }
            SaveManager.MarkDirty();
        }
        _convergenceActive = true;
        CallDeferred(nameof(ConvergenceAfterFight));
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The walk
    // ══════════════════════════════════════════════════════════════════════

    private static int ConvergenceIndexOf(string step)
    {
        int i = Array.IndexOf(ConvergenceSteps, step ?? "");
        return i < 0 ? 0 : i;
    }

    private static bool ConvergenceIsFight(string step) =>
        step != null && step.StartsWith("fight:", StringComparison.Ordinal);

    /// <summary>The second fight with Kassian is Synthesis's alone.</summary>
    private static bool ConvergenceHasFight(ConvergenceState conv, string step) =>
        step == FightFracture || step == FightThreshold || step == FightReckoning || ConvergenceFrontSlot(step) >= 0
        || (step == FightReckoningSecond && conv.Path == "Synthesis");

    /// <summary>Which of the three wall fights a step is (0 to 2), or -1.</summary>
    private static int ConvergenceFrontSlot(string step)
    {
        if (step == null || !step.StartsWith(FightFrontPrefix, StringComparison.Ordinal))
        {
            return -1;
        }
        return int.TryParse(step.Substring(FightFrontPrefix.Length), out int n) && n >= 1 && n <= ConvergenceFronts.Length
            ? n - 1
            : -1;
    }

    /// <summary>The front fought in <paramref name="slot"/>: the saved order's, or the default's.</summary>
    private static string ConvergenceFrontAt(ConvergenceState conv, int slot)
    {
        if (conv?.FrontOrder != null && slot < conv.FrontOrder.Count
            && Array.IndexOf(ConvergenceFronts, conv.FrontOrder[slot]) >= 0)
        {
            return conv.FrontOrder[slot];
        }
        return ConvergenceFronts[slot];
    }

    private static string ConvergenceFrontName(string front)
    {
        string name = ConvergenceLine("front_name", new Dictionary<string, string> { ["front"] = front });
        return name.Length > 0 ? name : "The front";
    }

    /// <summary>Show or launch the step at <paramref name="index"/>, skipping forward over
    /// steps with nothing to show. Past the last step the finale is won.</summary>
    private void ConvergenceRunIndex(int index)
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            return;
        }
        int i = index;
        while (i < ConvergenceSteps.Length)
        {
            string step = ConvergenceSteps[i];
            if (ConvergenceIsFight(step))
            {
                if (!ConvergenceHasFight(conv, step))
                {
                    i++;
                    continue;
                }
                int frontSlot = ConvergenceFrontSlot(step);
                if (frontSlot >= 0 && conv.FrontResults != null
                    && conv.FrontResults.ContainsKey(ConvergenceFrontAt(conv, frontSlot)))
                {
                    i++;   // decided already (a reload after its result): never fought twice
                    continue;
                }
                ConvergenceMark(conv, step);
                ConvergenceLaunch(step);
                return;
            }

            if (step == "posting")
            {
                // The director's own screen, not a panel (StrategicView.ConvergencePosting.cs).
                ConvergenceMark(conv, step);
                int afterPosting = i + 1;
                ConvergenceShowPosting(() => ConvergenceRunIndex(afterPosting));
                return;
            }

            if (step == "muster")
            {
                // Only when a lost front sent survivors back (StrategicView.ConvergencePosting.cs).
                if (conv.FallenBack == null || conv.FallenBack.Count == 0)
                {
                    i++;
                    continue;
                }
                ConvergenceMark(conv, step);
                int afterMuster = i + 1;
                ConvergenceShowMuster(() => ConvergenceRunIndex(afterMuster));
                return;
            }

            if (step == "commit")
            {
                // A reload at this step asks again, so an earlier answer must not linger.
                ConvergenceClearPathFlags(save);
                conv.Path = "";
                conv.Dissenters = null;
                conv.AnchorId = "";
            }
            var panel = step == "walls" ? ConvergenceWallsPanel()
                : step == "ledger" ? ConvergenceLedgerPanel(save)
                : ChronicleScheduler.Raise(ConvergenceHook, ConvergenceArgs(save, step, "none"));
            if (panel == null)
            {
                i++;
                continue;
            }
            ConvergenceMark(conv, step);
            if (step == "commit")
            {
                ConvergenceGateRestoration(save, panel);
                ConvergenceStateAnswerCosts(save, panel);
            }
            else if (step == "mirror" && ConvergencePowers.TurnedTraitor(save) is string turned)
            {
                panel.Body += $"\n\n{ArchmageRegistry.Get(turned)?.FullName ?? turned} no longer helps you. 2 of their units join the enemy in the next fight.";
            }
            else if (step == "question_1")
            {
                panel.Body += "\n\nThere are three questions. Some answers appear only if you learned something this timeline, or because of your school. Each question you answer without one of those makes the last fights harder.";
            }
            else if (step == "reckoning" && conv.Path == "Synthesis")
            {
                panel.Body += ConvergenceMissedAnswersLine(save);
            }
            else if (step == "reckoning_mid")
            {
                panel.Body += "\n\nYou must fight Kassian once more. Everyone keeps the health they have now.";
            }
            int next = i + 1;
            int same = i;
            ShowFloatedPanelNarrative(panel, () =>
            {
                if (step == "commit" && !ConvergenceReadPath())
                {
                    ConvergenceRunIndex(same);   // no answer was recorded: ask again
                    return;
                }
                if (step == "fates")
                {
                    ConvergenceApplyFates(save, conv);
                }
                ConvergenceRunIndex(next);
            });
            return;
        }
        ConvergenceFinish(true);
    }

    /// <summary>Record the step in progress before it shows or launches, so a reload resumes
    /// here.</summary>
    private static void ConvergenceMark(ConvergenceState conv, string step)
    {
        conv.Step = step;
        conv.Phase = ConvergencePhaseOf(step);
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
    }

    /// <summary>The v1 phase number (1 to 5) a step belongs to; PhaseResults is keyed on it.</summary>
    private static int ConvergencePhaseOf(string step)
    {
        int i = ConvergenceIndexOf(step);
        if (i < ConvergenceIndexOf("walls"))
        {
            return 1;
        }
        if (i < ConvergenceIndexOf("threshold"))
        {
            return 2;
        }
        if (i < ConvergenceIndexOf("reckoning"))
        {
            return 3;
        }
        if (i < ConvergenceIndexOf("aftermath"))
        {
            return 4;
        }
        return 5;
    }

    private static string ConvergenceLostPhase(string step)
    {
        switch (step)
        {
            case FightFracture:
                return "fracture";
            case FightThreshold:
                return "threshold";
            case FightReckoning:
            case FightReckoningSecond:
                return "reckoning";
        }
        return "none";
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The path
    // ══════════════════════════════════════════════════════════════════════

    private static int ConvergenceShardsHeld(GuildSaveData save)
    {
        int n = 0;
        foreach (string key in ConvergenceShardKeys)
        {
            if (Pinnacles.Has(save, key))
            {
                n++;
            }
        }
        return n;
    }

    private static void ConvergenceClearPathFlags(GuildSaveData save)
    {
        var flags = save?.Cycle?.WorldFlags;
        if (flags == null)
        {
            return;
        }
        bool changed = flags.Remove("convergence_path_restoration");
        changed |= flags.Remove("convergence_path_harness");
        changed |= flags.Remove("convergence_path_synthesis");
        for (int n = 1; n <= SynthesisQuestions; n++)
        {
            changed |= flags.Remove($"synthesis_kept_{n}");   // an earlier year's answers
        }
        if (changed)
        {
            SaveManager.MarkDirty();
        }
    }

    /// <summary>CF2-1: Restoration needs all six shards. Without them its answer is taken off
    /// the page and the reason is said in one plain line. The panel is the scheduler's display
    /// copy, so changing it here touches nothing cached.</summary>
    private static void ConvergenceGateRestoration(GuildSaveData save, NarrativeEncounterData panel)
    {
        int held = ConvergenceShardsHeld(save);
        if (held >= ConvergenceShardKeys.Length || panel?.Choices == null)
        {
            return;
        }
        panel.Choices.RemoveAll(c => c?.SetFlags != null && c.SetFlags.Contains("convergence_path_restoration"));
        panel.Body += $"\n\nRestoration needs all six shards. You hold {held}.";
    }

    /// <summary>Write Convergence.Path from the answer's flag. False when no answer is set.</summary>
    private static bool ConvergenceReadPath()
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            return false;
        }
        string path = "";
        if (save.Cycle.HasFlag("convergence_path_restoration")
            && ConvergenceShardsHeld(save) >= ConvergenceShardKeys.Length)
        {
            path = "Restoration";
        }
        else if (save.Cycle.HasFlag("convergence_path_harness"))
        {
            path = "Harness";   // the code id; Dominion is the display name
        }
        else if (save.Cycle.HasFlag("convergence_path_synthesis"))
        {
            path = "Synthesis";
        }
        if (path.Length == 0)
        {
            return false;
        }
        conv.Path = path;
        SaveManager.MarkDirty();
        GD.Print($"[Convergence] The answer is {path}.");
        return true;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The hook's arguments (chronicle_finale_v1, Appendix D)
    // ══════════════════════════════════════════════════════════════════════

    private static string ConvergenceDisposition(CampaignState campaign, string archmageId)
    {
        if (campaign == null || string.IsNullOrEmpty(archmageId))
        {
            return "none";
        }
        switch (campaign.GetDisposition(archmageId))
        {
            case ArchmageDisposition.Allied:
                return "allied";
            case ArchmageDisposition.Coerced:
                return "coerced";
            case ArchmageDisposition.Overthrown:
                return "overthrown";
            case ArchmageDisposition.Corrupted:
                return "corrupted";
        }
        return "none";
    }

    /// <summary>The school with the most mastery points, lower case; ties go in CardSchool
    /// order (F-10).</summary>
    private static string ConvergenceHighestSchool(GuildSaveData save)
    {
        string best = "";
        int bestPoints = -1;
        foreach (CardSchool school in Enum.GetValues(typeof(CardSchool)))
        {
            int points = 0;
            if (save?.Ledger?.SchoolMastery != null
                && save.Ledger.SchoolMastery.TryGetValue(school.ToString(), out var track) && track != null)
            {
                points = track.Points;
            }
            if (points > bestPoints)
            {
                bestPoints = points;
                best = school.ToString().ToLowerInvariant();
            }
        }
        return best;
    }

    private static Dictionary<string, string> ConvergenceArgs(GuildSaveData save, string step, string lostPhase)
    {
        var conv = save.Cycle.Convergence;
        var campaign = save.Cycle.Campaign;
        string traitor = save.Ledger?.CoConspiratorId ?? "";
        string traitorDisp = ConvergenceDisposition(campaign, traitor);
        string councilVotes = ConvergenceCouncilVotes(save, out string councilSplit);
        List<string> dissenters = ConvergenceDissenters(save, conv);
        string anchor = ConvergenceAnchorAt(save, conv, step);

        var args = new Dictionary<string, string>
        {
            ["step"] = step,
            ["path"] = string.IsNullOrEmpty(conv.Path) ? "none" : conv.Path.ToLowerInvariant(),
            ["traitor_disp"] = traitorDisp,
            ["fragments_home"] = ConvergenceShardsHeld(save).ToString(),
            ["lost_phase"] = lostPhase,
            ["council_split"] = councilSplit,
            ["dissent"] = dissenters.Count > 0 ? "true" : "false",
            ["anchor"] = anchor,
            ["council_votes"] = councilVotes,
            ["dissenter_names"] = ConvergenceNames(save, dissenters),
            ["front_news"] = ConvergenceFrontNews(save, conv),
            ["companion_fates"] = ConvergenceFates(save, conv, anchor),
            ["reading_recap"] = ConvergenceRecap(save),
        };

        int seatsPresent = 0;
        foreach (string seat in ConvergenceSeats)
        {
            string disp = ConvergenceDisposition(campaign, seat);
            args[$"disp_{seat}"] = disp;
            if (seat == "wenna")
            {
                continue;
            }
            bool came = disp == "allied" || disp == "coerced";
            if (seat == traitor)
            {
                came = disp == "allied";   // a coerced traitor breaks the glass again
            }
            if (came)
            {
                seatsPresent++;
            }
        }
        args["seats_present"] = seatsPresent.ToString();

        int reports = 0;
        for (int n = 1; n <= 3; n++)
        {
            if (save.HasFlag($"examiner_report_{n}"))
            {
                reports++;
            }
        }
        args["reports"] = reports.ToString();

        string highest = ConvergenceHighestSchool(save);
        args["highest"] = highest;
        bool intended = highest.Length > 0
            && (save.Ledger?.MetaNarrativeFlags?.Contains($"stated_intention_{highest}") ?? false);
        args["intention_match"] = intended ? "true" : "false";
        args["honored"] = (save.Ledger?.HonoredDead?.Count ?? 0) > 0 ? "true" : "false";
        return args;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The fights
    // ══════════════════════════════════════════════════════════════════════

    private static string ConvergenceLine(string key, Dictionary<string, string> args) =>
        ChronicleScheduler.Line(ConvergenceFile, key, args) ?? "";

    /// <summary>Add each id to the roster. False, naming the id, when one does not resolve:
    /// the finale fails closed (CF2-6), it never fights a thinned roster.</summary>
    private static bool ConvergenceAddUnits(List<EnemySlot> into, float mult, out string problem, params string[] ids)
    {
        problem = "";
        foreach (string id in ids)
        {
            if (!UnitRegistry.TryResolveId(id, out var unitId))
            {
                problem = $"Unit '{id}' is not in Data/Units.";
                return false;
            }
            into.Add(new EnemySlot(unitId, mult));
        }
        return true;
    }

    /// <summary>The Fracture: hold the hall and keep the letter in the air. Protect the Anchor
    /// against the Keepers who were already inside, and against whatever a lost front let in.</summary>
    private static EncounterDefinition ConvergenceBuildFracture(GuildSaveData save, out string problem)
    {
        var def = new EncounterDefinition
        {
            Id = "fracture_hall",
            DisplayName = "The Fracture",
            Tier = EncounterTier.Siege,
            TerrainType = "Plains",
            MapRecipe = ConvergenceHallRecipe,
            DifficultyMult = FractureMult,
            Objective = new CombatObjectiveDef
            {
                Kind = CombatObjectiveDef.KindProtect,
                WardUnitId = "anchor_moment",
                Description = ConvergenceLine("objective", new Dictionary<string, string> { ["phase"] = "fracture" }),
            },
        };
        if (!UnitRegistry.TryResolveId(def.Objective.WardUnitId, out _))
        {
            problem = $"Unit '{def.Objective.WardUnitId}' is not in Data/Units.";
            return null;
        }
        // The afternoon itself (C1): the Keepers who were stopped mid-step in the east doors.
        if (!ConvergenceAddUnits(def.Enemies, FractureMult, out problem,
                "astrologer_sealkeeper", "astrologer_sealkeeper", "astrologer_read_ahead"))
        {
            return null;
        }

        // C3: the present comes in only through a lost front, one group for each, in the fronts'
        // own order. Hold all three and nobody else arrives. Cael's seventh layer turns back
        // whatever comes up the Long Stair (F-4).
        var conv = save.Cycle.Convergence;
        bool layer = save.HasFlag("namer_seventh_layer");
        int[] rounds = { 3, 5, 6 };
        string[][] groups =
        {
            new[] { "astrologer_read_ahead", "caster_hourglass_magus" },
            new[] { "astrologer_foregone", "astrologer_read_ahead" },
            new[] { "astrologer_read_ahead", "astrologer_read_ahead" },
        };
        int arrived = 0;
        foreach (string front in ConvergenceFronts)
        {
            bool lost = conv.FrontResults != null
                && conv.FrontResults.TryGetValue(front, out string result) && result == "lost";
            if (!lost || (front == "stair" && layer))
            {
                continue;
            }
            var wave = new ReinforcementWave
            {
                Round = rounds[arrived],
                Announce = ConvergenceLine("fracture_wave", new Dictionary<string, string>
                {
                    ["wave"] = arrived == 0 ? "1" : "2",
                    ["layer"] = "false",
                }),
            };
            if (!ConvergenceAddUnits(wave.Enemies, FractureMult, out problem, groups[arrived]))
            {
                return null;
            }
            def.Waves.Add(wave);
            arrived++;
        }

        // CF3-6: a coerced traitor turns at the mirror, and two of their units fight for Kassian.
        if (ConvergencePowers.TurnedTraitor(save) is string turned
            && ConvergenceColumns.TryGetValue(turned, out (string line, string elite) sent)
            && !ConvergenceAddUnits(def.Enemies, FractureMult, out problem, sent.line, sent.line))
        {
            return null;
        }
        return def;
    }

    private const int SynthesisQuestions = 3;

    private static int ConvergenceMissedAnswers(GuildSaveData save)
    {
        int missed = 0;
        for (int n = 1; n <= SynthesisQuestions; n++)
        {
            if (!save.Cycle.HasFlag($"synthesis_kept_{n}"))
            {
                missed++;
            }
        }
        return save.Cycle.Convergence.Path == "Synthesis" ? missed : 0;
    }

    private static float ConvergenceReckoningMult(GuildSaveData save) =>
        ReckoningMult + MissedAnswerMult * ConvergenceMissedAnswers(save);

    /// <summary>What the three answers did to the Reckoning, in numbers. Damage takes all of the
    /// multiplier and health its square root (CombatManager.QueueEncounterFromContext).</summary>
    private static string ConvergenceMissedAnswersLine(GuildSaveData save)
    {
        int missed = ConvergenceMissedAnswers(save);
        if (missed == 0)
        {
            return "\n\nYou had what all three questions asked for. The last fights are no harder.";
        }
        float ratio = ConvergenceReckoningMult(save) / ReckoningMult;
        return $"\n\nYou answered {missed} of the three questions without what they asked for. In the last fights "
             + $"enemies deal {Mathf.RoundToInt((ratio - 1f) * 100f)}% more damage "
             + $"and have {Mathf.RoundToInt((Mathf.Sqrt(ratio) - 1f) * 100f)}% more health.";
    }

    /// <summary>Restoration's Threshold: what comes up through the breach as each shard goes
    /// home, by the shard's key.</summary>
    private static readonly Dictionary<string, string[]> ConvergenceShardForces = new()
    {
        [Pinnacles.Hearth] = new[] { "gale_caller" },
        [Pinnacles.Athenaeum] = new[] { "veil_warper", "veil_warper" },
        [Pinnacles.StilledHour] = new[] { "astrologer_read_ahead", "astrologer_read_ahead" },
        [Pinnacles.Oathhall] = new[] { "carrion_hound", "carrion_hound" },
        [Pinnacles.PatternFoundry] = new[] { "clockwork_bulwark" },
        [Pinnacles.Ossuary] = new[] { "caster_grave_caller", "carrion_hound" },
    };

    /// <summary>The shards held, in the order the guild collected them: the permanent ledger
    /// keeps its flags in the order they were set.</summary>
    private static List<string> ConvergenceShardsInOrder(GuildSaveData save)
    {
        List<string> flags = save.Ledger?.MetaNarrativeFlags ?? new List<string>();
        return ConvergenceShardKeys.Where(key => Pinnacles.Has(save, key))
            .OrderBy(key => flags.IndexOf($"fragment_{key}_collected") is int at && at >= 0 ? at : int.MaxValue)
            .ToList();
    }

    /// <summary>The Threshold (docs/convergence_finale_v3_siege.md, section 4): survive while
    /// the shards go home, take the breach, or hold the place between, by the path.</summary>
    private static EncounterDefinition ConvergenceBuildThreshold(GuildSaveData save, out string problem)
    {
        string path = save.Cycle.Convergence.Path ?? "";
        var def = new EncounterDefinition
        {
            Id = $"threshold_{path.ToLowerInvariant()}",
            DisplayName = "The Threshold",
            Tier = EncounterTier.Siege,
            TerrainType = "Plains",
            MapRecipe = ConvergenceHallRecipe,
            DifficultyMult = ThresholdMult,
            Objective = new CombatObjectiveDef
            {
                Description = ConvergenceLine("objective", new Dictionary<string, string>
                {
                    ["phase"] = "threshold", ["path"] = path.ToLowerInvariant(),
                }),
            },
        };
        string[] opening;
        switch (path)
        {
            case "Restoration":
            {
                List<string> shards = ConvergenceShardsInOrder(save);
                if (shards.Count < ConvergenceShardKeys.Length)
                {
                    problem = $"Restoration needs all six shards and {shards.Count} are held.";
                    return null;
                }
                def.Objective.Kind = CombatObjectiveDef.KindSurvive;
                def.Objective.Rounds = shards.Count;
                opening = new[] { "astrologer_sealkeeper", "astrologer_sealkeeper" }
                    .Concat(ConvergenceShardForces[shards[0]]).ToArray();
                for (int i = 1; i < shards.Count; i++)
                {
                    if (!ConvergenceAddWave(def, i + 1, ConvergenceActivation(shards[i]), out problem,
                            ConvergenceShardForces[shards[i]]))
                    {
                        return null;
                    }
                }
                break;
            }
            case "Harness":
                def.Objective.Kind = CombatObjectiveDef.KindCapture;
                def.Objective.Rounds = 8;
                def.Objective.ZoneAnchor = "enemy_anchor";
                def.Objective.ZoneRadius = 1;
                opening = new[] { "astrologer_foregone", "astrologer_sealkeeper", "astrologer_sealkeeper", "caster_grave_caller" };
                break;
            case "Synthesis":
                def.Objective.Kind = CombatObjectiveDef.KindHoldZone;
                def.Objective.Rounds = 5;
                def.Objective.BreachLimit = 2;
                def.Objective.Outnumber = true;
                def.Objective.ZoneAnchor = "center";
                def.Objective.ZoneRadius = 1;
                opening = new[] { "veil_warper", "veil_warper", "mirage_hunter", "mirage_hunter" };
                break;
            default:
                problem = $"No path was chosen ('{path}'), so the Threshold has no fight.";
                return null;
        }
        if (path != "Restoration" && !ConvergenceAddWave(def, 3, "Two more Read-Ahead come into the hall.", out problem,
                "astrologer_read_ahead", "astrologer_read_ahead"))
        {
            return null;
        }
        return ConvergenceAddUnits(def.Enemies, ThresholdMult, out problem, opening) ? def : null;
    }

    private static string ConvergenceActivation(string shard) =>
        ConvergenceLine("activation", new Dictionary<string, string> { ["piece"] = shard });

    /// <summary>The first shard goes home as the fight opens, so its line is said then
    /// (CombatManager.ConvergencePressure.cs). The rest are said by their waves.</summary>
    internal static string ConvergenceFirstActivation(GuildSaveData save) =>
        ConvergenceActivation(ConvergenceShardsInOrder(save)[0]);

    private static bool ConvergenceAddWave(EncounterDefinition def, int round, string announce, out string problem,
        params string[] ids)
    {
        var wave = new ReinforcementWave { Round = round, Announce = announce };
        def.Waves.Add(wave);
        return ConvergenceAddUnits(wave.Enemies, def.DifficultyMult, out problem, ids);
    }

    /// <summary>Kassian's first form on each path, by the code's path id. On Restoration and
    /// Dominion the form he changes into is named in the unit's own data.</summary>
    private static readonly Dictionary<string, string> ConvergenceKassian = new()
    {
        ["Restoration"] = "kassian_restoration",
        ["Harness"] = "kassian_dominion",
        ["Synthesis"] = "kassian_synthesis",
    };
    private const string KassianUnread = "kassian_unread";

    /// <summary>CF3-5: at most this many Corrupted seats' elites stand with Kassian.</summary>
    private const int ReckoningElites = 2;

    /// <summary>The Corrupted seats whose elite joins Kassian: those whose column came through
    /// a front that was lost, in the fronts' own order.</summary>
    private static List<string> ConvergenceReckoningSeats(GuildSaveData save)
    {
        var seats = new List<string>();
        Dictionary<string, string> results = save.Cycle.Convergence.FrontResults;
        foreach (string front in ConvergenceFronts)
        {
            if (results != null && results.TryGetValue(front, out string result) && result == "lost")
            {
                seats.AddRange(ConvergenceColumnsAt(save, front).FindAll(ConvergenceColumns.ContainsKey));
            }
        }
        return seats.Count > ReckoningElites ? seats.GetRange(0, ReckoningElites) : seats;
    }

    /// <summary>The Reckoning (docs/convergence_finale_v3_siege.md, section 5): kill Kassian.
    /// On Synthesis there is a second fight, against the form that goes on unread.</summary>
    private static EncounterDefinition ConvergenceBuildReckoning(GuildSaveData save, bool second, out string problem)
    {
        var def = new EncounterDefinition
        {
            Id = second ? "reckoning_second" : "reckoning",
            DisplayName = "The Reckoning",
            Tier = EncounterTier.Siege,
            TerrainType = "Plains",
            MapRecipe = ConvergenceHallRecipe,
            DifficultyMult = ConvergenceReckoningMult(save),
            Objective = new CombatObjectiveDef
            {
                Kind = CombatObjectiveDef.KindSlay,
                Description = ConvergenceLine("objective",
                    new Dictionary<string, string> { ["phase"] = second ? "reckoning_2" : "reckoning" }),
            },
        };
        string path = save.Cycle.Convergence.Path ?? "";
        if (!ConvergenceKassian.TryGetValue(path, out string kassian))
        {
            problem = $"No path was chosen ('{path}'), so Kassian has no form.";
            return null;
        }
        var ids = second
            ? new List<string> { KassianUnread, "astrologer_sealkeeper", "astrologer_read_ahead" }
            : new List<string> { kassian, "astrologer_sealkeeper", "astrologer_sealkeeper", "astrologer_read_ahead" };
        if (!second)
        {
            foreach (string seat in ConvergenceReckoningSeats(save))
            {
                ids.Add(ConvergenceColumns[seat].elite);
            }
        }
        return ConvergenceAddUnits(def.Enemies, def.DifficultyMult, out problem, ids.ToArray()) ? def : null;
    }

    /// <summary>Hand the step's fight to the router and leave for the battlefield. The return
    /// comes back to this scene (ConvergenceOnReturn).</summary>
    private void ConvergenceLaunch(string step)
    {
        var save = SaveManager.ActiveSave;
        string problem = "";
        EncounterDefinition def = null;
        int frontSlot = ConvergenceFrontSlot(step);
        if (frontSlot >= 0)
        {
            def = ConvergenceBuildFront(save, frontSlot, out problem);
        }
        else if (step == FightFracture)
        {
            def = ConvergenceBuildFracture(save, out problem);
        }
        else if (step == FightThreshold)
        {
            def = ConvergenceBuildThreshold(save, out problem);
        }
        else if (step == FightReckoning || step == FightReckoningSecond)
        {
            def = ConvergenceBuildReckoning(save, step == FightReckoningSecond, out problem);
        }

        ConvergenceState.UsedThisFight.Clear();
        var router = EncounterRouter.Ensure(GetTree());
        if (def == null || def.Enemies.Count == 0 || router == null)
        {
            ConvergenceFailClosed(problem.Length > 0 ? problem : "The fight could not be built.");
            return;
        }

#if DEBUG
        if (FinaleWalk.Active)
        {
            FinaleWalk.NoteFight(step, def);
            ConvergenceWalkFight();
            return;
        }
#endif
        router.BeginFight(def, StrategicScenePath);
        ConvergenceState.LastFightParty = null;   // only this fight's own report is read on return

        GD.Print($"[Convergence] {def.DisplayName} begins ({def.Id}).");
        router.EnterFight(GetTree(), def.DisplayName, def.Objective?.Description ?? "", 1.0f);
    }

    /// <summary>CF2-6: a fight that cannot be built is said plainly and the gate comes back.
    /// Nothing is awarded and the step is kept, so the gate's button retries it.</summary>
    private void ConvergenceFailClosed(string problem)
    {
        GD.PushError($"[Convergence] The finale's fight could not start: {problem}");
        var panel = new NarrativeEncounterData
        {
            Id = "convergence_error",
            Title = "The final battle could not start",
            Body = $"Something in the game's data is broken: {problem}\n\nNothing was lost. You are returned to the Convergence and can try again.",
        };
        panel.Choices.Add(new EncounterChoice { Label = "Go back." });
        ShowFloatedPanelNarrative(panel, () =>
        {
            ConvergenceStage(false);
            ShowConjunction();
        });
    }

    // ══════════════════════════════════════════════════════════════════════
    //  What You Carry In (docs/convergence_finale_v3_siege.md, section 6)
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>Every power the player's earlier choices give in the finale, with its effect
    /// and its source, before anyone is posted.</summary>
    private static NarrativeEncounterData ConvergenceLedgerPanel(GuildSaveData save)
    {
        var campaign = save.Cycle.Campaign;
        static string Row(string kind, string source = "", string name = "", string rule = "", string uses = "") =>
            ConvergenceLine("ledger_row", new Dictionary<string, string>
            {
                ["kind"] = kind, ["source"] = source, ["seat_name"] = source,
                ["power_name"] = name, ["power"] = rule, ["uses"] = uses,
            });

        var rows = new List<string>();
        foreach (string seat in ConvergenceSeats)
        {
            string disp = ConvergenceDisposition(campaign, seat);
            ArchmageDefinition who = ArchmageRegistry.Get(seat);
            if (who != null && disp is "allied" or "coerced")
            {
                rows.Add(Row(disp, who.FullName, "", who.AllyAbilityDescription));
            }
        }
        foreach (ConvergencePowers.Power power in ConvergencePowers.Invocations(save))
        {
            rows.Add(power.IsShard
                ? Row("fragment", ConvergencePowers.ShardTitle(power.Id), power.Name, power.Rule,
                    power.Uses == 1 ? "once" : "twice")
                : Row("overthrown", ArchmageRegistry.Get(power.Id)?.FullName ?? power.Id, "", power.Rule));
        }
        if (Pinnacles.Has(save, Pinnacles.Oathhall))
        {
            rows.Add($"{ConvergencePowers.BindingThread}: {ConvergencePowers.ShardName(Pinnacles.Oathhall)}. {ConvergencePowers.ShardRule(Pinnacles.Oathhall)}");
        }
        if (ConvergencePowers.WardenWatches(save))
        {
            rows.Add(Row("warden", "", ConvergencePowers.ShardName("warden"), ConvergencePowers.ShardRule("warden")));
        }
        if (save.HasFlag("aurel_annotation"))
        {
            rows.Add(Row("annotation"));
        }
        if (save.HasFlag("namer_seventh_layer"))
        {
            rows.Add(Row("layer"));
        }
        if (rows.Count == 0)
        {
            rows.Add(Row("none"));
        }
        // What the path does to the shards has to be known before the first one is used.
        if (ConvergencePowers.Invocations(save).Exists(power => power.IsShard))
        {
            rows.Add(ConvergencePowers.PathRule(save.Cycle.Convergence.Path));
        }
        foreach (string seat in ConvergenceSeats)
        {
            if (ConvergenceDisposition(campaign, seat) == "corrupted")
            {
                rows.Add(Row("corrupted", ArchmageRegistry.Get(seat)?.FullName ?? seat));
            }
        }
        rows.Add(Row("wall"));

        var none = new Dictionary<string, string>();
        var panel = new NarrativeEncounterData
        {
            Id = "convergence_ledger",
            Title = ConvergenceLine("ledger_title", none),
            Body = $"{ConvergenceLine("ledger_intro", none)}\n\n{string.Join("\n\n", rows)}",
        };
        panel.Choices.Add(new EncounterChoice { Label = "Go on." });
        return panel;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The Walls (docs/convergence_finale_v3_siege.md, section 3)
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>The panel that sends the player out to the walls (C2: the Second lets go from
    /// the edge inward). Director copy until the chronicle's own source carries it.</summary>
    private static NarrativeEncounterData ConvergenceWallsPanel()
    {
        var panel = new NarrativeEncounterData
        {
            Id = "convergence_walls",
            Title = "The Walls",
            Body = "You open the edge.\n\n"
                + "Not the hall: the edge of the Anchorhold, all the way round at once. For the first time in a year the campus has a horizon, and there is weather on it.\n\n"
                + "They were waiting in the weather. The host he has kept in the running world comes at the walls from three sides: up the Long Stair from the gatehouse, along the path under the observatory, and at the narrow door behind the Provost's lodging.\n\n"
                + "Behind you the hall is still holding its breath. The Second lets go from the edge inward, and it has not reached the lectern yet.\n\n"
                + "'Be it recorded,' says the Register, 'that the walls come first.'\n\n"
                + "You will fight at each of the three fronts in turn. A front you lose is not fought again: the enemy is through it, and you fall back.\n\n"
                + "First you choose who stands at each front and who waits in the hall, and the order you fight the fronts in.",
        };
        panel.Choices.Add(new EncounterChoice { Label = "Post your defenders." });
        return panel;
    }

    /// <summary>The Corrupted seats whose columns march on <paramref name="front"/>. Each lost
    /// seat sends one column; they are dealt round the three fronts from the siege's seed, so
    /// the same timeline always sends the same column to the same front.</summary>
    private static List<string> ConvergenceColumnsAt(GuildSaveData save, string front)
    {
        var here = new List<string>();
        var campaign = save.Cycle.Campaign;
        if (campaign == null)
        {
            return here;
        }
        var corrupted = new List<string>();
        foreach (string seat in ConvergenceSeats)
        {
            if (campaign.GetDisposition(seat) == ArchmageDisposition.Corrupted)
            {
                corrupted.Add(seat);
            }
        }
        ulong seed = save.Cycle.Convergence.SiegeSeed;
        for (int i = 0; i < corrupted.Count; i++)
        {
            int at = (int)((seed + (ulong)i) % (ulong)ConvergenceFronts.Length);
            if (ConvergenceFronts[at] == front)
            {
                here.Add(corrupted[i]);
            }
        }
        return here;
    }

    /// <summary>Who attacks a front, in its three groups (opening, round 3, round 5), by unit
    /// id: the fixed Keeper host, one more Keeper in the opening for each front fought before
    /// this one, and each marching column's two line units and one elite. The wall fight and
    /// the posting screen both read it, so the screen cannot promise a different fight.</summary>
    private static void ConvergenceFrontRoster(List<string> columns, int slot,
        out List<string> opening, out List<string> middle, out List<string> last)
    {
        opening = new List<string> { "astrologer_read_ahead", "astrologer_read_ahead", "astrologer_read_ahead" };
        for (int n = 0; n < slot; n++)
        {
            opening.Add("astrologer_read_ahead");
        }
        middle = new List<string> { "astrologer_read_ahead", "astrologer_read_ahead", "caster_hourglass_magus" };
        last = new List<string> { "astrologer_foregone", "astrologer_read_ahead" };
        foreach (string seat in columns)
        {
            if (ConvergenceColumns.TryGetValue(seat, out (string line, string elite) column))
            {
                opening.Add(column.line);
                opening.Add(column.line);
                last.Add(column.elite);
            }
        }
    }

    /// <summary>A wall fight: hold the opening for six rounds on a window compiled from the
    /// player's own campus. A fixed Keeper host in three groups (R-F1 stands), one more Keeper
    /// for each front already fought (S1's pressure, the part a roster can carry), and the
    /// column of any Corrupted seat marching on this front.</summary>
    private static EncounterDefinition ConvergenceBuildFront(GuildSaveData save, int slot, out string problem)
    {
        problem = "";
        var conv = save.Cycle.Convergence;
        string front = ConvergenceFrontAt(conv, slot);
        string name = ConvergenceFrontName(front);

        var city = new HomeCityCombatSource(save.Ledger);
        ulong seed = conv.SiegeSeed + (ulong)Array.IndexOf(ConvergenceFronts, front);
        CityWindowResult window;
        try
        {
            if (front == "stair")
            {
                if (city.GateCell == null)
                {
                    problem = "The campus has no placed Gatehouse Yard, so the Long Stair has no gate to hold.";
                    return null;
                }
                window = CityBattlemapCompiler.CompileGateAssault(city, seed, defending: true);
            }
            else
            {
                window = CityBattlemapCompiler.CompileWallBreach(city, seed, defending: true,
                    rank: front == "observatory" ? 0 : 1);
            }
        }
        catch (Exception e)
        {
            problem = $"The campus could not be compiled into a battlefield for {name}: {e.Message}";
            return null;
        }

        var parsed = Json.ParseString(window.RecipeJson);
        var dict = parsed.AsGodotDictionary();
        if (dict == null || dict.Count == 0)
        {
            problem = $"The compiled battlefield for {name} could not be read.";
            return null;
        }
        MapRecipeRegistry.Register(MapRecipe.FromDict(dict));

        var def = new EncounterDefinition
        {
            Id = $"front_{front}",
            DisplayName = name,
            Tier = EncounterTier.Siege,
            TerrainType = "Plains",
            MapRecipe = window.RecipeId,
            DifficultyMult = WallMult,
            Objective = new CombatObjectiveDef
            {
                Kind = CombatObjectiveDef.KindHoldZone,
                Rounds = WallHoldRounds,
                BreachLimit = 2,
                Outnumber = true,
                ZoneAnchor = "gate",
                ZoneRadius = 2,
                Description = $"Hold {name}. Do not be outnumbered in the zone",
            },
        };

        var columns = ConvergenceColumnsAt(save, front);
        ConvergenceFrontRoster(columns, slot, out List<string> opening, out List<string> middle, out List<string> last);
        if (!ConvergenceAddUnits(def.Enemies, WallMult, out problem, opening.ToArray()))
        {
            return null;
        }

        var second = new ReinforcementWave { Round = 3, Announce = $"More of them reach {name}." };
        if (!ConvergenceAddUnits(second.Enemies, WallMult, out problem, middle.ToArray()))
        {
            return null;
        }
        def.Waves.Add(second);

        var third = new ReinforcementWave { Round = 5, Announce = $"The last of them come at {name}." };
        if (!ConvergenceAddUnits(third.Enemies, WallMult, out problem, last.ToArray()))
        {
            return null;
        }
        def.Waves.Add(third);

        GD.Print($"[Convergence] {name}: window '{window.RecipeId}', {def.Enemies.Count} to open, "
                 + $"{second.Enemies.Count} at round 3, {third.Enemies.Count} at round 5, "
                 + $"columns: {(columns.Count > 0 ? string.Join(", ", columns) : "none")}.");
        return def;
    }

    /// <summary>A wall fight came back. Held or lost, it is decided and never fought again (S3).
    /// A wall lost on its objective costs nothing but the wall. Only the wizard falling there
    /// costs an Anchor, and the last Anchor ends the finale (siege spec, section 3).</summary>
    private void ConvergenceAfterFront(GuildSaveData save, ConvergenceState conv, int slot, int index)
    {
        string front = ConvergenceFrontAt(conv, slot);
        string name = ConvergenceFrontName(front);
        conv.FrontResults ??= new Dictionary<string, string>();
        conv.FrontResults[front] = _convergenceReturnWon ? "held" : "lost";
        conv.FrontHolders ??= new Dictionary<string, string>();
        if (conv.Postings != null && conv.Postings.TryGetValue(front, out List<string> stood)
            && stood != null && stood.Count > 0)
        {
            conv.FrontHolders[front] = stood[0];   // before anyone falls back or is counted down
        }
        ConvergencePowers.CommitUses(conv);   // a front is fought once, so what was used there is gone
        string partyNews = ConvergenceApplyParty(save, conv, front);
        if (!_convergenceReturnWon)
        {
            partyNews += ConvergenceFallBack(save, conv, front);
        }
        SaveManager.MarkDirty();
        GD.Print($"[Convergence] {name}: {conv.FrontResults[front]}.");

        if (_convergenceReturnWon)
        {
            SaveManager.SaveIfDirty();
            var held = new NarrativeEncounterData
            {
                Id = "convergence_front_held",
                Title = $"{name} Holds",
                Body = $"The enemy falls back from {name}.{partyNews}\n\n{ConvergenceHealthLine(conv)}",
            };
            held.Choices.Add(new EncounterChoice { Label = "Go on." });
            ShowFloatedPanelNarrative(held, () => ConvergenceRunIndex(index + 1));
            return;
        }

        string line = "No Anchor was spent.";
        if (_convergenceWizardFell && !_convergenceWithdrew)
        {
            if (TimelineAnchors.Left(save) <= 1)
            {
                SaveManager.SaveIfDirty();
                ConvergenceDefeat(conv.Step);
                return;
            }
            TimelineAnchors.SpendOnDefeat(save, out line);
            ConvergenceRestoreWizard(conv);
        }
        SaveManager.SaveIfDirty();

        string how = _convergenceWithdrew
            ? $"You gave up {name} and fell back toward the hall. The enemy is through it."
            : $"The enemy is through {name}. You fall back toward the hall.";
        var panel = new NarrativeEncounterData
        {
            Id = "convergence_front_lost",
            Title = $"{name} Is Lost",
            Body = $"{how}{partyNews}{ConvergenceBrokeThrough(save, front)}\n\n{line}\n\n{ConvergenceHealthLine(conv)}",
        };
        panel.Choices.Add(new EncounterChoice { Label = "Fall back." });
        ShowFloatedPanelNarrative(panel, () => ConvergenceRunIndex(index + 1));
    }

    /// <summary>CF3-5, said when it happens: whose elite came through this lost front and will
    /// stand with Kassian. "" when nobody's did.</summary>
    private static string ConvergenceBrokeThrough(GuildSaveData save, string front)
    {
        List<string> here = ConvergenceColumnsAt(save, front);
        var names = ConvergenceReckoningSeats(save).FindAll(here.Contains)
            .ConvertAll(seat => UnitRegistry.Get(ConvergenceColumns[seat].elite).ThreatLabel);
        return names.Count == 0
            ? ""
            : $"\n\nBecause this front fell, Kassian will have more help in the last fight: {string.Join(" and ", names)}.";
    }

    /// <summary>The news of the three fronts for the panel after the Fracture, one paragraph
    /// each from the chronicle's own lines. A front's holder is the first companion posted
    /// there; a front nobody was posted to has none.</summary>
    private static string ConvergenceFrontNews(GuildSaveData save, ConvergenceState conv)
    {
        if (conv?.FrontResults == null || conv.FrontResults.Count == 0)
        {
            return "";
        }
        var parts = new List<string>();
        foreach (string front in ConvergenceFronts)
        {
            if (!conv.FrontResults.TryGetValue(front, out string result))
            {
                continue;
            }
            string news = ConvergenceLine("front_news", new Dictionary<string, string>
            {
                ["front"] = front,
                ["result"] = result,
                ["holder"] = ConvergenceHolderName(save, conv, front).Length > 0 ? "named" : "none",
                ["holder_name"] = ConvergenceHolderName(save, conv, front),
            });
            if (news.Length > 0)
            {
                parts.Add(news);
            }
        }
        return string.Join("\n\n", parts);
    }

    /// <summary>The name of the first companion posted at <paramref name="front"/>, or "".</summary>
    private static string ConvergenceHolderName(GuildSaveData save, ConvergenceState conv, string front)
    {
        if (save?.Companions == null || conv == null)
        {
            return "";
        }
        var ids = new List<string>();
        if (conv.FrontHolders != null && conv.FrontHolders.TryGetValue(front, out string led))
        {
            ids.Add(led);
        }
        if (conv.Postings != null && conv.Postings.TryGetValue(front, out List<string> posted) && posted != null)
        {
            ids.AddRange(posted);
        }
        foreach (string id in ids)
        {
            Companion who = save.Companions.Find(c => c != null && c.Id == id);
            if (who != null && !string.IsNullOrEmpty(who.Name))
            {
                return who.Name;
            }
        }
        return "";
    }

    // ══════════════════════════════════════════════════════════════════════
    //  After a fight (CF2-4)
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>A finale fight came back. Won: the walk goes on. Lost with an Anchor to spare:
    /// the Anchor breaks and the same fight begins again. Lost on the last Anchor: the finale
    /// is lost, and the timeline ends as a defeat at the Convergence.</summary>
    private void ConvergenceAfterFight()
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null || !conv.InProgress)
        {
            _convergenceActive = false;
            return;
        }
        ConvergenceStage(true);
        string step = conv.Step;
        int index = ConvergenceIndexOf(step);

        int frontSlot = ConvergenceFrontSlot(step);
        if (frontSlot >= 0)
        {
            ConvergenceAfterFront(save, conv, frontSlot, index);
            return;
        }

        if (_convergenceReturnWon)
        {
            conv.PhaseResults[conv.Phase] = "won";
            ConvergenceApplyParty(save, conv, ConvergenceState.HallPosting);
            ConvergencePowers.CommitUses(conv);
            SaveManager.MarkDirty();
            ConvergenceRunIndex(index + 1);
            return;
        }
        // A lost hall fight is fought again, by the same people in the state they came in, with
        // the powers they came in with.
        ConvergenceState.LastFightParty = null;
        ConvergenceState.UsedThisFight.Clear();

        // The last Anchor is not broken here: the finale's own defeat ends the timeline, and
        // the record then reads as a defeat at the Convergence, not as the wizard's fall.
        bool retry = !_convergenceWizardFielded || TimelineAnchors.Left(save) > 1;
        if (!retry)
        {
            ConvergenceDefeat(step);
            return;
        }

        string line = "You lost the fight. No Anchor was spent, because the wizard was not on the field.";
        if (_convergenceWizardFielded)
        {
            TimelineAnchors.SpendOnDefeat(save, out line);
            ConvergenceRestoreWizard(conv);
            line += " It restores you to full health.";
            SaveManager.SaveIfDirty();
        }
        var panel = new NarrativeEncounterData
        {
            Id = "convergence_retry",
            Title = "Defeat",
            Body = $"{line}\n\nThe door is still open. The fight begins again.",
        };
        panel.Choices.Add(new EncounterChoice { Label = "Fight again." });
        ShowFloatedPanelNarrative(panel, () => ConvergenceRunIndex(index));
    }

    /// <summary>Take the fight's report of who left it standing and apply it to everyone posted
    /// at <paramref name="place"/>: the standing carry their health on, the rest are down and
    /// out of the finale. Returns a sentence naming the downed, or "". A forfeit reports
    /// nothing, and everyone is then as they were before the fight.</summary>
    private string ConvergenceApplyParty(GuildSaveData save, ConvergenceState conv, string place)
    {
        Dictionary<string, int> standing = ConvergenceState.LastFightParty;
        ConvergenceState.LastFightParty = null;
        if (!_convergenceReturnDeclared || standing == null || conv.Postings == null
            || !conv.Postings.TryGetValue(place, out List<string> ids) || ids == null)
        {
            return "";
        }
        conv.CompanionHealth ??= new Dictionary<string, int>();
        conv.Downed ??= new List<string>();
        var downNames = new List<string>();
        foreach (string id in ids.ToArray())
        {
            if (standing.TryGetValue(id, out int health) && health > 0)
            {
                conv.CompanionHealth[id] = health;
                continue;
            }
            ids.Remove(id);
            conv.CompanionHealth.Remove(id);
            if (!conv.Downed.Contains(id))
            {
                conv.Downed.Add(id);
            }
            downNames.Add(ConvergenceCompanionName(save, id));
        }
        SaveManager.MarkDirty();
        if (downNames.Count == 0)
        {
            return "";
        }
        GD.Print($"[Convergence] Down at {place}: {string.Join(", ", downNames)}.");
        return $"\n\n{string.Join(" and ", downNames)} {(downNames.Count == 1 ? "is" : "are")} down, and will not fight again today.";
    }

    /// <summary>A front is lost: whoever is still standing there falls back to the hall with
    /// the damage they took. They wait in FallenBack until the muster. Returns a sentence
    /// naming them, or "".</summary>
    private static string ConvergenceFallBack(GuildSaveData save, ConvergenceState conv, string front)
    {
        if (conv.Postings == null || !conv.Postings.TryGetValue(front, out List<string> ids)
            || ids == null || ids.Count == 0)
        {
            return "";
        }
        conv.FallenBack ??= new List<string>();
        var names = new List<string>();
        foreach (string id in ids)
        {
            if (!conv.FallenBack.Contains(id))
            {
                conv.FallenBack.Add(id);
            }
            names.Add(ConvergenceCompanionName(save, id));
        }
        ids.Clear();
        SaveManager.MarkDirty();
        return $"\n\n{string.Join(" and ", names)} {(names.Count == 1 ? "falls" : "fall")} back to the hall with you, hurt as they are.";
    }

    private static string ConvergenceCompanionName(GuildSaveData save, string id)
    {
        Companion who = save?.Companions?.Find(c => c != null && c.Id == id);
        return who != null && !string.IsNullOrEmpty(who.Name) ? who.Name : id;
    }

    /// <summary>An Anchor was spent on the wizard: the next fight fields them unhurt. Without
    /// this a fight lost at low health would be retried at low health, and every Anchor
    /// would go the same way.</summary>
    private static void ConvergenceRestoreWizard(ConvergenceState conv)
    {
        conv.WizardHealth = -1;
        conv.WizardMaxHealth = -1;
        SaveManager.MarkDirty();
    }

    /// <summary>What the wizard carries into the next fight, in a sentence.</summary>
    private static string ConvergenceHealthLine(ConvergenceState conv)
    {
        if (conv.WizardHealth < 0)
        {
            return "You go on at full health.";
        }
        return conv.WizardMaxHealth > 0
            ? $"You go on at {conv.WizardHealth} of {conv.WizardMaxHealth} health. Nothing heals you between fights."
            : $"You go on at {conv.WizardHealth} health. Nothing heals you between fights.";
    }

    private void ConvergenceDefeat(string step)
    {
        var save = SaveManager.ActiveSave;
        var conv = save.Cycle.Convergence;
        conv.PhaseResults[conv.Phase] = "lost";
        SaveManager.MarkDirty();
        var panel = ChronicleScheduler.Raise(ConvergenceHook,
            ConvergenceArgs(save, "defeat", ConvergenceLostPhase(step)));
        if (panel == null)
        {
            ConvergenceFinish(false);
            return;
        }
        ShowFloatedPanelNarrative(panel, () => ConvergenceFinish(false));
    }

    /// <summary>The finale is over. The stage comes down and the existing routing takes it:
    /// ResolveConvergence writes the outcome and shows the Continue or End choice.</summary>
    private void ConvergenceFinish(bool won)
    {
        ConvergenceStage(false);
        ResolveConvergence(won);
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The stage
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>Raise or strike the finale's backdrop: one dark sheet over the map, under the
    /// narrative panels, that takes every click meant for the world.</summary>
    private void ConvergenceStage(bool on)
    {
        _convergenceActive = on;
        if (!on)
        {
            if (_convergenceStage != null && IsInstanceValid(_convergenceStage))
            {
                _convergenceStage.QueueFree();
            }
            _convergenceStage = null;
            return;
        }
        if (_convergenceStage != null && IsInstanceValid(_convergenceStage))
        {
            return;
        }
        _convergenceStage = new CanvasLayer { Name = ConvergenceStageName, Layer = ConvergenceStageLayer };
        AddChild(_convergenceStage);
        var sheet = new ColorRect
        {
            Color = new Color(UITheme.BgDeep, 0.96f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _convergenceStage.AddChild(sheet);
    }
}
