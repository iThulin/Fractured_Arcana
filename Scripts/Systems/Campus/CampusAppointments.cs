using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusAppointments.cs
//
// Purpose:        A companion at home helps one building project until
//                 the next new moon and takes some of its price off.
//                 What they did stays on the project with their name,
//                 so the hall remembers who raised it.
//
//                 Only one can help at a time, and only once for each
//                 tier. Nothing is paid until the moon turns, so letting
//                 them go early costs nothing.
// Layer:          System (campus)
// Collaborators:  CampusProjects.cs (what is owed), CycleState
//                 .Appointment, CampusDevelopment.cs (Helpers),
//                 CompanionWhereabouts.cs (Station.Appointed),
//                 CampusProjectCard.cs, StrategicView.cs (new moon)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Companions helping campus projects (see the file header). Stateless.</summary>
public static class CampusAppointments
{
    public const string Gold = "gold";
    public const string Materials = "materials";

    public const int GoldHelp = 20;
    public const int MaterialsHelp = 15;
    public const int FittingGold = 25;
    public const int FittingMaterials = 20;

    /// <summary>Who is helping what, and what they bring.</summary>
    public readonly record struct Appointment(string CompanionId, string ProjectId, string Kind);

    /// <summary>What a companion did for a project, as it is kept.</summary>
    public readonly record struct Helper(string CompanionId, string Name, string School, int Timeline, int Gold, int Materials);

    // ── Reads ────────────────────────────────────────────────────────────

    /// <summary>The appointment in force, or null. One that can no longer be kept (the companion is hurt or
    /// gone, the project is finished, paid or closed) is let go here, with nothing paid.</summary>
    public static Appointment? Current(GuildSaveData save)
    {
        string text = save?.Cycle?.Appointment ?? "";
        if (text == "")
        {
            return null;
        }
        string[] f = text.Split('|');
        if (f.Length == 3)
        {
            var a = new Appointment(f[0], f[1], f[2]);
            var def = CampusProjects.Get(a.ProjectId);
            if (NotFreeReason(save, Find(save, a.CompanionId)) == null && ClosedReason(save, def) == null && Worth(save, def, a.Kind, FittingGold, FittingMaterials) > 0)
            {
                return a;
            }
        }
        save.Cycle.Appointment = "";
        SaveManager.MarkDirty();
        return null;
    }

    /// <summary>This companion is helping a project now.</summary>
    public static bool IsAppointed(GuildSaveData save, string companionId)
        => Current(save) is { } a && a.CompanionId == companionId;

    /// <summary>What they are doing, for a list of people: "helping with Reading Rooms until the new moon".</summary>
    public static string Describe(GuildSaveData save)
        => Current(save) is { } a ? $"helping with {CampusProjects.Get(a.ProjectId).Name} until the next new moon" : "";

    /// <summary>Everyone who has helped a project, oldest first.</summary>
    public static List<Helper> Helpers(GuildSaveData save, string projectId)
    {
        var list = new List<Helper>();
        foreach (string text in CampusProjects.Progress(save, projectId).Helpers ?? new List<string>())
        {
            string[] f = (text ?? "").Split('|');
            if (f.Length == 6 && int.TryParse(f[3], out int timeline) && int.TryParse(f[4], out int gold) && int.TryParse(f[5], out int materials))
            {
                list.Add(new Helper(f[0], f[1], f[2], timeline, gold, materials));
            }
        }
        return list;
    }

    /// <summary>One line for each companion who helped raise this building, for its card.</summary>
    public static List<string> Remembered(GuildSaveData save, string buildingId)
    {
        var lines = new List<string>();
        foreach (var def in CampusProjects.All())
        {
            if (def.IsLandmark || def.BuildingId != buildingId)
            {
                continue;
            }
            foreach (var h in Helpers(save, def.Id))
            {
                lines.Add($"{h.Name} helped with {def.Name} in timeline {h.Timeline} and brought {(h.Gold > 0 ? $"{h.Gold} gold" : $"{h.Materials} materials")}.");
            }
        }
        return lines;
    }

    // ── Who fits ─────────────────────────────────────────────────────────

    /// <summary>The companion's background suits the building, so they bring more.</summary>
    public static bool Fits(Companion c, CampusProjectDefinition def)
    {
        if (c == null || def == null)
        {
            return false;
        }
        bool wizard = c.UnitClass is "Arcane" or "Wizard";
        return def.BuildingId switch
        {
            "arcane_library" or "scriptorum" or "scribes_tower" => wizard,
            "enchanters_workshop" or "teleport_sigil" or "dissolution_chamber" => c.Vocation is Vocations.Sapper or Vocations.Quartermaster,
            "training_grounds" or "grand_hall" => c.UnitClass is "Fighter" or "Ranger",
            "embassy" or "courier_station" => c.Vocation == Vocations.Courtier,
            "scrying_chambers" or "undercroft" => c.Vocation == Vocations.Scout,
            _ => BuildingDatabase.GetTemplate(def.BuildingId) is { IsSchoolSeat: true } seat && wizard
                 && string.Equals(seat.SchoolAffinity, c.School, StringComparison.OrdinalIgnoreCase),
        };
    }

    /// <summary>What they would bring, capped at what is still owed.</summary>
    public static int Worth(GuildSaveData save, Companion c, CampusProjectDefinition def, string kind)
        => Fits(c, def) ? Worth(save, def, kind, FittingGold, FittingMaterials) : Worth(save, def, kind, GoldHelp, MaterialsHelp);

    private static int Worth(GuildSaveData save, CampusProjectDefinition def, string kind, int gold, int materials)
    {
        var (owedGold, owedMaterials) = CampusProjects.Remaining(save, def);
        return kind switch
        {
            Gold => Math.Min(gold, owedGold),
            Materials => Math.Min(materials, owedMaterials),
            _ => 0,
        };
    }

    // ── Refusals ─────────────────────────────────────────────────────────

    /// <summary>Why nobody can be asked to help this project, or null.</summary>
    public static string ClosedReason(GuildSaveData save, CampusProjectDefinition def)
    {
        if (def == null || def.IsLandmark || !CampusProjects.IsOpen(save, def))
        {
            return "This project is not open.";
        }
        if (Helpers(save, def.Id).Count > 0)
        {
            return "A companion has already helped with this tier.";
        }
        var (gold, materials) = CampusProjects.Remaining(save, def);
        return gold + materials == 0 ? "Nothing is left to pay." : null;
    }

    /// <summary>Why this companion cannot help now, or null. Their own appointment does not count.</summary>
    public static string NotFreeReason(GuildSaveData save, Companion c)
    {
        if (save?.Cycle == null || c == null || !c.IsRecruited || c.IsPermadead || c.HasLeftGuild)
        {
            return "not with the guild";
        }
        if (c.IsInjured)
        {
            return "injured";
        }
        if (save.Cycle.Council?.Imprisoned?.Exists(i => i != null && i.CompanionId == c.Id) == true)
        {
            return "imprisoned";
        }
        if (save.Cycle.Council?.ActiveMissions?.Any(m => m != null && m.CompanionId == c.Id) == true)
        {
            return "on a court mission";
        }
        if (save.Cycle.World?.Pois?.Exists(p => p != null && p.Kind == PoiKind.SupplyCache && p.OverseerCompanionId == c.Id) == true)
        {
            return "overseeing a depot";
        }
        if (c.Posting == CompanionPosting.Field)
        {
            return "in a field party";
        }
        return c.Posting == CompanionPosting.Crew || save.ActivePartyCompanionIds?.Contains(c.Id) == true ? "in the castle crew" : null;
    }

    /// <summary>Why this appointment cannot be made, or null.</summary>
    public static string CannotAppointReason(GuildSaveData save, string projectId, string companionId, string kind)
    {
        var def = CampusProjects.Get(projectId);
        if (ClosedReason(save, def) is { } closed)
        {
            return closed;
        }
        if (Current(save) is { } a)
        {
            return $"{Find(save, a.CompanionId).Name} is already {Describe(save)}. One companion can help at a time.";
        }
        var c = Find(save, companionId);
        if (NotFreeReason(save, c) is { } away)
        {
            return $"{c?.Name ?? "That companion"} cannot help: {away}.";
        }
        return Worth(save, c, def, kind) > 0 ? null : kind == Gold ? "No more gold is owed." : "No more materials are owed.";
    }

    // ── Acts ─────────────────────────────────────────────────────────────

    /// <summary>Ask a companion to help until the next new moon. Returns what to say, or null when refused.</summary>
    public static string Appoint(GuildSaveData save, string projectId, string companionId, string kind)
    {
        if (CannotAppointReason(save, projectId, companionId, kind) != null)
        {
            return null;
        }
        save.Cycle.Appointment = $"{companionId}|{projectId}|{kind}";
        SaveManager.MarkDirty();
        return $"{Find(save, companionId).Name} is {Describe(save)}.";
    }

    /// <summary>Let the helper go. Nothing is paid and nothing is lost.</summary>
    public static string Release(GuildSaveData save)
    {
        if (Current(save) is not { } a)
        {
            return null;
        }
        save.Cycle.Appointment = "";
        SaveManager.MarkDirty();
        return $"{Find(save, a.CompanionId).Name} is free again. Nothing was paid.";
    }

    /// <summary>The new moon: what the helper brought is taken off the price, once. Returns the news line,
    /// or null when nobody was helping.</summary>
    public static string NewMoon(GuildSaveData save)
    {
        if (Current(save) is not { } a)
        {
            return null;
        }
        save.Cycle.Appointment = "";
        var def = CampusProjects.Get(a.ProjectId);
        var c = Find(save, a.CompanionId);
        int worth = Worth(save, c, def, a.Kind);
        CampusProjects.AddHelp(save, def, a.Kind == Gold ? worth : 0, a.Kind == Materials ? worth : 0,
            $"{c.Id}|{c.Name.Replace('|', ' ')}|{c.School}|{save.Cycle.CycleNumber}|{(a.Kind == Gold ? worth : 0)}|{(a.Kind == Materials ? worth : 0)}");
        return $"{c.Name} finished helping with {def.Name}. It costs {worth} {a.Kind} less, and they are free again.";
    }

    private static Companion Find(GuildSaveData save, string id)
        => save?.Cycle?.Companions?.Find(c => c != null && c.Id == id);
}
