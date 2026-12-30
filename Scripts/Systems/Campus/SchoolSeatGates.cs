using System;
using System.Collections.Generic;

// ============================================================
// SchoolSeatGates.cs
//
// Purpose:        What a guild must have done to raise a school seat's
//                 second and third tier. Six schools ask for facets of
//                 their own fragment. The Druid asks for the Infirmary,
//                 then for Hess's facet. The Adept asks for facets of
//                 any schools. What the Druid has to do on an expedition
//                 is an ordinary project deed (CampusMilestones).
// Layer:          Systems (campus)
// Collaborators:  Facets.cs, CampusLandmarkServices.cs (the Infirmary),
//                 CampusConstruction.cs and CampusProjects.cs (ask
//                 here), CampusSeatPanel.cs (shows the count)
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

/// <summary>The gates of the school seats' later tiers. Stateless.</summary>
public static class SchoolSeatGates
{
    public const string Druid = "Druid";
    public const string Adept = "Adept";
    private const int AdeptSchools = 3;

    /// <summary>Facets a tier needs, 0 when it asks for something else.</summary>
    public static int FacetsNeeded(string school, int tier) => tier switch
    {
        2 when school == Adept => 3,
        3 when school == Adept => 8,
        2 when school != Druid => 3,
        3 when school != Druid => 5,
        _ => 0,
    };

    /// <summary>What is missing, as the end of "You still need ...", or null when the gate is open.</summary>
    public static string Missing(GuildSaveData save, string school, int tier)
    {
        if (school == Druid)
        {
            return tier switch
            {
                2 when !CampusLandmarkServices.Open(save, CampusLandmarkServices.Infirmary) => "the Infirmary restored",
                3 when !Facets.Has(save, Druid, Facets.Seat) => "the Druid facet, which you get by resolving the Druid archmage",
                _ => null,
            };
        }
        int needed = FacetsNeeded(school, tier);
        int held = Facets.Count(save, school);
        if (held < needed)
        {
            string whose = school == Adept ? "facets of any school" : $"{school} facets";
            return $"{needed} {whose} (you have {held})";
        }
        if (school == Adept && tier == 3 && SchoolsWithFacets(save) is var schools && schools < AdeptSchools)
        {
            return $"facets from {AdeptSchools} different schools (you have {schools})";
        }
        return null;
    }

    private static int SchoolsWithFacets(GuildSaveData save)
    {
        var schools = new HashSet<string>(StringComparer.Ordinal);
        foreach (string flag in save?.Ledger?.MetaNarrativeFlags ?? new())
        {
            string[] parts = flag?.Split('_') ?? Array.Empty<string>();
            if (parts.Length == 3 && parts[0] == "facet")
            {
                schools.Add(parts[1]);
            }
        }
        return schools.Count;
    }
}
