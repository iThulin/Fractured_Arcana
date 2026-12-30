using System;
using System.Collections.Generic;

// ============================================================
// CampusProjectDefinition.cs
//
// Purpose:        A campus project as its JSON writes it: which
//                 building tier it raises, the routes that prove it,
//                 and the words its site and its contact use. Prices
//                 stay on the building tier.
// Layer:          Data
// Collaborators:  CampusProjects.cs (loads and checks them),
//                 ExpeditionManager.CampusProjects.cs (the site),
//                 CampusProjectCard.cs (the panel)
// See:            docs/eternal_academy_v1.md section 4,
//                 Data/CampusProjects/*.json
// ============================================================

/// <summary>One project. A building project names a building and a tier. A landmark project names a
/// landmark's flags and an encounter instead, and costs nothing.</summary>
public class CampusProjectDefinition
{
    public string Id = "";
    public string Name = "";
    public string RewardSummary = "";
    /// <summary>What it still needs, as the end of "You still need ...".</summary>
    public string Need = "";

    public string BuildingId = "";
    public int TargetTier = 0;
    public List<CampusProjectRoute> Routes = new();

    public string LandmarkId = "";
    /// <summary>The permanent flag that says the landmark is restored.</summary>
    public string RestoredFlag = "";
    /// <summary>The permanent flag that says what the field had to give has been found.</summary>
    public string EvidenceFlag = "";
    /// <summary>The authored encounter its site opens.</summary>
    public string EncounterId = "";

    public CampusProjectPage Site = new();
    public CampusProjectPage Accord = new();

    public bool IsLandmark => !string.IsNullOrEmpty(LandmarkId);

    public CampusProjectRoute Route(string id) => Routes.Find(r => r != null && r.Id == id);
}

/// <summary>One way to prove a project. Any one of them is enough.</summary>
public class CampusProjectRoute
{
    public string Id = "";
    /// <summary>One of the patterns CampusProjects knows: recovery, accord, demonstration.</summary>
    public string Pattern = "";
    public string Event = "";
    /// <summary>What it is worth: C cargo, D sponsorship, T a practical trial.</summary>
    public string Credit = "";

    /// <summary>Recovery: taking it starts a fight, and only a win puts it in the party's hands.</summary>
    public bool Guarded = false;
    /// <summary>Recovery: extra days the party is away once it is home.</summary>
    public int Days = 0;
    /// <summary>Accord: gold that buys the same access, with no credit.</summary>
    public int Fee = 0;
    /// <summary>Accord: the negotiation that decides it.</summary>
    public string Negotiation = "";
    /// <summary>Demonstration: the relief drill (ReliefDrill).</summary>
    public bool Drill = false;

    public string Summary = "";
    public string Label = "";
    public string FeeLabel = "";
    public string Carrying = "";
    public string Result = "";
}

/// <summary>The page a site or a contact opens.</summary>
public class CampusProjectPage
{
    /// <summary>The place in a sentence, "the accession cart".</summary>
    public string Name = "";
    public string Title = "";
    public string Body = "";
    public string Leave = "Leave";
    public string LeaveResult = "";
}
