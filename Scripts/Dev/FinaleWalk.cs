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
//                 reads the Anchor's health.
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
        new() { Name = "Dominion", Path = "harness", Split = "split", LostFront = "door",
                Dissenters = new[] { "brannoc_helm" },
                Company = new[] { ("brannoc_helm", 49, false), ("wren_holloway", 60, true) } },
        new() { Name = "Synthesis, without the shards", Path = "synthesis", Split = "unanimous",
                Company = new[] { ("brannoc_helm", 70, false) } },
    };

    private static readonly Regex Token = new(@"\{[a-z_]+\}");
    private static readonly StringBuilder Script = new();
    private static readonly List<string> Failures = new();
    private static readonly List<string> Steps = new();
    private static Case _case;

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
            foreach (Case next in Cases)
            {
                _case = next;
                await Play(host, tree);
            }
            Active = false;
            foreach (bool annotated in new[] { false, true })
            {
                _case = new Case { Name = annotated ? "Fracture, annotated" : "Fracture, not annotated" };
                await OpenFracture(tree, annotated);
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
        Check("three walls, the Fracture and the Reckoning were launched",
              Steps.Count(s => s.StartsWith("fight:", StringComparison.Ordinal)) == 5);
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
        StrategicView.ConvergenceWalkOpenFracture(tree);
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
            ?? panel.Choices[0];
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

    internal static void ConvergenceWalkOpenFracture(SceneTree tree)
    {
        EncounterDefinition def = ConvergenceBuildFracture(SaveManager.ActiveSave, out string problem)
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

public partial class NarrativeEncounterPanel
{
    internal NarrativeEncounterData Shown => _encounter;
}
#endif
