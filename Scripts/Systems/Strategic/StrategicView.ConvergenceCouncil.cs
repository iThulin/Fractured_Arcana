using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// StrategicView.ConvergenceCouncil.cs  (partial of StrategicView)
//
// Purpose:        The people of the finale: who votes and for what,
//                 who dissents, who stays in the Seal as the seventh
//                 light, what becomes of everyone, and the minutes of
//                 every timeline so far. Composes the text arguments
//                 the finale's panels are raised with, and applies
//                 what they say to the save.
// Layer:          Orchestration (strategic)
// Collaborators:  StrategicView.Convergence.cs (the director, which
//                 passes the arguments), ConvergenceState.cs
//                 (Dissenters, AnchorId), CompanionArcTracker.cs
//                 (finished arcs), CompanionRoster.cs (LeaveGuild),
//                 Data/Story/chronicle_finale.json (every line)
// See:            docs/convergence_finale_v3_siege.md (section 8),
//                 docs/chronicle_finale_v1.md (F-6, F-13, Appendix E)
// ============================================================

public partial class StrategicView
{
    /// <summary>The anchor id that means the player's own wizard.</summary>
    private const string ConvergenceWizardAnchor = "wizard";

    private static readonly string[] ConvergenceOrdinals =
    {
        "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth",
        "eleventh", "twelfth",
    };

    /// <summary>Everyone in the hall: recruited, alive and not in somebody's gaol, in roster
    /// order.</summary>
    private static List<Companion> ConvergenceCompany(GuildSaveData save)
    {
        var here = new List<Companion>();
        foreach (Companion c in save.Companions)
        {
            if (c != null && c.IsRecruited && !c.IsPermadead && !CouncilQueries.IsImprisoned(c.Id))
            {
                here.Add(c);
            }
        }
        return here;
    }

    private static bool ConvergenceTrusts(Companion c) => c.Loyalty >= Companion.TrustedThreshold;

    private static bool ConvergenceArcDone(GuildSaveData save, string id) =>
        CompanionArcTracker.StatusOf(id, save)?.IsComplete ?? false;

    /// <summary>The path a companion argues for, as its lower-case code id: their own lean, or
    /// their school's, or their personality's (F-6).</summary>
    private static string ConvergenceLean(Companion c) =>
        ConvergenceLine("council_lean", new Dictionary<string, string>
        {
            ["companion"] = c.Id,
            ["school"] = (c.School ?? "").ToLowerInvariant(),
            ["trait"] = c.PersonalityTrait ?? "",
        });

    // ── The council ──────────────────────────────────────────────────────

    /// <summary>One paragraph for each companion in the hall, and how the votes fell:
    /// "unanimous", "majority" (more than half), "split" or "empty".</summary>
    private static string ConvergenceCouncilVotes(GuildSaveData save, out string split)
    {
        var votes = new List<string>();
        var count = new Dictionary<string, int>();
        int most = 0;
        foreach (Companion c in ConvergenceCompany(save))
        {
            string lean = ConvergenceLean(c);
            string vote = ConvergenceLine("council_vote", new Dictionary<string, string>
            {
                ["companion"] = c.Id,
                ["arc"] = ConvergenceArcDone(save, c.Id) ? "complete" : "incomplete",
                ["lean"] = lean,
                ["companion_name"] = c.Name,
            });
            if (vote.Length == 0)
            {
                continue;
            }
            votes.Add(vote);
            count.TryGetValue(lean, out int n);
            count[lean] = n + 1;
            most = Math.Max(most, n + 1);
        }
        split = votes.Count == 0 ? "empty"
            : most == votes.Count ? "unanimous"
            : most * 2 > votes.Count ? "majority"
            : "split";
        return string.Join("\n\n", votes);
    }

    // ── Dissent (CF3-9) ──────────────────────────────────────────────────

    /// <summary>Who would dissent from <paramref name="path"/>: a companion who leans another
    /// way and is below Trusted.</summary>
    private static List<string> ConvergenceDissentersFrom(GuildSaveData save, string path)
    {
        var ids = new List<string>();
        foreach (Companion c in ConvergenceCompany(save))
        {
            if (!ConvergenceTrusts(c)
                && !string.Equals(ConvergenceLean(c), path, StringComparison.OrdinalIgnoreCase))
            {
                ids.Add(c.Id);
            }
        }
        return ids;
    }

    /// <summary>The dissenters from the answer given. Decided once, when the answer is, and
    /// saved: what happens to anyone's loyalty later tonight changes nobody's mind.</summary>
    private static List<string> ConvergenceDissenters(GuildSaveData save, ConvergenceState conv)
    {
        if (string.IsNullOrEmpty(conv.Path))
        {
            return new List<string>();
        }
        if (conv.Dissenters == null)
        {
            conv.Dissenters = ConvergenceDissentersFrom(save, conv.Path);
            SaveManager.MarkDirty();
        }
        return conv.Dissenters;
    }

    // ── The seventh light (F-13, CF3-11) ─────────────────────────────────

    /// <summary>Who would stay in the glass: present, arc finished, Trusted or above, standing
    /// and not dissenting. The most loyal, ties in roster order. The wizard when nobody is.</summary>
    private static string ConvergencePickAnchor(GuildSaveData save, ConvergenceState conv, List<string> dissenters)
    {
        Companion best = null;
        foreach (Companion c in ConvergenceCompany(save))
        {
            if (c.IsInjured || !ConvergenceTrusts(c) || dissenters.Contains(c.Id)
                || (conv.Downed != null && conv.Downed.Contains(c.Id))
                || CouncilQueries.IsOnMission(c.Id)
                || !ConvergenceArcDone(save, c.Id)
                || ConvergenceLine("anchor_last", new Dictionary<string, string> { ["anchor"] = c.Id }).Length == 0)
            {
                continue;
            }
            if (best == null || c.Loyalty > best.Loyalty)
            {
                best = c;
            }
        }
        return best?.Id ?? ConvergenceWizardAnchor;
    }

    /// <summary>The anchor argument for <paramref name="step"/>. Chosen the first time a step
    /// from the anchor on is raised on Restoration, and saved. "none" before that and on the
    /// other two paths.</summary>
    private static string ConvergenceAnchorAt(GuildSaveData save, ConvergenceState conv, string step)
    {
        if (conv.Path != "Restoration" || ConvergenceIndexOf(step) < ConvergenceIndexOf("anchor"))
        {
            return "none";
        }
        if (string.IsNullOrEmpty(conv.AnchorId))
        {
            conv.AnchorId = ConvergencePickAnchor(save, conv, ConvergenceDissenters(save, conv));
            SaveManager.MarkDirty();
            GD.Print($"[Convergence] The seventh light is {conv.AnchorId}.");
        }
        return conv.AnchorId;
    }

    // ── The answer's cost, in plain words ────────────────────────────────

    /// <summary>Under the three answers: who leaves the guild after a victory on each. An
    /// answer the panel does not offer is left out.</summary>
    private static void ConvergenceStateAnswerCosts(GuildSaveData save, NarrativeEncounterData panel)
    {
        if (panel?.Choices == null)
        {
            return;
        }
        var conv = save.Cycle.Convergence;
        var lines = new List<string>();
        foreach ((string code, string shown) in new[]
            { ("restoration", "Restoration"), ("harness", "Dominion"), ("synthesis", "Synthesis") })
        {
            if (!panel.Choices.Exists(c => c?.SetFlags != null && c.SetFlags.Contains($"convergence_path_{code}")))
            {
                continue;
            }
            List<string> against = ConvergenceDissentersFrom(save, code);
            string line = against.Count == 0
                ? $"{shown}: nobody leaves the guild over it."
                : $"{shown}: {ConvergenceNames(save, against)} will still fight, then leave the guild.";
            if (code == "restoration")
            {
                string anchor = ConvergencePickAnchor(save, conv, against);
                line += anchor == ConvergenceWizardAnchor
                    ? " Someone must stay in the Seal. As things stand that is you, and this timeline would end with your victory."
                    : $" Someone must stay in the Seal. As things stand that is {ConvergenceCompanionName(save, anchor)}, who would be gone for the rest of this timeline.";
            }
            lines.Add(line);
        }
        if (lines.Count > 0)
        {
            panel.Body += "\n\nIf you win:\n" + string.Join("\n", lines);
        }
    }

    // ── The fates ────────────────────────────────────────────────────────

    private static string ConvergenceFates(GuildSaveData save, ConvergenceState conv, string anchor)
    {
        List<string> dissenters = ConvergenceDissenters(save, conv);
        var fates = new List<string>();
        foreach (Companion c in ConvergenceCompany(save))
        {
            if (c.Id == anchor)
            {
                continue;   // in the glass, and already said
            }
            bool done = ConvergenceArcDone(save, c.Id);
            bool trusted = ConvergenceTrusts(c);
            string fate = dissenters.Contains(c.Id) ? "leaves"
                : done && trusted ? "unique"
                : done ? "distant"
                : trusted ? "unfinished"
                : "plain";
            string line = ConvergenceLine("fate", new Dictionary<string, string>
            {
                ["companion"] = c.Id,
                ["fate"] = fate,
                ["companion_name"] = c.Name,
            });
            if (line.Length > 0)
            {
                fates.Add(line);
            }
        }
        return string.Join("\n\n", fates);
    }

    /// <summary>The morning after, once the fates are read: the dissenters and the companion in
    /// the glass leave the guild for the rest of this timeline. Safe to run twice.</summary>
    private static void ConvergenceApplyFates(GuildSaveData save, ConvergenceState conv)
    {
        foreach (string id in ConvergenceLeaving(save, conv))
        {
            CompanionRoster.LeaveGuild(save, id);
        }
    }

    /// <summary>The companions this ending costs: the dissenters, then whoever is in the glass.</summary>
    private static List<string> ConvergenceLeaving(GuildSaveData save, ConvergenceState conv)
    {
        var ids = new List<string>(ConvergenceDissenters(save, conv));
        ids.RemoveAll(id => save.Companions.Find(c => c != null && c.Id == id)?.IsPermadead ?? true);
        if (!string.IsNullOrEmpty(conv.AnchorId) && conv.AnchorId != ConvergenceWizardAnchor)
        {
            ids.Add(conv.AnchorId);
        }
        return ids;
    }

    /// <summary>The victory screen's plain account of who is gone, or "".</summary>
    private static string ConvergenceDepartureLine(GuildSaveData save, ConvergenceState conv)
    {
        if (save == null || conv == null)
        {
            return "";
        }
        List<string> gone = ConvergenceLeaving(save, conv);
        return gone.Count == 0
            ? ""
            : $"{ConvergenceNames(save, gone)} left the guild for the rest of this timeline. Their equipment is back in your stores.";
    }

    private static string ConvergenceNames(GuildSaveData save, List<string> ids)
    {
        var names = new List<string>();
        foreach (string id in ids)
        {
            names.Add(ConvergenceCompanionName(save, id));
        }
        return names.Count < 2
            ? string.Concat(names)
            : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[^1];
    }

    // ── The minutes ──────────────────────────────────────────────────────

    /// <summary>One line for every timeline that has closed, then this one.</summary>
    private static string ConvergenceRecap(GuildSaveData save)
    {
        var lines = new List<string>();
        foreach (LoopRecord past in save.Ledger?.LoopHistory ?? new List<LoopRecord>())
        {
            if (past != null)
            {
                lines.Add(ConvergenceRecapLine(past.Outcome, past.CycleNumber));
            }
        }
        lines.Add(ConvergenceRecapLine("current", save.Cycle.CycleNumber));
        lines.RemoveAll(string.IsNullOrEmpty);
        return string.Join("\n\n", lines);
    }

    private static string ConvergenceRecapLine(string outcome, int number) =>
        ConvergenceLine("recap", new Dictionary<string, string>
        {
            ["outcome"] = outcome ?? "",
            ["reading_ordinal"] = ConvergenceOrdinal(number),
        });

    /// <summary>"first" to "twelfth", then "13th", "21st", "22nd".</summary>
    private static string ConvergenceOrdinal(int n)
    {
        if (n >= 1 && n <= ConvergenceOrdinals.Length)
        {
            return ConvergenceOrdinals[n - 1];
        }
        int tens = n % 100;
        string suffix = tens is >= 11 and <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return n + suffix;
    }
}
