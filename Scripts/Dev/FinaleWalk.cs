#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// ============================================================
// FinaleWalk.cs
//
// Purpose:        Play the Convergence from its first panel to its
//                 ending on each path, with nobody at the screen, and
//                 check who votes, dissents, stays in the Seal and
//                 leaves. Every panel is the director's own. Each
//                 fight is built from its real roster and then
//                 decided, not fought: difficulty is judged by hand.
//                 It then opens the Fracture's battlefield twice and
//                 reads the Anchor's health, and opens Kassian's on
//                 each path and brings him to half health. The three
//                 Thresholds are played to their objectives. Every
//                 archmage's and every shard's power is used on a
//                 real battlefield and its result read.
// Layer:          Dev
// Collaborators:  GameBootstrap.cs (--verify-finale),
//                 StrategicView.Convergence.cs (the director),
//                 tools/verify_finale.py (a throwaway profile)
// See:            docs/convergence_finale_v3_siege.md (section 10)
// ============================================================

internal static class FinaleWalk
{
    private sealed class Case
    {
        public string Name = "";
        public string Path = "";
        public bool Shards;
        public string LostFront = "";
        /// <summary>Every seat is Corrupted, so columns march on all three fronts.</summary>
        public bool Corrupted;
        public string Anchor = "";
        public string[] Dissenters = Array.Empty<string>();
        public string Split = "";
        /// <summary>Companion id, loyalty and whether the arc is finished.</summary>
        public (string id, int loyalty, bool arc)[] Company = Array.Empty<(string, int, bool)>();
        /// <summary>Save, load and rebuild the map at this step, as a quit would.</summary>
        public string ReloadAt = "";
    }

    private static readonly Case[] Cases =
    {
        // Two finished arcs at the same loyalty: roster order decides. A third is more loyal
        // but unfinished. Sable leans to Dominion below Trusted.
        new() { Name = "Restoration, a companion stays", Path = "restoration", Shards = true, Split = "majority",
                Anchor = "first tied", Dissenters = new[] { "sable_voss" }, ReloadAt = "fates",
                Company = new[] { ("brannoc_helm", 80, true), ("torrin_ironward", 80, true),
                                  ("maren_gravesong", 95, false), ("sable_voss", 30, true) } },
        new() { Name = "Restoration, the wizard stays", Path = "restoration", Shards = true, Split = "unanimous",
                Anchor = "wizard", LostFront = "stair", ReloadAt = "conferral",
                Company = new[] { ("brannoc_helm", 40, true) } },
        new() { Name = "Dominion", Path = "harness", Split = "split", LostFront = "door", Corrupted = true,
                Dissenters = new[] { "brannoc_helm" },
                Company = new[] { ("brannoc_helm", 49, false), ("wren_holloway", 60, true) } },
        new() { Name = "Synthesis, without the shards", Path = "synthesis", Split = "unanimous",
                Company = new[] { ("brannoc_helm", 70, false) } },
    };

    /// <summary>Kassian's health and damage at 2.4 (spec section 5), then those of the form he
    /// changes into, or 0 where he does not change.</summary>
    private static readonly (string, bool, int, int, int, int)[] Reckonings =
    {
        ("Restoration", false, 108, 12, 139, 14),
        ("Harness", false, 108, 12, 108, 12),
        ("Synthesis", false, 108, 12, 0, 0),
        ("Synthesis", true, 99, 14, 0, 0),   // at 2.7: no question was answered well
    };

    private static readonly Regex Token = new(@"\{[a-z_]+\}");
    private static readonly StringBuilder Script = new();
    private static readonly List<string> Failures = new();
    private static readonly List<string> Steps = new();
    private static Case _case;
    private static List<string> _reckoning = new();

    internal static bool Active { get; private set; }

    private static void Check(string what, bool ok)
    {
        string line = $"{(ok ? "PASS" : "FAIL")}  {_case?.Name}: {what}";
        GD.Print("[FinaleWalk] " + line);
        if (!ok)
            Failures.Add(line);
    }

    /// <summary>The runner's own throwaway profile, or a refusal: this starts new guilds.</summary>
    private static string Home()
    {
        string home = OS.GetEnvironment("FA_PLAYTEST_HOME");
        if (DisplayServer.GetName() != "headless" || !Path.IsPathFullyQualified(home)
            || !Path.GetFileName(home).StartsWith("fa-case-", StringComparison.Ordinal)
            || DirAccess.DirExistsAbsolute("user://saves")
            || Path.GetRelativePath(home, ProjectSettings.GlobalizePath("user://")).StartsWith("..", StringComparison.Ordinal))
            throw new InvalidOperationException("Run this through tools/verify_finale.py, which makes an empty profile.");
        return home;
    }

    internal static async void Run(Node host)
    {
        SceneTree tree = host.GetTree();
        try
        {
            string home = Home();
            Active = true;
            // The runner plays the three parts side by side, each in its own process.
            string part = OS.GetEnvironment("FA_FINALE_PART");
            bool panels = part == "panels", bosses = part == "bosses", thresholds = part == "thresholds", powers = part == "powers";
            foreach (Case next in panels ? Cases : Array.Empty<Case>())
            {
                _case = next;
                await Play(host, tree);
            }
            Active = false;
            Engine.TimeScale = 7;   // the battlefields below play their animations faster
            if (bosses)
            {
                _case = new Case { Name = "Units" };
                Check("every unit definition is valid", UnitRegistry.AssertParityAndRoundTrip());
            }
            foreach (bool annotated in bosses ? new[] { false, true } : Array.Empty<bool>())
            {
                _case = new Case { Name = annotated ? "Fracture, annotated" : "Fracture, not annotated" };
                await OpenFracture(tree, annotated);
            }
            foreach ((string path, bool second, int health, int damage, int formHealth, int formDamage) in bosses ? Reckonings : Array.Empty<(string, bool, int, int, int, int)>())
            {
                _case = new Case { Name = $"Reckoning, {path}{(second ? ", second fight" : "")}" };
                await OpenReckoning(tree, path, second, health, damage, formHealth, formDamage);
            }
            foreach (string path in thresholds ? new[] { "Restoration", "Harness", "Synthesis" } : Array.Empty<string>())
            {
                _case = new Case { Name = $"Threshold, {path}", Shards = path == "Restoration" };
                await OpenThreshold(tree, path);
            }
            if (powers)
            {
                CheckUses();
                await OpenPowers(tree, ArchmageDisposition.Allied);
                await OpenPowers(tree, ArchmageDisposition.Overthrown);
            }
            File.WriteAllText(Path.Combine(home, "finale.txt"), Script.ToString());
            GD.Print(Failures.Count == 0 ? "[FinaleWalk] PASS" : $"[FinaleWalk] FAIL ({Failures.Count})");
            tree.Quit(Failures.Count == 0 ? 0 : 1);
        }
        catch (Exception error)
        {
            GD.PrintErr("[FinaleWalk] FAIL ", error.ToString());
            tree.Quit(1);
        }
    }

    private static GuildSaveData Found()
    {
        GuildSaveData save = SaveManager.NewGame(1, "Finale", "Arcanist");
        PrologueDirector.ForceComplete(save);
        CycleInitializer.EnsureSaveSeeded();
        CycleInitializer.EnsureCycleWorld();
        foreach (Companion c in save.Companions)
            c.IsRecruited = false;
        foreach ((string id, int loyalty, bool arc) in _case.Company)
        {
            Companion c = save.Companions.Single(x => x.Id == id);
            c.IsRecruited = c.IsAvailable = true;
            c.Loyalty = loyalty;
            var story = CompanionArcLoader.Load(id);
            if (arc)
                save.Cycle.SetFlag(story.ArcCompleteFlag);
        }
        if (_case.Shards)
            FinaleDebug.HoldAllShards();
        if (_case.Corrupted)
            foreach (string seat in new[] { "wenna", "aurel", "hess", "joren", "namer", "conductor", "engineer" })
                save.Cycle.Campaign.SetDisposition(seat, ArchmageDisposition.Corrupted);
        string[] endings = { "Abandoned", "CorruptionLoss", "ConvergenceDefeat", "WizardFallen", "Victory" };
        save.Ledger.LoopHistory.Clear();
        for (int i = 0; i < endings.Length; i++)
            save.Ledger.LoopHistory.Add(new LoopRecord { CycleNumber = i + 1, Outcome = endings[i] });
        save.Cycle.CycleNumber = endings.Length + 1;
        FinaleDebug.Restart();
        return save;
    }

    private static async System.Threading.Tasks.Task Play(Node host, SceneTree tree)
    {
        Script.AppendLine($"\n\n================ {_case.Name} ================");
        Steps.Clear();
        GuildSaveData save = Found();
        ItemDatabase.LoadAll();
        foreach (string id in _case.Dissenters)
        {
            var item = new ItemInstance { InstanceId = "walk-" + id, Name = "Test blade", Slot = "Weapon" };
            save.Armory.AddItem(item);
            save.Armory.GetLoadout(id).WeaponInstanceId = item.InstanceId;
        }
        StrategicView view = Open(host);
        bool reloaded = false;
        for (int frame = 0; ; frame++)
        {
            await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (frame > 3000)
                throw new TimeoutException($"{_case.Name} stopped at '{SaveManager.ActiveSave.Cycle.Convergence.Step}'.");
            string step = SaveManager.ActiveSave.Cycle.Convergence.Step;
            if (!reloaded && step == _case.ReloadAt)
            {
                reloaded = true;
                view.QueueFree();
                SaveManager.SaveIfDirty();
                if (!SaveManager.Load(1))
                    throw new InvalidOperationException("The save did not load.");
                view = Open(host);
                continue;
            }
            if (view.ConvergenceWalkStep(_case.Path, _case.Company.Select(c => c.id).ToArray()))
                break;
        }
        CheckEnding(view);
        view.QueueFree();
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static StrategicView Open(Node host)
    {
        var view = new StrategicView { ProcessMode = Node.ProcessModeEnum.Disabled };
        host.AddChild(view);
        view.ConvergenceWalkBegin();
        return view;
    }

    private static void CheckEnding(StrategicView view)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        ConvergenceState conv = save.Cycle.Convergence;
        string anchor = _case.Anchor;
        if (anchor == "first tied")
            anchor = save.Companions.First(c => c.Id is "brannoc_helm" or "torrin_ironward").Id;

        Check($"won on the path chosen ({conv.Outcome}, {conv.Path})", conv.Outcome == "Victory"
              && string.Equals(conv.Path, _case.Path, StringComparison.OrdinalIgnoreCase));
        Check($"the seventh light is '{conv.AnchorId}'", conv.AnchorId == anchor);
        Check($"dissenters: {string.Join(", ", conv.Dissenters ?? new List<string>())}",
              conv.Dissenters != null && conv.Dissenters.SequenceEqual(_case.Dissenters));
        Check("the dissent panel shows only when somebody dissents", Steps.Contains("dissent") == (_case.Dissenters.Length > 0));
        Check("the seventh light panel shows only on Restoration", Steps.Contains("anchor") == (_case.Path == "restoration"));
        bool twice = _case.Path == "synthesis";
        Check($"three walls, the Fracture, the Threshold and {(twice ? "both fights" : "the fight")} with Kassian were launched",
              Steps.Count(s => s.StartsWith("fight:", StringComparison.Ordinal)) == (twice ? 7 : 6));
        Check("the scene between his two fights plays only on Synthesis", twice
              ? Steps.IndexOf("reckoning_mid") == Steps.IndexOf("fight:reckoning") + 1
                && Steps.IndexOf("fight:reckoning_2") == Steps.IndexOf("reckoning_mid") + 1
              : !Steps.Contains("reckoning_mid"));
        Check($"Kassian brought {_reckoning.Count} others", _reckoning.Count == (_case.Corrupted ? 5 : 3));
        Check("the council, fates, conferral and minutes were shown",
              new[] { "council", "fates", "conferral", "minutes" }.All(Steps.Contains));

        var gone = new List<string>(_case.Dissenters);
        if (anchor.Length > 0 && anchor != "wizard")
            gone.Add(anchor);
        foreach ((string id, _, _) in _case.Company)
        {
            Companion c = save.Companions.Single(x => x.Id == id);
            Check($"{id} {(gone.Contains(id) ? "left" : "stayed")}", c.HasLeftGuild == gone.Contains(id)
                  && c.IsRecruited != gone.Contains(id) && !c.IsPermadead);
        }
        foreach (string id in gone)
            Check($"{id} cannot be found or hired again, and left no gear behind",
                  CompanionRoster.GrantFromEncounter(id) == null && !CompanionRoster.TryRecruit(id)
                  && string.IsNullOrEmpty(save.Armory.GetLoadout(id).WeaponInstanceId));

        (string body, List<string> buttons) = view.ConvergenceWalkEnding();
        Script.AppendLine($"\n--- the ending ---\n{body}\n[{string.Join("] [", buttons)}]");
        Check($"the ending offers: {string.Join(", ", buttons)}",
              buttons.Contains("End This Timeline") && buttons.Exists(b => b.StartsWith("Continue")) == (anchor != "wizard"));
    }

    /// <summary>A panel is on the screen: keep its text, and check nothing in it is unfilled.</summary>
    internal static void NotePanel(string step, NarrativeEncounterData panel)
    {
        Steps.Add(step);
        var all = new StringBuilder($"\n--- {step}: {panel.Title} ---\n{panel.Body}\n");
        foreach (EncounterChoice choice in panel.Choices)
            all.AppendLine($"[{choice.Label}] {choice.ResultText}");
        Script.Append(all);
        string text = all.ToString();
        if (Token.IsMatch(text) || text.Contains((char)0x2014) || string.IsNullOrWhiteSpace(panel.Body))
            Check($"the text of '{step}' is complete ({Token.Match(text).Value})", false);
        if (step == "council" && _case.Split.Length > 0)
        {
            string tally = ChronicleScheduler.Line("chronicle_finale", "council_tally",
                new Dictionary<string, string> { ["council_split"] = _case.Split });
            Check($"the council is {_case.Split}", text.Contains(tally));
        }
    }

    internal static void NoteFight(string step, EncounterDefinition def)
    {
        Steps.Add(step);
        if (step == ConvergenceState.ReckoningFight)
            _reckoning = def.Enemies.Skip(1).Select(e => e.UnitId.ToString()).ToList();
        Script.AppendLine($"\n--- {step}: {def.DisplayName} ---\n{def.Enemies.Count} enemies, {def.Waves.Count} waves, "
                          + $"{def.Objective?.Kind}. {def.Objective?.Description}");
    }

    internal static bool Won(string front) => front != _case.LostFront;

    private static async System.Threading.Tasks.Task OpenFracture(SceneTree tree, bool annotated)
    {
        GuildSaveData save = Found();
        if (annotated)
            save.Cycle.SetFlag("aurel_annotation");
        ConvergenceState conv = save.Cycle.Convergence;
        conv.Phase = 2;
        conv.Step = ConvergenceState.FractureFight;
        conv.Postings[ConvergenceState.HallPosting] = new List<string>();
        StrategicView.ConvergenceWalkOpen(tree, conv.Step);
        Unit ward = null;
        for (int frame = 0; frame < 1800 && ward == null; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (!SceneTransition.IsTransitioning)
                ward = Units(tree.CurrentScene).FirstOrDefault(u => u.IsObjectiveWard);
        }
        Check($"the Anchor starts at {ward?.Stats.Health} of {ward?.Stats.MaxHealth}",
              ward != null && ward.Stats.MaxHealth == 30 && ward.Stats.Health == (annotated ? 30 : 20));
    }

    private static async System.Threading.Tasks.Task OpenReckoning(SceneTree tree, string path, bool second,
        int health, int damage, int formHealth, int formDamage)
    {
        GuildSaveData save = Found();
        ConvergenceState conv = save.Cycle.Convergence;
        conv.Phase = 4;
        conv.Path = path;
        for (int n = 1; n <= 3 && !second; n++)
            save.Cycle.SetFlag($"synthesis_kept_{n}");
        conv.Step = second ? ConvergenceState.ReckoningSecondFight : ConvergenceState.ReckoningFight;
        conv.Postings[ConvergenceState.HallPosting] = new List<string>();
        CombatManager combat = await OpenFight(tree, conv.Step);
        Unit kassian = combat.FinaleWalkLeader();
        Check($"Kassian leads with {kassian?.Stats.Health} of {kassian?.Stats.MaxHealth} health and {kassian?.AttackDamage} damage",
              kassian?.DefinitionId.StartsWith("kassian_", StringComparison.Ordinal) == true
              && kassian.Stats.Health == health && kassian.Stats.MaxHealth == health && kassian.AttackDamage == damage);
        if (kassian == null)
            return;
        Check("his plan is shown only in his last form", combat.FinaleWalkPlanShown(kassian) == second);
        int lost = combat.FinaleWalkHandLimitLost();
        string first = kassian.DefinitionId;
        await combat.FinaleWalkHalve(kassian);
        int share = formHealth > 0 ? Mathf.RoundToInt(formHealth * 0.5f) : health / 2;
        Check($"at half health he is '{kassian.DefinitionId}' with {kassian.Stats.Health} of {kassian.Stats.MaxHealth} and {kassian.AttackDamage} damage",
              (kassian.DefinitionId != first) == (formHealth > 0) && kassian.Stats.Health == share
              && kassian.Stats.MaxHealth == (formHealth > 0 ? formHealth : health)
              && kassian.AttackDamage == (formHealth > 0 ? formDamage : damage));
        int lostNow = combat.FinaleWalkHandLimitLost();
        Check($"the hand limit is {lost} lower in his first form, then {lostNow} lower",
              lost == (second ? 0 : 1) && lostNow == (formHealth > 0 || second ? 0 : 1));
    }

    /// <summary>Load the step's battlefield, confirm the deployment and wait for the first turn.</summary>
    private static async System.Threading.Tasks.Task<CombatManager> OpenFight(SceneTree tree, string step)
    {
        Node before = tree.CurrentScene;
        StrategicView.ConvergenceWalkOpen(tree, step);
        for (int frame = 0; frame < 1800; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (SceneTransition.IsTransitioning || tree.CurrentScene == null || tree.CurrentScene == before)
                continue;
            CombatManager combat = tree.CurrentScene as CombatManager
                ?? tree.CurrentScene.FindChildren("*", "", true, false).OfType<CombatManager>().FirstOrDefault();
            if (combat?.FinaleWalkReady() == true)
                return combat;
        }
        throw new TimeoutException($"{_case.Name}: the battlefield did not open.");
    }

    /// <summary>Play a Threshold to its objective: the party is too tough to lose, stands on the
    /// marked ground where there is any, and strikes down whoever joins it there.</summary>
    private static async System.Threading.Tasks.Task OpenThreshold(SceneTree tree, string path)
    {
        GuildSaveData save = Found();
        ConvergenceState conv = save.Cycle.Convergence;
        conv.Phase = 3;
        conv.Path = path;
        conv.Step = ConvergenceState.ThresholdFight;
        conv.Postings[ConvergenceState.HallPosting] = new List<string>();
        CombatManager combat = await OpenFight(tree, conv.Step);
        (string kind, int zone, int foes) = combat.FinaleWalkObjective();
        (string wantKind, int wantRounds) = path switch
        {
            "Restoration" => (CombatObjectiveDef.KindSurvive, 6),
            "Harness" => (CombatObjectiveDef.KindCapture, 2),
            _ => (CombatObjectiveDef.KindHoldZone, 5),
        };
        Check($"{kind} with {foes} enemies and {zone} marked tiles", kind == wantKind
              && (path == "Restoration" ? zone == 0 && foes is 3 or 4 : zone >= 5 && foes == 4));
        (CombatOutcome outcome, int fielded) = await combat.FinaleWalkToEnd();
        Check($"{outcome.Result} by {outcome.EndKind} after {outcome.Rounds} rounds and {fielded} enemies",
              outcome.Result == CombatResult.Victory && outcome.EndKind == CombatEndKind.Objective
              && outcome.Rounds >= wantRounds && outcome.Rounds <= (path == "Harness" ? 8 : wantRounds + 1)
              && (path == "Harness" ? fielded >= 4 : fielded == (path == "Restoration" ? 12 : 6)));
        // The victory leaves for the reward screen by itself: let it land before the next fight.
        for (int frame = 0; frame < 1800 && (SceneTransition.IsTransitioning || GodotObject.IsInstanceValid(combat)); frame++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static readonly string[] Seats = { "wenna", "aurel", "hess", "joren", "namer", "conductor", "engineer" };
    private static readonly string[] ShardPowers = { "axiom", "deathless", "moment", "schema", "primal" };

    /// <summary>How many uses each power has, by path and by fight, and what a coerced traitor
    /// takes away. No battlefield is needed.</summary>
    private static void CheckUses()
    {
        _case = new Case { Name = "Uses", Shards = true };
        GuildSaveData save = Found();
        ConvergenceState conv = save.Cycle.Convergence;
        conv.Phase = 2;
        int Uses(string id) => ConvergencePowers.Invocations(save).Find(p => p.Id == id)?.Uses ?? -1;

        conv.Path = "Synthesis";
        conv.Step = ConvergenceState.FractureFight;
        Check("the Binding Thread gives the others two uses and none itself",
              ShardPowers.All(id => Uses(id) == 2) && Uses("binding") == -1);
        ConvergenceState.UsedThisFight.Add("primal");
        Check("a use counts at once", Uses("primal") == 1);
        ConvergencePowers.CommitUses(conv);
        Check("and stays spent when the fight counts", Uses("primal") == 1 && conv.PowersSpent["primal"] == 1);
        conv.PowersSpent["primal"] = 2;

        conv.Path = "Harness";
        conv.Step = ConvergenceState.ThresholdFight;
        Check("Dominion's Threshold allows even a spent shard once", ShardPowers.All(id => Uses(id) == 1));
        ConvergenceState.UsedThisFight.Add("primal");
        int left = Uses("primal");
        ConvergencePowers.CommitUses(conv);
        Check("for free", left == 0 && conv.PowersSpent["primal"] == 2);

        conv.Path = "Restoration";
        Check("Restoration has no shard left at the Threshold", ShardPowers.All(id => Uses(id) == -1));

        string traitor = save.Ledger.CoConspiratorId;
        conv.FrontOrder = new List<string> { "stair", "observatory", "door" };
        foreach (string place in new[] { "stair", ConvergenceState.HallPosting })
            conv.ArchmagePostings[place] = new List<string> { traitor };
        save.Cycle.Campaign.SetDisposition(traitor, ArchmageDisposition.Coerced);
        bool hall = ConvergencePowers.PostedNow(save).Count > 0;
        conv.Step = ConvergenceState.FrontFightPrefix + "1";
        Check("a coerced traitor helps at a wall and not in the hall", !hall && ConvergencePowers.PostedNow(save).Count == 1);
        Check("a coerced archmage helps every second round",
              !ConvergencePowers.WorksInRound(save, traitor, 1) && ConvergencePowers.WorksInRound(save, traitor, 2));
        int against = StrategicView.ConvergenceWalkFracture(save).Enemies.Count;
        save.Cycle.Campaign.SetDisposition(traitor, ArchmageDisposition.Allied);
        Check("two of the traitor's units join the Fracture",
              against == StrategicView.ConvergenceWalkFracture(save).Enemies.Count + 2);
        Check("an allied archmage helps every round", ConvergencePowers.WorksInRound(save, traitor, 1));
    }

    /// <summary>Kassian's fight with every archmage posted and every shard, or with every
    /// archmage overthrown.</summary>
    private static async System.Threading.Tasks.Task OpenPowers(SceneTree tree, ArchmageDisposition disposition)
    {
        bool allied = disposition == ArchmageDisposition.Allied;
        _case = new Case { Name = $"Powers, {disposition}", Shards = allied };
        GuildSaveData save = Found();
        save.Cycle.SetFlag("warden_communion_earned");
        foreach (string seat in Seats)
            save.Cycle.Campaign.SetDisposition(seat, disposition);
        ConvergenceState conv = save.Cycle.Convergence;
        conv.Phase = 4;
        conv.Path = "Synthesis";
        conv.Step = ConvergenceState.ReckoningFight;
        conv.Postings[ConvergenceState.HallPosting] = new List<string>();
        conv.ArchmagePostings[ConvergenceState.HallPosting] = Seats.ToList();
        ConvergenceState.UsedThisFight.Clear();
        CombatManager combat = await OpenFight(tree, conv.Step);
        if (allied)
            await combat.FinaleWalkAllies(Check);
        else
            await combat.FinaleWalkInvocations(Check);
        Check("every power used is counted", ConvergencePowers.Invocations(save).All(p => p.Uses == (allied ? 1 : 0)));
    }

    private static IEnumerable<Unit> Units(Node root) => root == null
        ? Enumerable.Empty<Unit>()
        : root.FindChildren("*", "", true, false).OfType<Unit>();
}

public partial class StrategicView
{
    internal void ConvergenceWalkBegin() => ConvergenceEnter();

    /// <summary>Answer whatever the finale is asking. True once its ending is on the screen.</summary>
    internal bool ConvergenceWalkStep(string path, string[] company)
    {
        if (GetNodeOrNull("ConvergenceOutcomeUI") != null)
            return true;
        ConvergenceState conv = SaveManager.ActiveSave.Cycle.Convergence;
        if (_convergencePosting != null)
        {
            if (conv.Step == "posting")
                conv.Postings[ConvergenceState.HallPosting] = company.ToList();
            ConvergencePostingClose();
            Action done = _convergencePostingDone;
            _convergencePostingDone = null;
            done?.Invoke();
            return false;
        }
        NarrativeEncounterData panel = _cityNarrativePanel?.Visible == true ? _cityNarrativePanel.Shown : null;
        if (panel == null)
            return false;
        bool front = panel.Id is "convergence_front_held" or "convergence_front_lost";
        FinaleWalk.NotePanel(front ? "front news" : conv.Step, panel);
        EncounterChoice pick = panel.Choices.Find(c => c.SetFlags != null && c.SetFlags.Contains($"convergence_path_{path}"))
            ?? (conv.Step is "question_2" or "question_3" ? panel.Choices[^1] : panel.Choices[0]);
        _cityNarrativePanel.Visible = false;
        _cityNarrativePanel.OnCompleted?.Invoke(pick);
        return false;
    }

    /// <summary>A fight that would have been launched is decided instead: everyone posted there
    /// is left standing, and it is won unless the case loses this front.</summary>
    private void ConvergenceWalkFight()
    {
        ConvergenceState conv = SaveManager.ActiveSave.Cycle.Convergence;
        _convergenceReturnDeclared = true;
        _convergenceWizardFielded = true;
        _convergenceWithdrew = _convergenceWizardFell = false;
        _convergenceReturnWon = FinaleWalk.Won(conv.PostingPlaceNow());
        ConvergenceState.LastFightParty = (conv.PostedNow() ?? new List<string>()).ToDictionary(id => id, _ => 9);
        CallDeferred(nameof(ConvergenceAfterFight));
    }

    internal static EncounterDefinition ConvergenceWalkFracture(GuildSaveData save) =>
        ConvergenceBuildFracture(save, out string problem) ?? throw new InvalidOperationException(problem);

    internal static void ConvergenceWalkOpen(SceneTree tree, string step)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        string problem;
        EncounterDefinition def = (step == FightFracture
                ? ConvergenceBuildFracture(save, out problem)
                : step == FightThreshold ? ConvergenceBuildThreshold(save, out problem)
                : ConvergenceBuildReckoning(save, step == FightReckoningSecond, out problem))
            ?? throw new InvalidOperationException(problem);
        EncounterRouter router = EncounterRouter.Ensure(tree);
        router.BeginFight(def, StrategicScenePath);
        router.EnterFight(tree, def.DisplayName, "", 0f);
    }

    internal (string body, List<string> buttons) ConvergenceWalkEnding()
    {
        Node ui = GetNode("ConvergenceOutcomeUI");
        return (string.Join("\n", ui.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text)),
                ui.FindChildren("*", "Button", true, false).Cast<Button>().Select(b => b.Text).ToList());
    }
}

public partial class CombatManager
{
    internal Unit FinaleWalkLeader() => _slayTarget;

    /// <summary>Confirm the deployment once it is offered, which brings the enemies in. True
    /// once the first turn has begun. The party is made too tough to lose.</summary>
    internal bool FinaleWalkReady()
    {
        if (isInDeploymentPhase)
            EndDeploymentPhase();
        if (currentPhase != CombatPhase.PlayerTurn)
            return false;
        OnChoiceCancelled();   // the opening hand is kept
        foreach (Unit unit in playerUnits.Where(u => u.IsPlayerControlled))
            unit.Stats.Health = unit.Stats.MaxHealth = 5000;
        return true;
    }

    internal (string kind, int zone, int foes) FinaleWalkObjective()
    {
        if (_objective.Kind != CombatObjectiveDef.KindSurvive)
            EnsureObjectiveZone();
        return (_objective.Kind, _objectiveZone?.Count ?? 0, enemyUnits.Count);
    }

    internal async System.Threading.Tasks.Task<(CombatOutcome outcome, int fielded)> FinaleWalkToEnd()
    {
        EncounterRouter.Instance.LastOutcome = null;
        var seen = new HashSet<Unit>(enemyUnits);
        while (EncounterRouter.Instance.LastOutcome == null)
        {
            Unit wizard = playerUnits.Find(u => u.CompanionId == "wizard");
            foreach (Unit enemy in enemyUnits.ToArray())
                if ((CaptureActive || enemyUnits.Count(u => u.Stats.IsAlive) > 1)   // a hold is not won by killing them all
                    && enemy.CurrentTile != null && _objectiveZone?.Contains(enemy.CurrentTile.Axial) == true)
                    enemy.ApplyDamage(9999);
            TileData spot = _objectiveZone?.Select(at => grid.GetTile(at))
                .FirstOrDefault(t => t != null && t.IsWalkable && !t.IsBlocked && !t.IsOccupied);
            if (spot != null && !_objectiveZone.Contains(wizard.CurrentTile.Axial))
                wizard.PlaceOnTile(spot);
            await FinaleWalkEndTurn();
            seen.UnionWith(enemyUnits);
        }
        return (EncounterRouter.Instance.LastOutcome, seen.Count);
    }

    internal bool FinaleWalkPlanShown(Unit enemy)
    {
        PlanAllEnemyIntents();
        return enemy.CurrentIntent?.Revealed == true;
    }

    /// <summary>Bring an enemy to half health through the real damage path, then play the
    /// enemies' turn, where an armed change of form lands.</summary>
    internal async System.Threading.Tasks.Task FinaleWalkHalve(Unit enemy)
    {
        enemy.ApplyDamage(enemy.Stats.Health - enemy.Stats.MaxHealth / 2);
        _ = DrainTriggerStackAsync();
        await FinaleWalkEndTurn();
    }

    private async System.Threading.Tasks.Task FinaleWalkEndTurn()
    {
        await Pass(() => !_triggerDrainRunning && !PriorityWindowOpen);
        int round = roundNumber;
        OnEndTurnPressed();
        if (_endTurnConfirmPending)
            OnEndTurnPressed();
        await Pass(() => currentPhase is CombatPhase.Victory or CombatPhase.Defeat
            || (roundNumber > round && currentPhase == CombatPhase.PlayerTurn && !enemyPhaseRunning));
    }

    /// <summary>Wait, declining every chance to respond.</summary>
    private async System.Threading.Tasks.Task Pass(Func<bool> done)
    {
        for (int frame = 0; !done(); frame++)
        {
            if (frame > 3000)
                throw new TimeoutException($"The fight stalled in {currentPhase}.");
            if (PriorityWindowOpen && !_priorityPassed)
                OnPriorityPassPressed();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    internal async System.Threading.Tasks.Task FinaleWalkUse(string id)
    {
        await Pass(() => ConvergencePowersReady);
        UseConvergencePower(id);
        await Pass(() => ConvergencePowersReady);
    }

    /// <summary>Every archmage posted here, then every shard.</summary>
    internal async System.Threading.Tasks.Task FinaleWalkAllies(Action<string, bool> check)
    {
        Unit wizard = ConvergenceCaster(), kassian = _slayTarget;
        List<Unit> foes = ConvergenceEnemies();
        check("Wenna added a card", wizard.DeckData.Hand.Count == wizard.DeckData.MaxHandSize + 1);
        Unit silent = _convergenceSilenced.Keys.SingleOrDefault();
        List<UnitAbilityDef> had = silent == null ? null : _convergenceSilenced[silent].had;
        check($"Aurel switched off {silent?.DisplayName}", silent != null && silent.Abilities.All(a => a.Key == "mode_shift"));
        check("Hess shows every plan", foes.All(e => e.CurrentIntent?.Revealed == true));
        check("Joren imbued the ground under the strongest",
              foes.Exists(e => e.CurrentTile.ElementType == ConvergenceStorm[0]));
        Unit named = foes.Find(e => e.HasStatus("named"));
        check($"Cael named {named?.DisplayName}", named != null && named.HasStatus("rooted") && named.CanAct());
        Unit watched = foes.Find(e => e != kassian && e.Stats.StatusEffects.GetValueOrDefault("rooted") == ConvergenceWatchTurns);
        check($"the Warden's Watch holds {watched?.DisplayName}", watched != null
              && watched.Stats.Health == foes.Where(e => e != kassian).Max(e => e.Stats.Health));
        Unit turret = _convergenceTurret;
        check($"Bram placed a turret with {turret?.Stats.Health} health and {turret?.AttackDamage} damage",
              turret?.Stats.Health == 22 && turret.AttackDamage == 6 && turret.AttackRange == 4);

        await FinaleWalkUse(Pinnacles.Athenaeum);
        check("the Axiom Stone switched off every enemy", foes.All(e => e.Abilities.All(a => a.Key == "mode_shift")));
        await FinaleWalkUse(Pinnacles.PatternFoundry);
        Unit grand = playerUnits.Find(u => u.DefinitionId == "engineer_grand_turret");
        check($"the Schema Core brought a Grand Turret, {grid.Distance(grand?.CurrentTile?.Axial ?? new Vector2I(99, 99), grid.RecipeMidpoint)} tiles from the centre",
              grand?.CurrentTile != null && grid.Distance(grand.CurrentTile.Axial, grid.RecipeMidpoint) <= 2);
        await FinaleWalkUse(Pinnacles.Ossuary);
        check("two honored dead came", playerUnits.Count(u => u.DefinitionId == "conductor_honored_dead") == 2);
        await FinaleWalkUse(Pinnacles.StilledHour);
        wizard.ApplyDamage(99999);
        check($"the Moment Eternal left the wizard at {wizard.Stats.Health}", wizard.Stats.Health == wizard.Stats.MaxHealth / 2);
        int[] before = foes.Select(e => e.Stats.Health + e.Stats.Armor + e.Stats.Shield).ToArray();
        await FinaleWalkUse(Pinnacles.Hearth);
        check("the Primal Shard hurt every enemy and imbued the ground",
              foes.Select((e, i) => !IsValidActor(e) || e.Stats.Health + e.Stats.Armor + e.Stats.Shield < before[i]).All(x => x)
              && ConvergenceStorm.All(kind => grid.Tiles.Values.Count(t => t.ElementType == kind) >= 5));

        Unit fell = foes.First(e => e != kassian && IsValidActor(e) && CanRise(e));
        fell.ApplyDamage(9999);
        _convergenceTurret.ApplyDamage(9999);
        await FinaleWalkEndTurn();
        check($"Ondria raised {_convergenceRaised.FirstOrDefault()?.DisplayName}", _convergenceRaised.Count == 1
              && _convergenceRaised[0].TeamId == 0 && _convergenceRaised[0].IsRisen);
        check($"the next turret deals {_convergenceTurret.AttackDamage}", _convergenceTurret != turret && _convergenceTurret.AttackDamage == 9);
        check("abilities came back after a round", IsValidActor(silent) == false || _convergenceSilenced.ContainsKey(silent)
              ? _convergenceSilenced.Count <= 1 : ReferenceEquals(silent.Abilities, had));
        check("the units that came act by themselves", playerUnits.Where(u => u.IsRisen).All(u => u.CurrentIntent != null));
    }

    /// <summary>The one-use power of every overthrown archmage.</summary>
    internal async System.Threading.Tasks.Task FinaleWalkInvocations(Action<string, bool> check)
    {
        Unit wizard = ConvergenceCaster(), kassian = _slayTarget;
        List<Unit> foes = ConvergenceEnemies();
        int hand = wizard.DeckData.Hand.Count;
        await FinaleWalkUse("wenna");
        check($"Wenna's power drew {wizard.DeckData.Hand.Count - hand}", wizard.DeckData.Hand.Count == hand + ConvergenceCardsDrawn);
        await FinaleWalkUse("aurel");
        State.ActiveCasterUnit = wizard;
        var free = State.ActiveEffects.OfType<FreeSpellsEffect>().Single();
        bool first = ManaCost.EffectiveAmount(State, 3) == 0;
        for (int i = 0; i < ConvergenceFreeSpells; i++)
            free.OnSpellResolved(State, wizard, null);
        check("Aurel's power makes 3 spells free", first && free.IsExpired && ManaCost.EffectiveAmount(State, 3) == 3);
        State.ActiveCasterUnit = null;
        await FinaleWalkUse("hess");
        check("Hess's power brought 3 dire wolves", playerUnits.Count(u => u.DefinitionId == "dire_wolf") == ConvergenceWolves);
        await FinaleWalkUse("engineer");
        check("Bram's power brought a Grand Turret", playerUnits.Exists(u => u.DefinitionId == "engineer_grand_turret"));
        await FinaleWalkUse("joren");
        check("Joren's power imbued the ground", grid.Tiles.Values.Count(t => t.ElementType != TileElementType.None) >= 20);
        await FinaleWalkUse("namer");
        check("Cael's power stops every enemy but Kassian", foes.Where(IsValidActor)
              .All(e => e == kassian ? e.CanAct() && e.HasStatus("named") && e.HasStatus("rooted") : !e.CanAct()));
        wizard.ApplyDamage(20, kassian);
        int health = kassian.Stats.Health, dealt = _convergenceDealt.GetValueOrDefault(kassian);
        int guard = kassian.Stats.Armor + kassian.Stats.Shield;
        await FinaleWalkUse("conductor");
        check($"Ondria's power gave Kassian back the {dealt} he dealt", dealt >= 20
              && health - kassian.Stats.Health <= dealt && health - kassian.Stats.Health >= dealt - guard);
    }

    internal int FinaleWalkHandLimitLost() => playerUnits.Where(u => u.DeckData != null)
        .Max(u => u.DeckData.BaseMaxHandSize - u.DeckData.MaxHandSize);
}

public partial class NarrativeEncounterPanel
{
    internal NarrativeEncounterData Shown => _encounter;
}
#endif
