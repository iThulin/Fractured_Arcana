using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusHonors.cs
//
// Purpose:        What the guild has earned to show, kept from timeline
//                 to timeline: a banner, pennants, trims, seams and
//                 companions' keepsakes, each at one building at most.
//                 They change no rule.
//
//                 Nothing pays them out at the moment they are earned,
//                 except the banner and the seams, which leave no other
//                 trace. The rest are found by Sweep in records the
//                 guild already keeps, so none can be missed or given
//                 twice.
// Layer:          System (campus)
// Collaborators:  CampusDevelopment.cs (Honors), Pinnacles.cs,
//                 EternalLedger (LoopHistory, RenownAnchors),
//                 CampusAppointments.cs (where a companion helped),
//                 CampusHonorSection.cs, CampusMonuments.cs (the look)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>The guild's honors and where they stand (see the file header). Stateless.</summary>
public static class CampusHonors
{
    public const string Banner = "banner";
    public const string Pennant = "pennant:";
    public const string Trim = "trim:";
    public const string Seam = "seam:";
    public const string Keepsake = "keepsake:";
    private const string Shard = "shard:";
    private const string ArcComplete = "ArcComplete";
    private const string Dormitory = "dormitory";

    /// <summary>The shards, in the order their plinths stand around the campus.</summary>
    public static readonly string[] Shards =
    {
        Pinnacles.Athenaeum, Pinnacles.Oathhall, Pinnacles.Ossuary, Pinnacles.StilledHour, Pinnacles.PatternFoundry, Pinnacles.Hearth,
    };

    /// <summary>What a keepsake can be. The first is what it is until you choose.</summary>
    public static readonly string[] Kinds = { "portrait", "manuscript", "tool", "memorial" };

    /// <summary>One honor. Timeline 0 is not known. Building is "" in the collection. Detail is what Title
    /// and the picture need: a realm's or a companion's name, or a school.</summary>
    public readonly record struct Honor(string Key, int Timeline, string Building, string Kind, string Detail);

    private static Dictionary<string, string> Store(GuildSaveData save) => save.Ledger.Campus.Honors ??= new Dictionary<string, string>();

    private static Honor Read(string key, string text)
    {
        string[] f = (text ?? "").Split('|');
        return new Honor(key, f.Length > 0 && int.TryParse(f[0], out int t) ? t : 0, f.ElementAtOrDefault(1) ?? "", f.ElementAtOrDefault(2) ?? "", f.ElementAtOrDefault(3) ?? "");
    }

    private static void Write(GuildSaveData save, Honor h)
    {
        Store(save)[h.Key] = $"{h.Timeline}|{h.Building}|{h.Kind}|{h.Detail.Replace('|', ' ')}";
        SaveManager.MarkDirty();
    }

    // ── Reads ────────────────────────────────────────────────────────────

    /// <summary>Everything that can stand at a building, in key order. The shards' plinths are not in it.</summary>
    public static List<Honor> All(GuildSaveData save)
        => save?.Ledger?.Campus?.Honors == null ? new List<Honor>()
           : save.Ledger.Campus.Honors.Where(h => !h.Key.StartsWith(Shard, StringComparison.Ordinal))
                 .OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => Read(h.Key, h.Value)).ToList();

    /// <summary>What stands at this building, or null.</summary>
    public static Honor? At(GuildSaveData save, string buildingId)
        => All(save).Where(h => h.Building == buildingId).Select(h => (Honor?)h).FirstOrDefault();

    /// <summary>The timeline a shard was won in, 0 when it is not known.</summary>
    public static int ShardTimeline(GuildSaveData save, string shard)
        => save?.Ledger?.Campus?.Honors?.GetValueOrDefault(Shard + shard) is { } text ? Read(shard, text).Timeline : 0;

    public static string Title(Honor h)
    {
        if (h.Key.StartsWith(Pennant, StringComparison.Ordinal))
        {
            return $"Pennant of {h.Detail}";
        }
        if (h.Key.StartsWith(Trim, StringComparison.Ordinal))
        {
            return $"{h.Detail} trim";
        }
        if (h.Key.StartsWith(Seam, StringComparison.Ordinal))
        {
            return $"Mended seam, {BuildingDatabase.GetTemplate(h.Detail)?.Name ?? h.Detail}";
        }
        return h.Key.StartsWith(Keepsake, StringComparison.Ordinal) ? $"{h.Detail}'s {h.Kind}" : "Guild banner";
    }

    /// <summary>What it was given for, and when.</summary>
    public static string Reason(Honor h)
    {
        string why = h.Key.StartsWith(Pennant, StringComparison.Ordinal) ? "Its court became your ally"
                   : h.Key.StartsWith(Trim, StringComparison.Ordinal) ? "For your first tier 3 building as a wizard of this school,"
                   : h.Key.StartsWith(Seam, StringComparison.Ordinal) ? "It was damaged in an attack and still stood"
                   : h.Key.StartsWith(Keepsake, StringComparison.Ordinal) ? "Their own story was finished"
                   : "For your first expedition to come home,";
        return $"{why} {When(h.Timeline)}.";
    }

    public static string When(int timeline) => timeline > 0 ? $"in timeline {timeline}" : "in a timeline that was not recorded";

    /// <summary>How an ended timeline reads on its tablet.</summary>
    public static string Tablet(LoopRecord r)
        => $"Timeline {r.CycleNumber}, {(string.IsNullOrEmpty(r.School) ? "no school" : r.School)}: " + r.Outcome switch
        {
            "Victory" => "won" + (string.IsNullOrEmpty(r.ResolutionPath) ? "." : $" by {r.ResolutionPath}."),
            "ConvergenceDefeat" => "lost at the Convergence.",
            "WizardFallen" => "the wizard fell.",
            _ => "given up.",
        };

    /// <summary>Buildings that can hold an honor: every one that stands.</summary>
    public static List<BuildingSaveData> Places(GuildSaveData save)
        => save.Buildings.Where(b => b.Tier > 0 && b.IsPlaced).OrderBy(b => b.Name, StringComparer.Ordinal).ToList();

    // ── Earning ──────────────────────────────────────────────────────────

    /// <summary>Give an honor once. It goes to its own place when that stands empty, else to the collection.</summary>
    private static void Earn(GuildSaveData save, string key, int timeline, string place, string kind = "", string detail = "")
    {
        if (Store(save).ContainsKey(key))
        {
            return;
        }
        bool free = CampusBuildings.Find(save, place) is { Tier: > 0, IsPlaced: true } && At(save, place) == null;
        Write(save, new Honor(key, timeline, free ? place : "", kind, detail));
    }

    private static int Now(GuildSaveData save) => save.Cycle?.CycleNumber ?? 0;

    /// <summary>A party came home.</summary>
    public static void CameHome(GuildSaveData save)
    {
        if (save?.Ledger?.Campus != null)
        {
            Earn(save, Banner, Now(save), Charters.GrandHallId);
        }
    }

    /// <summary>An attack damaged this building and it still stands.</summary>
    public static void Survived(GuildSaveData save, string buildingId)
    {
        if (save?.Ledger?.Campus != null)
        {
            Earn(save, Seam + buildingId, Now(save), buildingId, "", buildingId);
        }
    }

    /// <summary>Give everything the guild's records say it is owed. Safe to call any time.
    /// <paramref name="loading"/>: a shard found now may be from any timeline, so none is written down.</summary>
    public static void Sweep(GuildSaveData save, bool loading = false)
    {
        if (save?.Ledger?.Campus == null)
        {
            return;
        }
        foreach (string shard in Shards)
        {
            if (Pinnacles.Has(save, shard))
            {
                Earn(save, Shard + shard, loading ? 0 : Now(save), "");
            }
        }
        foreach (string kingdomId in save.Cycle?.Council?.Courts?.Keys.ToList() ?? new List<string>())
        {
            if (CouncilQueries.StanceFor(save.Cycle, kingdomId) == KingdomStance.Allied && save.Cycle.Kingdoms?.GetValueOrDefault(kingdomId) is { } realm)
            {
                Earn(save, Pennant + kingdomId, Now(save), "embassy", "", realm.DisplayName);
            }
        }
        // Oldest first, so a school's trim goes to its first building.
        foreach (var def in CampusProjects.All().Where(d => !d.IsLandmark && d.TargetTier >= 3)
                     .OrderBy(d => CampusProjects.Progress(save, d.Id).CompletedTimeline).ThenBy(d => d.Id, StringComparer.Ordinal))
        {
            int timeline = CampusProjects.Progress(save, def.Id).CompletedTimeline;
            string school = timeline <= 0 ? "" : timeline == Now(save) ? save.Cycle.SelectedSchool
                          : save.Ledger.LoopHistory?.Find(r => r?.CycleNumber == timeline)?.School ?? "";
            if (!string.IsNullOrEmpty(school))
            {
                Earn(save, Trim + school, timeline, def.BuildingId, "", school);
            }
        }
        foreach (var anchor in save.Ledger.RenownAnchors ?? new List<RenownAnchor>())
        {
            if (anchor?.MilestoneId == ArcComplete)
            {
                string name = save.Companions?.Find(c => c?.Id == anchor.SubjectId)?.Name ?? anchor.SubjectId;
                Earn(save, Keepsake + anchor.SubjectId, anchor.CycleAnchored, HelpedAt(save, anchor.SubjectId), Kinds[0], name);
            }
        }
    }

    /// <summary>The first building this companion helped raise, or the Dormitory.</summary>
    private static string HelpedAt(GuildSaveData save, string companionId)
        => CampusProjects.All().Where(d => !d.IsLandmark && CampusAppointments.Helpers(save, d.Id).Exists(h => h.CompanionId == companionId))
            .OrderBy(d => CampusAppointments.Helpers(save, d.Id)[0].Timeline).Select(d => d.BuildingId).FirstOrDefault() ?? Dormitory;

    // ── Placing ──────────────────────────────────────────────────────────

    /// <summary>Stand an honor at a building, or put it away with "". What stood there goes back to the
    /// collection. Returns what to say, or null when it is not the guild's or the building does not stand.</summary>
    public static string Place(GuildSaveData save, string key, string buildingId)
    {
        if (save?.Ledger?.Campus == null || !Store(save).TryGetValue(key, out string text)
            || buildingId != "" && !Places(save).Exists(b => b.Id == buildingId))
        {
            return null;
        }
        string back = "";
        if (buildingId != "" && At(save, buildingId) is { } there && there.Key != key)
        {
            Write(save, there with { Building = "" });
            back = $" {Title(there)} goes back to your collection.";
        }
        var h = Read(key, text) with { Building = buildingId };
        Write(save, h);
        return buildingId == "" ? $"{Title(h)} is in your collection."
             : $"{Title(h)} stands at {BuildingDatabase.GetTemplate(buildingId)?.Name ?? buildingId}.{back}";
    }

    /// <summary>Choose what a companion's keepsake is.</summary>
    public static bool SetKind(GuildSaveData save, string key, string kind)
    {
        if (save?.Ledger?.Campus == null || !key.StartsWith(Keepsake, StringComparison.Ordinal) || Array.IndexOf(Kinds, kind) < 0
            || !Store(save).TryGetValue(key, out string text))
        {
            return false;
        }
        Write(save, Read(key, text) with { Kind = kind });
        return true;
    }
}
