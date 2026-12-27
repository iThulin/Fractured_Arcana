using System;
using System.Collections.Generic;

// ============================================================
// ConvergenceState.cs
//
// Purpose:        The finale's progress block: which phase the
//                 player is in, which path they committed to, and
//                 what the event has decided so far. Tier-2 state:
//                 it dies with the timeline, exactly like the rest
//                 of CycleState. The Convergence is a thing that
//                 happens TO a timeline, not a permanent record;
//                 what endures lands in EternalLedger.LoopHistory
//                 and MetaNarrativeFlags instead.
// Layer:          Data (save schema)
// Collaborators:  CycleState (owner), StrategicView (writes Phase
//                 and Outcome at the Conjunction gate),
//                 CampusScreen.BeginNextCycle (reads Outcome to
//                 archive the real LoopRecord), and the director,
//                 StrategicView.Convergence.cs (Step, Phase, Path).
// See:            docs/convergence_finale_spec_v1.md §2 (this
//                 block), §3 (the gate and outcome routing).
//
// Introduced with save schema v102. Older saves are not migrated:
// this project runs in dev mode and starts a new game per test
// (ruling, 2026-08-06), so the version stamp simply invalidates
// anything older. Revisit when saves become durable.
// ============================================================

/// <summary>The finale's live progress. Phase −1 means "not started", which is
/// what every save that has never opened the Anchorhold carries.</summary>
public class ConvergenceState
{
    /// <summary>−1 = not started; 1..5 = the phase the player is IN.</summary>
    public int Phase = -1;

    /// <summary>The finale step in progress (StrategicView.Convergence.cs): a chronicle step
    /// ("gathering", "commit") or a fight ("fight:fracture"). Written and saved before the
    /// step shows or its fight launches, so a reload resumes there. Empty before the first
    /// step (docs/convergence_finale_v3_siege.md).</summary>
    public string Step = "";

    /// <summary>The siege (docs/convergence_finale_v3_siege.md): the order the three fronts are
    /// fought in, by front id ("stair", "observatory", "door").</summary>
    public List<string> FrontOrder = new();

    /// <summary>Front id, then "held" or "lost". A front with a result is never fought again.</summary>
    public Dictionary<string, string> FrontResults = new();

    /// <summary>The step prefix of a wall fight: "fight:front_1" is the first front fought.</summary>
    public const string FrontFightPrefix = "fight:front_";

    /// <summary>The hall's first fight, where the Anchor is protected.</summary>
    public const string FractureFight = "fight:fracture";

    /// <summary>The breach itself: a different fight on each path.</summary>
    public const string ThresholdFight = "fight:threshold";

    /// <summary>The fight with Kassian, and the second one that only Synthesis has.</summary>
    public const string ReckoningFight = "fight:reckoning";
    public const string ReckoningSecondFight = "fight:reckoning_2";

    /// <summary>The fourth posting: the hall, where every fight after the walls is fought.</summary>
    public const string HallPosting = "hall";

    /// <summary>Who stands where (siege spec, section 3): a front id or <see cref="HallPosting"/>,
    /// then the companion ids posted there. Written by the posting screen. A place with no
    /// entry was never posted to, and its fight fields the ordinary party.</summary>
    public Dictionary<string, List<string>> Postings = new();

    /// <summary>The wizard's health carried from one finale fight to the next (siege spec,
    /// Attrition). -1 is unhurt: the next fight fields the wizard at full health.</summary>
    public int WizardHealth = -1;

    /// <summary>The wizard's maximum health when <see cref="WizardHealth"/> was recorded, for
    /// the lines that report it. -1 when nothing is carried.</summary>
    public int WizardMaxHealth = -1;

    /// <summary>Companion id, then the health they carry from the finale fights they have
    /// fought. No entry is unhurt. Anyone who fights twice keeps their damage (ruled
    /// 2026-12-14).</summary>
    public Dictionary<string, int> CompanionHealth = new();

    /// <summary>Survivors of a lost front who fell back to the hall and are not standing in
    /// the hall posting. The muster before the hall fights chooses among them.</summary>
    public List<string> FallenBack = new();

    /// <summary>Companions who went down in a finale fight. Out for the rest of it.</summary>
    public List<string> Downed = new();

    /// <summary>Front id, then the companion who led its posting when it was fought. Kept
    /// because a lost front's posting empties when its survivors fall back.</summary>
    public Dictionary<string, string> FrontHolders = new();

    /// <summary>Written by the fight as it ends, read once by the director when the scene
    /// comes back: companion id, then health, for everyone who left the fight standing. Null
    /// when the fight declared nothing. Kept with the fight's result until the director reads it
    /// (SceneMoment.cs).</summary>
    public static Dictionary<string, int> LastFightParty;

    /// <summary>Forget what the fights have cost: for a finale begun or fought afresh.</summary>
    public void ClearAttrition()
    {
        WizardHealth = -1;
        WizardMaxHealth = -1;
        CompanionHealth = new Dictionary<string, int>();
        FallenBack = new List<string>();
        Downed = new List<string>();
        FrontHolders = new Dictionary<string, string>();
    }

    /// <summary>The share of full health a companion starts at on the front fought third.</summary>
    public const int WoundedDefenderPercent = 60;

    /// <summary>The order the wall fight in progress is fought in (0 first, 2 third), or -1
    /// when no wall fight is in progress. Pressure rises with it (siege spec, S1).</summary>
    public int WallOrderNow()
    {
        if (!WallFightNow())
        {
            return -1;
        }
        return int.TryParse(Step.Substring(FrontFightPrefix.Length), out int n) ? n - 1 : -1;
    }

    /// <summary>True while a wall fight is in progress: one of the three fronts, not the hall.</summary>
    public bool WallFightNow()
    {
        string place = PostingPlaceNow();
        return place.Length > 0 && place != HallPosting;
    }

    /// <summary>The place the fight in progress is fought at: a front id, the hall, or "" when
    /// the step in progress is not a fight.</summary>
    public string PostingPlaceNow()
    {
        if (!InProgress || string.IsNullOrEmpty(Step) || !Step.StartsWith("fight:", StringComparison.Ordinal))
        {
            return "";
        }
        if (!Step.StartsWith(FrontFightPrefix, StringComparison.Ordinal))
        {
            return HallPosting;
        }
        bool numbered = int.TryParse(Step.Substring(FrontFightPrefix.Length), out int n);
        return numbered && FrontOrder != null && n >= 1 && n <= FrontOrder.Count ? FrontOrder[n - 1] : "";
    }

    /// <summary>The companion ids posted where the fight in progress is fought, or null when no
    /// finale fight is in progress or nobody was posted there through the posting screen.
    /// Read by CompanionRoster.RunRosterIds, the one accessor for who is on the field.</summary>
    public List<string> PostedNow()
    {
        string place = PostingPlaceNow();
        if (place.Length == 0 || Postings == null)
        {
            return null;
        }
        return Postings.TryGetValue(place, out List<string> ids) ? ids : null;
    }

    /// <summary>The seed the campus windows and the Corrupted columns are drawn from, fixed when
    /// the finale begins.</summary>
    public ulong SiegeSeed = 0;

    /// <summary>"", "Restoration", "Harness", "Synthesis". Committed at the end of
    /// Phase 1. NOTE the naming canon: the second path's code id is "Harness" (it
    /// is already baked into LoopRecord.ResolutionPath); its DISPLAY name is
    /// "Dominion". Never write "Dominion" into save data.</summary>
    public string Path = "";

    /// <summary>"", "Victory", "Defeat". Written only when the finale resolves.
    /// CampusScreen.BeginNextCycle reads this to archive a true LoopRecord
    /// instead of the hardcoded "ConvergenceDefeat" it used before v102.</summary>
    public string Outcome = "";

    /// <summary>Companion ids who disagree with the path: they lean another way and were below
    /// Trusted when the answer was given (CF3-9). They fight, and leave the guild after a
    /// victory. Null until the answer is given.</summary>
    public List<string> Dissenters = null;

    /// <summary>The seventh light (CF3-11): the companion who stays in the glass on
    /// Restoration, "wizard" when it is the player, "" until it is decided.</summary>
    public string AnchorId = "";

    /// <summary>Where the allied and coerced archmages stand (siege spec, section 6): a place as
    /// in <see cref="Postings"/>, then the archmage ids posted there. Kept apart from the
    /// companions, because an archmage takes no party slot and is not on the board.</summary>
    public Dictionary<string, List<string>> ArchmagePostings = new();

    /// <summary>One-use powers already used, by shard key or archmage id, and how many times
    /// (siege spec, section 6). What is left is worked out in ConvergencePowers.</summary>
    public Dictionary<string, int> PowersSpent = new();

    /// <summary>The powers used in the fight in progress, one entry for each use. The director
    /// adds them to <see cref="PowersSpent"/> when the fight counts, and drops them when it is
    /// to be fought again. Kept with a fight that is saved half way (SceneMoment.cs).</summary>
    public static List<string> UsedThisFight = new();

    /// <summary>Set once the co-conspirator's second-betrayal / redemption beat
    /// has played, so it cannot repeat across a mid-finale reload.</summary>
    public bool MirrorBeatPlayed = false;

    /// <summary>Per-phase combat results for the Aftermath recap
    /// ("won_clean", "won_bloodied", …).</summary>
    public Dictionary<int, string> PhaseResults = new();

    /// <summary>True once the finale has been entered at all, the state a
    /// mid-finale quit leaves behind. The Conjunction gate reads this (with an
    /// empty Outcome) to offer "Return to the Convergence" instead of the
    /// ordinary press-your-luck choice: once entered, the Convergence is the
    /// only thing left in that timeline.</summary>
    public bool InProgress => Phase >= 1 && string.IsNullOrEmpty(Outcome);

    /// <summary>True when the finale has resolved, either way.</summary>
    public bool Resolved => !string.IsNullOrEmpty(Outcome);
}
