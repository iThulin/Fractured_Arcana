using Godot;
using System.Text;
using System.Text.Json;

// ============================================================
// ProgressionSaveAssert.cs
//
// Purpose:        Round-trip assertion for the progression save-adjacent
//                 structs added outside the council layer. The same
//                 save-file-paranoia rule CouncilSaveAssert enforces, applied
//                 to the card-progression structs. Each is built with
//                 distinctive non-default values, pushed through the EXACT
//                 serializer the save uses (SaveManager.JsonOptions), read
//                 back, and compared field-by-field. A dropped or renamed
//                 field flips the comparison and is reported loudly.
//
//                 Covers:
//                   - CardCommission (the §8 pity-timer in-flight entry)
//
// Layer:          System (debug / verification)
// Collaborators:  SaveManager.cs (JsonOptions, the real path),
//                 EternalLedger.cs (CardCommission)
// See:            docs/progression_card_acquisition_v1.md §8; save-file-paranoia
//                 rule (every save-adjacent struct asserted before ship)
//
// Usage: wired to the CampusGuildPanel debug panel ("Assert Round-Trips"),
//        or call directly: ProgressionSaveAssert.AssertAll();
// ============================================================

public static class ProgressionSaveAssert
{
    /// <summary>Run every progression round-trip assertion. Prints a PASS/FAIL
    /// report and PushErrors on any failure. Returns true only if all passed.</summary>
    public static bool AssertAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== PROGRESSION SAVE ROUND-TRIP ASSERTIONS ===");

        bool ok = AssertCardCommission(sb);
        ok &= AssertAnchors(sb);
        ok &= AssertConvergence(sb);

        sb.AppendLine(ok
            ? "RESULT: ALL PASSED. Progression save-adjacent structs round-trip clean."
            : "RESULT: FAILURES ABOVE. A field is being dropped or renamed.");
        GD.Print(sb.ToString());

        if (!ok)
            GD.PushError("[ProgressionSaveAssert] Round-trip assertion FAILED. See Output panel.");

        return ok;
    }

    /// <summary>Anchors (docs/timeline_loss_anchors_v1.md): the cycle's two fields.</summary>
    private static bool AssertAnchors(StringBuilder sb)
    {
        var fresh = new CycleState();
        bool ok = Check(sb, "Anchors: a new timeline has spent none and is not lost",
                        fresh.AnchorsSpent == 0 && !fresh.TimelineLost);
        var rt = RoundTrip(new CycleState { AnchorsSpent = 2, TimelineLost = true });
        ok &= Check(sb, "CycleState.AnchorsSpent", rt != null && rt.AnchorsSpent == 2);
        ok &= Check(sb, "CycleState.TimelineLost", rt != null && rt.TimelineLost);
        ok &= Check(sb, "Anchors: the base is within the cap",
                    TimelineAnchors.BaseAnchors >= 1 && TimelineAnchors.BaseAnchors <= TimelineAnchors.MaxAnchors);
        sb.AppendLine(ok ? "  Anchors: PASS" : "  Anchors: FAIL");
        return ok;
    }

    /// <summary>The finale (docs/convergence_finale_spec_v2.md, section 4.1): the step in
    /// progress, with the path and phase it resumes under.</summary>
    private static bool AssertConvergence(StringBuilder sb)
    {
        var fresh = new CycleState();
        bool ok = Check(sb, "Convergence: a new timeline has not begun the finale",
                        fresh.Convergence != null && fresh.Convergence.Step == "" && !fresh.Convergence.InProgress);
        var src = new CycleState();
        src.Convergence.Phase = 3;
        src.Convergence.Step = "fight:threshold";
        src.Convergence.Path = "Harness";
        src.Convergence.FrontOrder = new System.Collections.Generic.List<string> { "door", "stair", "observatory" };
        src.Convergence.FrontResults["stair"] = "lost";
        src.Convergence.SiegeSeed = 0xFEDCBA9876543210UL;
        var rt = RoundTrip(src);
        ok &= Check(sb, "ConvergenceState.Step", rt?.Convergence != null && rt.Convergence.Step == "fight:threshold");
        ok &= Check(sb, "ConvergenceState.Phase", rt?.Convergence != null && rt.Convergence.Phase == 3);
        ok &= Check(sb, "ConvergenceState.Path", rt?.Convergence != null && rt.Convergence.Path == "Harness");
        ok &= Check(sb, "ConvergenceState.FrontOrder", rt?.Convergence?.FrontOrder != null
                    && rt.Convergence.FrontOrder.Count == 3 && rt.Convergence.FrontOrder[0] == "door");
        ok &= Check(sb, "ConvergenceState.FrontResults", rt?.Convergence?.FrontResults != null
                    && rt.Convergence.FrontResults.TryGetValue("stair", out string frontResult) && frontResult == "lost");
        ok &= Check(sb, "ConvergenceState.SiegeSeed", rt?.Convergence != null
                    && rt.Convergence.SiegeSeed == 0xFEDCBA9876543210UL);
        ok &= Check(sb, "Convergence: a step in progress reads as in progress",
                    rt?.Convergence != null && rt.Convergence.InProgress);
        sb.AppendLine(ok ? "  Convergence: PASS" : "  Convergence: FAIL");
        return ok;
    }

    private static bool AssertCardCommission(StringBuilder sb)
    {
        var src = new CardCommission
        {
            BlueprintId = "elementalist:Cinderfall|Emberguard",
            LunationsRemaining = 2,
            GoldPaid = 250,
        };
        var rt = RoundTrip(src);

        bool ok = rt != null;
        if (rt != null)
        {
            ok &= Check(sb, "CardCommission.BlueprintId", rt.BlueprintId == src.BlueprintId);
            ok &= Check(sb, "CardCommission.LunationsRemaining",
                rt.LunationsRemaining == src.LunationsRemaining);
            ok &= Check(sb, "CardCommission.GoldPaid", rt.GoldPaid == src.GoldPaid);
        }
        else
        {
            sb.AppendLine("    FAIL: CardCommission deserialized to null.");
        }

        sb.AppendLine(ok ? "  CardCommission: PASS" : "  CardCommission: FAIL");
        return ok;
    }

    // ── Helpers (mirror CouncilSaveAssert: same serializer, same contract) ──

    private static T RoundTrip<T>(T obj)
    {
        string json = JsonSerializer.Serialize(obj, SaveManager.JsonOptions);
        return JsonSerializer.Deserialize<T>(json, SaveManager.JsonOptions);
    }

    private static bool Check(StringBuilder sb, string field, bool equal)
    {
        if (!equal)
            sb.AppendLine($"    FAIL: {field} did not survive the round-trip.");
        return equal;
    }
}
