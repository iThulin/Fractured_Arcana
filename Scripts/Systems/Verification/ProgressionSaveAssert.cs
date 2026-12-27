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

    /// <summary>The finale (docs/convergence_finale_v3_siege.md): the step in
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
        src.Convergence.CompanionHealth["brannoc_helm"] = 11;
        src.Convergence.FallenBack.Add("brannoc_helm");
        src.Convergence.Downed.Add("someone_down");
        src.Convergence.FrontHolders["stair"] = "brannoc_helm";
        src.Convergence.WizardHealth = 7;
        src.Convergence.WizardMaxHealth = 30;
        src.Convergence.Postings["stair"] = new System.Collections.Generic.List<string> { "brannoc_helm" };
        src.Convergence.Postings[ConvergenceState.HallPosting] = new System.Collections.Generic.List<string>();
        src.Convergence.Dissenters = new System.Collections.Generic.List<string> { "sable_voss" };
        src.Convergence.AnchorId = "wizard";
        src.Convergence.ArchmagePostings["stair"] = new System.Collections.Generic.List<string> { "hess", "namer" };
        src.Convergence.PowersSpent["primal"] = 2;
        src.Companions.Add(new Companion { Id = "gone_for_good", HasLeftGuild = true });
        ok &= Check(sb, "Convergence: nobody dissents and nobody is the anchor before the answer",
                    fresh.Convergence.Dissenters == null && fresh.Convergence.AnchorId == "");
        var rt = RoundTrip(src);
        ok &= Check(sb, "ConvergenceState.Dissenters", rt?.Convergence?.Dissenters != null
                    && rt.Convergence.Dissenters.Count == 1 && rt.Convergence.Dissenters[0] == "sable_voss");
        ok &= Check(sb, "ConvergenceState.ArchmagePostings", rt?.Convergence?.ArchmagePostings != null
                    && rt.Convergence.ArchmagePostings.TryGetValue("stair", out var archmages)
                    && archmages.Count == 2 && archmages[1] == "namer");
        ok &= Check(sb, "ConvergenceState.PowersSpent", rt?.Convergence?.PowersSpent != null
                    && rt.Convergence.PowersSpent.TryGetValue("primal", out int spent) && spent == 2);
        ok &= Check(sb, "ConvergenceState.AnchorId", rt?.Convergence != null && rt.Convergence.AnchorId == "wizard");
        ok &= Check(sb, "Companion.HasLeftGuild", rt?.Companions != null
                    && rt.Companions.Exists(c => c.Id == "gone_for_good" && c.HasLeftGuild));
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
        ok &= Check(sb, "Convergence: a new timeline carries no wizard health",
                    fresh.Convergence.WizardHealth == -1 && fresh.Convergence.WizardMaxHealth == -1);
        ok &= Check(sb, "ConvergenceState.WizardHealth", rt?.Convergence != null
                    && rt.Convergence.WizardHealth == 7 && rt.Convergence.WizardMaxHealth == 30);
        ok &= Check(sb, "ConvergenceState.CompanionHealth", rt?.Convergence?.CompanionHealth != null
                    && rt.Convergence.CompanionHealth.TryGetValue("brannoc_helm", out int carriedHealth) && carriedHealth == 11);
        ok &= Check(sb, "ConvergenceState.FallenBack", rt?.Convergence?.FallenBack != null
                    && rt.Convergence.FallenBack.Count == 1 && rt.Convergence.FallenBack[0] == "brannoc_helm");
        ok &= Check(sb, "ConvergenceState.Downed", rt?.Convergence?.Downed != null
                    && rt.Convergence.Downed.Count == 1 && rt.Convergence.Downed[0] == "someone_down");
        ok &= Check(sb, "ConvergenceState.FrontHolders", rt?.Convergence?.FrontHolders != null
                    && rt.Convergence.FrontHolders.TryGetValue("stair", out string heldBy) && heldBy == "brannoc_helm");
        ok &= Check(sb, "Convergence: a hall fight is not a wall fight",
                    rt?.Convergence != null && !rt.Convergence.WallFightNow() && rt.Convergence.WallOrderNow() == -1);
        ok &= Check(sb, "ConvergenceState.Postings", rt?.Convergence?.Postings != null
                    && rt.Convergence.Postings.TryGetValue("stair", out System.Collections.Generic.List<string> postedStair)
                    && postedStair != null && postedStair.Count == 1 && postedStair[0] == "brannoc_helm");
        if (rt?.Convergence != null)
        {
            // The hall fights field the hall posting, here an empty one: the wizard alone.
            ok &= Check(sb, "Postings: a hall fight reads the hall posting",
                        rt.Convergence.PostingPlaceNow() == ConvergenceState.HallPosting
                        && rt.Convergence.PostedNow() != null && rt.Convergence.PostedNow().Count == 0);
            // FrontOrder is door, stair, observatory: the second wall fight is the Long Stair.
            rt.Convergence.Step = ConvergenceState.FrontFightPrefix + "2";
            ok &= Check(sb, "Postings: a wall fight reads its own front, by the saved order",
                        rt.Convergence.PostingPlaceNow() == "stair" && rt.Convergence.WallFightNow()
                        && rt.Convergence.WallOrderNow() == 1
                        && rt.Convergence.PostedNow() != null && rt.Convergence.PostedNow().Count == 1);
            rt.Convergence.Step = ConvergenceState.FrontFightPrefix + "1";
            ok &= Check(sb, "Postings: a front nobody was posted to fields the ordinary party",
                        rt.Convergence.PostingPlaceNow() == "door" && rt.Convergence.PostedNow() == null);
            rt.Convergence.Step = "commit";
            ok &= Check(sb, "Postings: a panel step fields the ordinary party",
                        rt.Convergence.PostedNow() == null);
        }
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
