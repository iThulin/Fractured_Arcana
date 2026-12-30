using System.Collections.Generic;

// ============================================================
// CampusDevelopment.cs
//
// Purpose:        What the guild has put toward its campus projects:
//                 the pinned one, and what each has been paid,
//                 credited and proved. Kept on the ledger, so a
//                 project half paid for by one wizard is finished by
//                 the next.
// Layer:          Data
// Collaborators:  EternalLedger.cs (owns one), CampusProjects.cs and
//                 AcademyWakes.cs (the writers), CampusProjectAssert.cs
//                 (round trip)
// See:            docs/eternal_academy_v1.md sections 3 and 14
// ============================================================

/// <summary>Every campus project's permanent state. Additive: an older save reads it empty.</summary>
public class CampusDevelopment
{
    /// <summary>The project expeditions look for a lead on, or "". One at a time.</summary>
    public string PinnedProjectId = "";

    /// <summary>Progress by project id. A project nobody has touched has no entry.</summary>
    public Dictionary<string, ProjectProgress> Projects = new();

    // ── The Academy Wakes (section 14) ───────────────────────────────────
    /// <summary>True once the celebration page for all six landmarks has been shown.</summary>
    public bool CelebrationSeen = false;

    /// <summary>The names on the three empty chairs. A missing or empty one is left open.</summary>
    public List<string> Chairs = new();

    /// <summary>The saved doctrine layouts, each from building id to doctrine id. An empty one is
    /// free to save in.</summary>
    public List<Dictionary<string, string>> DoctrineLayouts = new();
}

/// <summary>One project's progress. Every amount is zero or more. The price is the frozen quote
/// once anything is paid or credited, so a later price rise never reaches a project under way.</summary>
public class ProjectProgress
{
    public int GoldPaid = 0;
    public int MaterialsPaid = 0;

    /// <summary>The price as it stood at the first payment or credit, -1 before that.</summary>
    public int QuotedGold = -1;
    public int QuotedMaterials = -1;

    /// <summary>The route that qualified the project, or "". Settled once.</summary>
    public string RouteId = "";
    public int CreditGold = 0;
    public int CreditMaterials = 0;

    /// <summary>What proved the route: timeline, party and event. Kept so it can be told later.</summary>
    public string EvidenceId = "";

    /// <summary>The courts that have endorsed it, for a route that needs more than one, by kingdom id. A
    /// bought one ends in ":paid". Kept from timeline to timeline.</summary>
    public List<string> Endorsements = new();

    /// <summary>The timelines it was started and finished in, 0 for neither yet.</summary>
    public int StartedTimeline = 0;
    public int CompletedTimeline = 0;
}
