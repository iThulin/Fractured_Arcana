using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CampusProjects.cs
//
// Purpose:        The rules of a campus project: what it still costs,
//                 what proves it, what a proof is worth, and when it
//                 may be finished. Every screen and the field go
//                 through here, so none has a rule of its own.
//
//                 A building project is paid in deposits that cannot
//                 be taken back, is proved by any one of its routes,
//                 and is finished for nothing once both are done and
//                 the building stands undamaged. What was paid and
//                 proved is on the ledger and outlives the timeline.
//
//                 A proof found in the field is a claim until the
//                 party comes home. It is settled in the same save as
//                 the expedition's spoils, or lost with them.
// Layer:          Systems (campus)
// Collaborators:  CampusDevelopment.cs (the state),
//                 CampusProjectDefinition.cs (the data),
//                 CampusFunds.cs (which money may pay),
//                 CampusConstruction.cs (raises the tier),
//                 ExpeditionManager.CampusProjects.cs (sites, claims),
//                 CampusMilestones.cs (proof from ordinary play),
//                 ReliefDrill.cs, CampusProjectCard.cs
// See:            docs/eternal_academy_v1.md
// ============================================================

/// <summary>Campus project rules (see the file header). Stateless but for the definitions read once.</summary>
public static class CampusProjects
{
    public const string Folder = "res://Data/CampusProjects";

    public const string PatternRecovery = "recovery";
    public const string PatternProtection = "protection";
    public const string PatternAccord = "accord";
    public const string PatternDemonstration = "demonstration";

    public const string ClaimHeld = "held";
    private const string ClaimStaked = "staked:";

    private static List<CampusProjectDefinition> _all;

    // ── Definitions ──────────────────────────────────────────────────────

    public static List<CampusProjectDefinition> All()
    {
        if (_all != null)
        {
            return _all;
        }
        var list = new List<CampusProjectDefinition>();
        foreach (string file in JsonData.Files(Folder, "CampusProjects", sorted: true))
        {
            var def = JsonData.Read<CampusProjectDefinition>($"{Folder}/{file}", "CampusProjects");
            if (def == null)
            {
                continue;
            }
            string fault = Fault(def, list);
            if (fault != null)
            {
                GD.PushError($"[CampusProjects] {file}: {fault} The project is left out.");
                continue;
            }
            list.Add(def);
        }
        _all = list;
        return _all;
    }

    /// <summary>What is wrong with a definition, or null. A project that could never be finished must
    /// not load, because its building tier could then never be raised.</summary>
    public static string Fault(CampusProjectDefinition def, List<CampusProjectDefinition> others = null)
    {
        if (string.IsNullOrEmpty(def.Id) || string.IsNullOrEmpty(def.Name))
        {
            return "It needs an id and a name.";
        }
        if (others != null && others.Exists(o => o.Id == def.Id))
        {
            return $"The id '{def.Id}' is used twice.";
        }
        if (def.IsLandmark)
        {
            return string.IsNullOrEmpty(def.RestoredFlag) || string.IsNullOrEmpty(def.EvidenceFlag)
                   || string.IsNullOrEmpty(def.EncounterId)
                ? "A landmark project needs its two flags and its encounter." : null;
        }
        var tier = BuildingDatabase.GetTemplate(def.BuildingId)?.Tiers.Find(t => t.Tier == def.TargetTier);
        if (tier == null)
        {
            return $"Building '{def.BuildingId}' has no tier {def.TargetTier}.";
        }
        if (tier.ProjectId != def.Id)
        {
            return $"Building '{def.BuildingId}' tier {def.TargetTier} does not name it.";
        }
        if (def.Routes.Count == 0 && !IsSeat(def))
        {
            return "It has no route.";
        }
        foreach (var r in def.Routes)
        {
            string fault = r.Pattern switch
            {
                PatternRecovery when string.IsNullOrEmpty(r.Label) || string.IsNullOrEmpty(def.Site.Body) => "needs a label and a site page.",
                PatternProtection when string.IsNullOrEmpty(r.Label) || string.IsNullOrEmpty(def.Site.Body) || r.Rounds <= 0 => "needs a label, a site page and a number of rounds.",
                PatternProtection when r.Ward != "" && !UnitRegistry.TryResolveId(r.Ward, out _) => $"protects the unknown unit '{r.Ward}'.",
                PatternAccord when string.IsNullOrEmpty(r.Negotiation) || string.IsNullOrEmpty(def.Accord.Body) => "needs a negotiation and a contact page.",
                PatternDemonstration when !r.Drill && !CampusMilestones.IsKnown(r.Event) => "names nothing to demonstrate.",
                PatternRecovery or PatternProtection or PatternAccord or PatternDemonstration => null,
                _ => $"has the unknown pattern '{r.Pattern}'.",
            };
            if (fault == null && CreditCap(r.Credit, def.TargetTier) == (0, 0))
            {
                fault = $"has the unknown credit '{r.Credit}'.";
            }
            if (fault != null)
            {
                return $"Route '{r.Id}' {fault}";
            }
        }
        return null;
    }

    public static CampusProjectDefinition Get(string projectId)
        => string.IsNullOrEmpty(projectId) ? null : All().Find(p => p.Id == projectId);

    /// <summary>The project that raises this building's next tier, or null when that tier is bought
    /// outright, there is none, or the building is a ruin.</summary>
    public static CampusProjectDefinition NextFor(GuildSaveData save, string buildingId)
    {
        var bs = CampusBuildings.Find(save, buildingId);
        if (bs == null || bs.Tier <= 0)
        {
            return null;
        }
        var tier = BuildingDatabase.GetTemplate(buildingId)?.Tiers.Find(t => t.Tier == bs.Tier + 1);
        return tier == null ? null : Get(tier.ProjectId);
    }

    // ── Reads ────────────────────────────────────────────────────────────

    private static readonly ProjectProgress _untouched = new();

    /// <summary>A project's progress to read. Never write to it: a project nobody has touched has no
    /// entry and reads as an empty one.</summary>
    public static ProjectProgress Progress(GuildSaveData save, string projectId)
        => save?.Ledger?.Campus?.Projects != null && save.Ledger.Campus.Projects.TryGetValue(projectId, out var p) && p != null
            ? p : _untouched;

    private static ProjectProgress Touch(GuildSaveData save, CampusProjectDefinition def)
    {
        save.Ledger.Campus ??= new CampusDevelopment();
        save.Ledger.Campus.Projects ??= new Dictionary<string, ProjectProgress>();
        if (!save.Ledger.Campus.Projects.TryGetValue(def.Id, out var p) || p == null)
        {
            p = new ProjectProgress();
            save.Ledger.Campus.Projects[def.Id] = p;
        }
        if (p.QuotedGold < 0)
        {
            var (gold, materials) = Price(save, def);
            p.QuotedGold = gold;
            p.QuotedMaterials = materials;
            p.StartedTimeline = save.Cycle?.CycleNumber ?? 0;
        }
        return p;
    }

    /// <summary>The whole price: the frozen quote once started, else the building tier's.</summary>
    public static (int gold, int materials) Price(GuildSaveData save, CampusProjectDefinition def)
    {
        if (def == null || def.IsLandmark)
        {
            return (0, 0);
        }
        var p = Progress(save, def.Id);
        if (p.QuotedGold >= 0)
        {
            return (p.QuotedGold, p.QuotedMaterials);
        }
        var tier = BuildingDatabase.GetTemplate(def.BuildingId)?.Tiers.Find(t => t.Tier == def.TargetTier);
        return tier == null ? (0, 0) : (tier.GoldCost, tier.EffectiveMaterialsCost);
    }

    /// <summary>What is still owed.</summary>
    public static (int gold, int materials) Remaining(GuildSaveData save, CampusProjectDefinition def)
    {
        var (gold, materials) = Price(save, def);
        var p = def == null ? _untouched : Progress(save, def.Id);
        return (Math.Max(0, gold - p.GoldPaid - p.CreditGold - p.HelpGold),
                Math.Max(0, materials - p.MaterialsPaid - p.CreditMaterials - p.HelpMaterials));
    }

    /// <summary>Paid and credited, out of the whole price, 0 to 1. The scaffolding on the map reads it.</summary>
    public static float PaidShare(GuildSaveData save, CampusProjectDefinition def)
    {
        var (gold, materials) = Price(save, def);
        var (owedGold, owedMaterials) = Remaining(save, def);
        int whole = gold + materials;
        return whole <= 0 ? 0f : 1f - (owedGold + owedMaterials) / (float)whole;
    }

    public static bool IsQualified(GuildSaveData save, CampusProjectDefinition def)
        => def != null && (def.IsLandmark ? save?.HasFlag(def.EvidenceFlag) == true
                                          : SeatMissing(save, def) == null && RouteDone(save, def));

    /// <summary>A route is settled, or the project has none to settle (a school seat that asks only for
    /// facets).</summary>
    public static bool RouteDone(GuildSaveData save, CampusProjectDefinition def)
        => def.Routes.Count == 0 || Progress(save, def.Id).RouteId.Length > 0;

    private static bool IsSeat(CampusProjectDefinition def) => BuildingDatabase.GetTemplate(def.BuildingId)?.IsSchoolSeat == true;

    /// <summary>What a school seat's tier still asks for besides its routes, or null.</summary>
    public static string SeatMissing(GuildSaveData save, CampusProjectDefinition def)
        => def != null && !def.IsLandmark && BuildingDatabase.GetTemplate(def.BuildingId) is { IsSchoolSeat: true } seat
            ? SchoolSeatGates.Missing(save, seat.SchoolAffinity, def.TargetTier) : null;

    public static bool IsComplete(GuildSaveData save, CampusProjectDefinition def)
    {
        if (def == null || save == null)
        {
            return false;
        }
        if (def.IsLandmark)
        {
            return save.HasFlag(def.RestoredFlag);
        }
        var bs = CampusBuildings.Find(save, def.BuildingId);
        return bs != null && Math.Max(bs.Tier, bs.RuinedAtTier) >= def.TargetTier;
    }

    /// <summary>Under way or ready to start: the tier below it stands and works, and it is not done.
    /// A landmark project is open until the landmark is restored.</summary>
    public static bool IsOpen(GuildSaveData save, CampusProjectDefinition def)
    {
        if (def == null || save == null || IsComplete(save, def))
        {
            return false;
        }
        return def.IsLandmark || CampusBuildings.WorkingTier(save, def.BuildingId) == def.TargetTier - 1;
    }

    /// <summary>Every open project, in id order.</summary>
    public static List<CampusProjectDefinition> Open(GuildSaveData save) => All().FindAll(p => IsOpen(save, p));

    /// <summary>The most a route is worth at a tier. One of the two is always 0.</summary>
    public static (int gold, int materials) CreditCap(string credit, int tier) => credit switch
    {
        "C" => (0, tier >= 3 ? 60 : 40),
        "D" => (tier >= 3 ? 60 : 40, 0),
        "T" => (0, tier >= 3 ? 40 : 25),
        _ => (0, 0),
    };

    /// <summary>What a route would take off the balance today.</summary>
    public static (int gold, int materials) CreditFor(GuildSaveData save, CampusProjectDefinition def, CampusProjectRoute route)
    {
        var (capGold, capMaterials) = CreditCap(route?.Credit ?? "", def?.TargetTier ?? 2);
        var (gold, materials) = Remaining(save, def);
        return (Math.Min(capGold, gold), Math.Min(capMaterials, materials));
    }

    /// <summary>A credit as text, "40 materials", or "nothing more" when the balance is already paid.</summary>
    public static string CreditText((int gold, int materials) credit)
        => credit.gold > 0 ? $"{credit.gold} gold"
         : credit.materials > 0 ? $"{credit.materials} materials" : "nothing more";

    /// <summary>The first thing in the way of finishing, or null when it can be finished now.</summary>
    public static string CannotFinishReason(GuildSaveData save, CampusProjectDefinition def)
    {
        if (save == null || def == null)
        {
            return "No save.";
        }
        if (IsComplete(save, def))
        {
            return "Already finished.";
        }
        if (def.IsLandmark)
        {
            return IsQualified(save, def) ? $"Visit {LandmarkName(def)} to finish." : $"You still need {def.Need}.";
        }
        var bs = CampusBuildings.Find(save, def.BuildingId);
        if (bs == null || bs.Tier != def.TargetTier - 1 || !bs.IsPlaced)
        {
            return $"Needs the building standing at tier {def.TargetTier - 1}.";
        }
        if (bs.BlightLevel >= 2)
        {
            return "The ground under it is corrupted. Cleanse the land first.";
        }
        if (bs.CurrentIntegrity < bs.MaxIntegrity)
        {
            return $"Damaged ({bs.CurrentIntegrity}/{bs.MaxIntegrity}). Repair it first.";
        }
        var (gold, materials) = Remaining(save, def);
        bool paid = gold == 0 && materials == 0;
        string owed = gold > 0 && materials > 0 ? $"{gold} gold and {materials} materials"
                    : gold > 0 ? $"{gold} gold" : $"{materials} materials";
        if (!IsQualified(save, def))
        {
            string need = RouteDone(save, def) ? SeatMissing(save, def) : def.Need;
            return paid ? $"You still need {need}." : $"You still owe {owed}, and need {need}.";
        }
        return paid ? null : $"You still owe {owed}.";
    }

    public static string LandmarkName(CampusProjectDefinition def)
        => CampusLandmarkRegistry.Get(def?.LandmarkId)?.DisplayName ?? "the landmark";

    // ── Pinning ──────────────────────────────────────────────────────────

    /// <summary>The pinned project while it is still open, or null.</summary>
    public static CampusProjectDefinition Pinned(GuildSaveData save)
    {
        var def = Get(save?.Ledger?.Campus?.PinnedProjectId);
        return IsOpen(save, def) ? def : null;
    }

    /// <summary>Pin an open project, or clear the pin with "". Costs nothing and pays nothing.</summary>
    public static bool Pin(GuildSaveData save, string projectId)
    {
        if (save?.Ledger == null || projectId != "" && !IsOpen(save, Get(projectId)))
        {
            return false;
        }
        save.Ledger.Campus ??= new CampusDevelopment();
        save.Ledger.Campus.PinnedProjectId = projectId;
        SaveManager.Save();
        return true;
    }

    // ── Paying ───────────────────────────────────────────────────────────

    /// <summary>Why this exact deposit cannot be made, or null. It is never shrunk to fit.</summary>
    public static string CannotContributeReason(GuildSaveData save, CampusProjectDefinition def, int gold, int materials)
    {
        if (!IsOpen(save, def) || def.IsLandmark)
        {
            return "This project is not open.";
        }
        if (gold < 0 || materials < 0 || gold + materials == 0)
        {
            return "Choose an amount.";
        }
        var (owedGold, owedMaterials) = Remaining(save, def);
        if (gold > owedGold || materials > owedMaterials)
        {
            return $"Only {owedGold} gold and {owedMaterials} materials are still owed.";
        }
        return CampusFunds.CannotSpendReason(save, gold, materials);
    }

    /// <summary>Deposit. Permanent, and saved with the money leaving the wallet: both files of a save
    /// are written as one pair (SaveFiles). Returns what to say, or null when refused.</summary>
    public static string TryContribute(GuildSaveData save, string projectId, int gold, int materials)
    {
        var def = Get(projectId);
        if (CannotContributeReason(save, def, gold, materials) != null)
        {
            return null;
        }
        var p = Touch(save, def);
        if (!CampusFunds.SpendCapital(save, gold, materials))
        {
            return null;
        }
        p.GoldPaid += gold;
        p.MaterialsPaid += materials;
        SaveManager.Save();
        GD.Print($"[CampusProjects] {def.Id}: paid {gold} gold, {materials} materials. Owed: {Remaining(save, def)}.");
        return $"You put {gold} gold and {materials} materials into {def.Name}.";
    }

    /// <summary>A companion's help comes off the price (CampusAppointments, which has checked it). Does not
    /// save: the caller's own save carries it.</summary>
    public static void AddHelp(GuildSaveData save, CampusProjectDefinition def, int gold, int materials, string helper)
    {
        var p = Touch(save, def);
        p.HelpGold += gold;
        p.HelpMaterials += materials;
        (p.Helpers ??= new List<string>()).Add(helper);
        SaveManager.MarkDirty();
    }

    // ── Proof ────────────────────────────────────────────────────────────

    /// <summary>Settle a route, once for the life of the project. Pays its credit unless
    /// <paramref name="paidFor"/>, when the access was bought. Returns what to say, or null when the
    /// project is not open or was already proved. Does not save: the caller's own save carries it.</summary>
    public static string SettleRoute(GuildSaveData save, string projectId, string routeId, string evidence, bool paidFor = false)
    {
        var def = Get(projectId);
        var route = def?.Route(routeId);
        if (route == null || !IsOpen(save, def) || RouteDone(save, def))
        {
            return null;
        }
        var p = Touch(save, def);
        var credit = paidFor ? (gold: 0, materials: 0) : CreditFor(save, def, route);
        p.RouteId = route.Id;
        p.CreditGold = credit.gold;
        p.CreditMaterials = credit.materials;
        p.EvidenceId = $"{save.Cycle?.CycleNumber ?? 0}:{evidence}:{route.Id}";
        SaveManager.MarkDirty();
        GD.Print($"[CampusProjects] {def.Id}: proved by {p.EvidenceId}, credit {credit}.");

        string worth = credit.gold + credit.materials > 0 ? $" It covers {CreditText(credit)} of the cost." : "";
        string blocker = CannotFinishReason(save, def);
        return $"{def.Name}: you have what you needed.{worth} {(blocker == null ? "You can finish it now at the campus." : blocker)}";
    }

    /// <summary>A court agrees to a route that may need several. Returns what to say. The last one needed
    /// settles the route, and any that was bought leaves it worth no credit.</summary>
    public static string Endorse(GuildSaveData save, string projectId, string routeId, string kingdomId, string evidence, bool paidFor)
    {
        var def = Get(projectId);
        var route = def?.Route(routeId);
        if (route == null || route.Courts <= 1)
        {
            return SettleRoute(save, projectId, routeId, evidence, paidFor);
        }
        if (!IsOpen(save, def) || IsQualified(save, def) || HasEndorsed(save, def, kingdomId))
        {
            return null;
        }
        var courts = Touch(save, def).Endorsements ??= new List<string>();
        courts.Add(paidFor ? kingdomId + BoughtMark : kingdomId);
        SaveManager.MarkDirty();
        if (courts.Count < route.Courts)
        {
            return $"{def.Name}: {courts.Count} of {route.Courts} courts have agreed. Find another court that is friendly to you. This one still counts in later timelines.";
        }
        return SettleRoute(save, projectId, routeId, evidence, courts.Exists(c => c.EndsWith(BoughtMark, StringComparison.Ordinal)));
    }

    private const string BoughtMark = ":paid";

    /// <summary>This court has already agreed, in this timeline or an earlier one.</summary>
    public static bool HasEndorsed(GuildSaveData save, CampusProjectDefinition def, string kingdomId)
        => Progress(save, def.Id).Endorsements?.Exists(c => c == kingdomId || c == kingdomId + BoughtMark) == true;

    // ── Claims in the field ──────────────────────────────────────────────

    /// <summary>One claim's parts. State is ClaimHeld, or the world tile of a fight
    /// or a table not yet settled.</summary>
    public readonly record struct Claim(string PartyId, string ProjectId, string RouteId, string State);

    public static List<Claim> Claims(CycleState cycle, string partyId)
    {
        var list = new List<Claim>();
        foreach (string text in cycle?.ProjectClaims ?? new List<string>())
        {
            string[] f = (text ?? "").Split('|');
            if (f.Length == 4 && f[0] == partyId)
            {
                list.Add(new Claim(f[0], f[1], f[2], f[3]));
            }
        }
        return list;
    }

    /// <summary>Drop every claim a party has, or only those on one project.</summary>
    public static void ForgetClaims(CycleState cycle, string partyId, string projectId = "")
        => cycle?.ProjectClaims?.RemoveAll(t => t == null
            || t.StartsWith(projectId == "" ? $"{partyId}|" : $"{partyId}|{projectId}|", StringComparison.Ordinal));

    /// <summary>The party has it in hand. It is worth nothing until they come home.</summary>
    public static void HoldClaim(CycleState cycle, string partyId, string projectId, string routeId)
        => SetClaim(cycle, partyId, projectId, routeId, ClaimHeld);

    /// <summary>The party is about to fight or bargain for it on this world tile.</summary>
    public static void StakeClaim(CycleState cycle, string partyId, string projectId, string routeId, int x, int y)
        => SetClaim(cycle, partyId, projectId, routeId, $"{ClaimStaked}{x},{y}");

    private static void SetClaim(CycleState cycle, string partyId, string projectId, string routeId, string state)
    {
        if (cycle == null)
        {
            return;
        }
        cycle.ProjectClaims ??= new List<string>();
        ForgetClaims(cycle, partyId, projectId);
        cycle.ProjectClaims.Add($"{partyId}|{projectId}|{routeId}|{state}");
        SaveManager.MarkDirty();
    }

    /// <summary>The fight or the table on this world tile is over. A win turns what was staked there into
    /// a claim in hand, which is returned. Anything else drops it.</summary>
    public static Claim? ResolveStake(CycleState cycle, string partyId, int x, int y, bool won)
    {
        foreach (var c in Claims(cycle, partyId))
        {
            if (c.State != $"{ClaimStaked}{x},{y}")
            {
                continue;
            }
            if (won && Get(c.ProjectId)?.Route(c.RouteId) != null)
            {
                HoldClaim(cycle, partyId, c.ProjectId, c.RouteId);
                return c;
            }
            ForgetClaims(cycle, partyId, c.ProjectId);
            SaveManager.MarkDirty();
        }
        return null;
    }

    /// <summary>The party's expedition is over. Home with it: every claim in hand is settled, and a
    /// copy's days are added to <paramref name="extraDays"/>. Lost: they are gone. Either way nothing
    /// is left to settle twice. Returns what to say.</summary>
    public static List<string> SettleClaims(GuildSaveData save, string partyId, bool extracted, out int extraDays)
    {
        extraDays = 0;
        var lines = new List<string>();
        var claims = Claims(save?.Cycle, partyId);
        ForgetClaims(save?.Cycle, partyId);
        foreach (var c in claims)
        {
            var def = Get(c.ProjectId);
            var route = def?.Route(c.RouteId);
            if (route == null || c.State != ClaimHeld)
            {
                continue;
            }
            if (!extracted)
            {
                lines.Add($"You lost {route.Carrying}. {def.Name} keeps everything already paid. The next expedition can look for it again.");
                continue;
            }
            extraDays += route.Days;
            string line = SettleRoute(save, def.Id, route.Id, $"{partyId}:{route.Event}");
            if (line != null)
            {
                lines.Add(line);
            }
        }
        return lines;
    }

    // ── Finishing ────────────────────────────────────────────────────────

    /// <summary>CampusConstruction has just raised the tier. Record when, and let go of the pin.</summary>
    public static void NoteFinished(GuildSaveData save, CampusProjectDefinition def)
    {
        if (save?.Ledger == null || def == null)
        {
            return;
        }
        Touch(save, def).CompletedTimeline = save.Cycle?.CycleNumber ?? 0;
        if (save.Ledger.Campus.PinnedProjectId == def.Id)
        {
            save.Ledger.Campus.PinnedProjectId = "";
        }
    }

    /// <summary>One line per unfinished project with something in it, for the end of a timeline.</summary>
    public static List<string> CarriedLines(GuildSaveData save)
    {
        var lines = new List<string>();
        foreach (var def in All())
        {
            var p = Progress(save, def.Id);
            if (def.IsLandmark || IsComplete(save, def) || p.GoldPaid + p.MaterialsPaid + p.CreditGold + p.CreditMaterials + p.HelpGold + p.HelpMaterials == 0 && p.RouteId == ""
                && (p.Endorsements?.Count ?? 0) == 0)
            {
                continue;
            }
            var (gold, materials) = Remaining(save, def);
            string owed = gold + materials == 0 ? "fully paid" : $"{gold} gold and {materials} materials left to pay";
            lines.Add($"{def.Name}: {owed}, {(IsQualified(save, def) ? "proof secured" : "still needs " + def.Need)}.");
        }
        return lines;
    }
}
