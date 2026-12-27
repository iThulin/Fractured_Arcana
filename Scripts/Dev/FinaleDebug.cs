using Godot;
using System.Collections.Generic;

// ============================================================
// FinaleDebug.cs
//
// Purpose:        Debug levers for the Convergence: make the finale
//                 reachable from any save, land on a chosen step, set
//                 the walls' results, hold all six shards, and reset.
//                 Every lever saves; the Debug Tools panel then opens
//                 the strategic map, where the gate offers the finale.
// Layer:          Dev
// Collaborators:  DebugToolsPanel.cs (the buttons), StrategicDebug.cs
//                 (ResolveAllSeats, ForceConjunction),
//                 ConvergenceState.cs, StrategicView.Convergence.cs
//                 (the director that reads Step), Pinnacles.cs
// See:            docs/convergence_finale_v3_siege.md
// ============================================================

public static class FinaleDebug
{
    private static readonly string[] Fronts = { "stair", "observatory", "door" };

    private static readonly string[] ShardKeys =
    {
        Pinnacles.Athenaeum, Pinnacles.Oathhall, Pinnacles.Ossuary,
        Pinnacles.StilledHour, Pinnacles.PatternFoundry, Pinnacles.Hearth,
    };

    /// <summary>Every seat answered and the Conjunction reached, so the gate offers the finale
    /// on the next strategic-map load. False when no game is loaded.</summary>
    public static bool MakeReachable()
    {
        var cycle = SaveManager.ActiveSave?.Cycle;
        if (cycle?.Campaign == null || cycle.Calendar == null)
        {
            GD.Print("[FinaleDebug] No active game. Load or start one first.");
            return false;
        }
        StrategicDebug.ResolveAllSeats();
        StrategicDebug.ForceConjunction();
        return true;
    }

    /// <summary>Put the finale back to "not started" and open its gate: the next map load
    /// offers "Begin the Final Battle" from the first panel.</summary>
    public static bool Restart()
    {
        if (!MakeReachable())
        {
            return false;
        }
        var save = SaveManager.ActiveSave;
        save.Cycle.Convergence = new ConvergenceState();
        ClearPathFlags(save);
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        GD.Print("[FinaleDebug] The finale is reset. The gate offers it from the start.");
        return true;
    }

    /// <summary>Land the finale on <paramref name="step"/>: the next map load shows the gate's
    /// "Return to the Final Battle", which resumes there. A step after the answer needs a path,
    /// so one is set when none is (Dominion, the path built first).</summary>
    public static bool JumpTo(string step)
    {
        if (!MakeReachable())
        {
            return false;
        }
        var save = SaveManager.ActiveSave;
        var conv = save.Cycle.Convergence ??= new ConvergenceState();
        conv.Outcome = "";
        conv.Phase = 1;
        conv.Step = step ?? "";

        if (step == "walls")
        {
            conv.FrontResults = new Dictionary<string, string>();   // the walls are fought afresh
            conv.Postings = new Dictionary<string, List<string>>();  // and posted afresh
            conv.ArchmagePostings = new Dictionary<string, List<string>>();
            conv.PowersSpent = new Dictionary<string, int>();        // with every power unused
            conv.ClearAttrition();                                   // and nobody has been hurt yet
        }
        if (string.IsNullOrEmpty(conv.Path))
        {
            ClearPathFlags(save);
            conv.Path = "Harness";
            conv.Dissenters = null;
            conv.AnchorId = "";
            save.Cycle.SetFlag("convergence_path_harness");
        }
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        GD.Print($"[FinaleDebug] The finale waits at '{conv.Step}' on the {conv.Path} path. "
                 + "Open the strategic map and choose Return to the Final Battle.");
        return true;
    }

    /// <summary>Decide all three fronts at once ("held" or "lost") and land on the East Doors,
    /// so the Fracture can be played against either result without fighting the walls.</summary>
    public static bool DecideFronts(string result)
    {
        if (!JumpTo("fracture"))
        {
            return false;
        }
        var conv = SaveManager.ActiveSave.Cycle.Convergence;
        conv.FrontResults = new Dictionary<string, string>();
        foreach (string front in Fronts)
        {
            conv.FrontResults[front] = result;
        }
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        GD.Print($"[FinaleDebug] All three fronts are {result}.");
        return true;
    }

    /// <summary>Hold all six shards for this timeline only, so the Restoration answer is
    /// offered. The flags are the timeline's, not the ledger's: the next timeline has not got
    /// them. While they stand, the six pinnacles read as raised.</summary>
    public static bool HoldAllShards()
    {
        var cycle = SaveManager.ActiveSave?.Cycle;
        if (cycle == null)
        {
            GD.Print("[FinaleDebug] No active game. Load or start one first.");
            return false;
        }
        foreach (string key in ShardKeys)
        {
            cycle.SetFlag($"fragment_{key}_collected");
        }
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        GD.Print("[FinaleDebug] All six shards are held for this timeline.");
        return true;
    }

    private static void ClearPathFlags(GuildSaveData save)
    {
        var flags = save?.Cycle?.WorldFlags;
        if (flags == null)
        {
            return;
        }
        flags.Remove("convergence_path_restoration");
        flags.Remove("convergence_path_harness");
        flags.Remove("convergence_path_synthesis");
    }
}
