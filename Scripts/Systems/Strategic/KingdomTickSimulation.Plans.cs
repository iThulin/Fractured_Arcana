using System;
using System.Collections.Generic;

// ============================================================
// KingdomTickSimulation.Plans.cs
//
// Purpose:        Rival archmages, stage R1 (docs/
//                 rival_archmages_v1.md). Each realm holds one plan
//                 per moon, chosen here after the kingdom tick from
//                 what the tick is already doing for it: pushing a
//                 front, bidding to annex, hunting the guild,
//                 holding a front, or working its supply caches.
//                 R1 adds no effect. It names what the realm is
//                 doing so the map can show it. R2 hands the plan
//                 to the realm's patrols in the field.
// Layer:          System
// Collaborators:  KingdomState.cs (Plan), KingdomTickSimulation
//                 (fronts, annexation), CouncilQueries (stance),
//                 SupplyCacheSystem.cs (who works a cache),
//                 StrategicView.cs (calls ChoosePlans at the moon),
//                 StrategicView.ProvinceCard.cs (shows PlanCardLine)
// See:            docs/rival_archmages_v1.md sections 1, 2 and 4
// ============================================================

/// <summary>What a realm is working toward this moon. Saved as a number, so members are only
/// ever appended. Seek and Court are named in the proposal and are not chosen until R3.</summary>
public enum RivalPlanKind
{
    None = 0,
    Expand = 1,
    Fortify = 2,
    Gather = 3,
    Seek = 4,
    Court = 5,
    Hunt = 6,
}

/// <summary>A realm's plan for the moon. Plain data on KingdomState.</summary>
public class RivalPlan
{
    public RivalPlanKind Kind = RivalPlanKind.None;

    /// <summary>The province the plan is aimed at (Province.Id), or empty.</summary>
    public string TargetProvinceId = "";

    /// <summary>The realm the plan is aimed at or against, or empty.</summary>
    public string TargetKingdomId = "";
}

public static partial class KingdomTickSimulation
{
    /// <summary>Chooses every realm's plan for the moon. Call after Tick, so the fronts and
    /// annexation bids it reads are this moon's. A plan that turns to Expand or Hunt is
    /// reported, one line a realm.</summary>
    public static void ChoosePlans(CycleState cycle, Func<string, string> fd = null)
    {
        if (cycle?.World == null || cycle.Kingdoms == null)
        {
            return;
        }
        cycle.PendingSiegeReports ??= new List<string>();
        TickVaultClaims(cycle);   // H4 (S5)
        Ascension.NewMoon(cycle);   // H6d: guards that stand again, the world rebuilding
        bool faster = Ascension.Active(cycle, Ascension.Moment);
        int answers = Ascension.Active(cycle, Ascension.Axiom) ? cycle.AscensionAnswers : 0;
        cycle.AscensionAnswers = 0;
        string convergence = ConvergenceKingdomId(cycle.World);
        bool fronts = FrontsWalk(cycle);
        foreach (var kvp in cycle.Kingdoms)
        {
            string kid = kvp.Key;
            var k = kvp.Value;
            if (k == null || kid == convergence)
            {
                continue;
            }
            if (fronts && ProvinceControl.KingdomFallen(cycle, kid))
            {
                k.Plan = new RivalPlan();
                continue;
            }
            ApplyPlanYield(cycle, kid, k);   // R3: what last moon's plan earned
            if (faster)
            {
                ApplyPlanYield(cycle, kid, k);   // H6d (moment): each realm acts twice a moon
            }
            if (answers > 0 && k.Plan != null)
            {
                answers--;
                ApplyPlanYield(cycle, kid, k);   // H6d (axiom): a realm answers a spell the guild cast
                Report(cycle, $"{RealmOf(k, kid)} answers your spellcraft in kind, and presses its plan once more.");
            }
            // C1 (Sow Discord): a realm in discord holds no plan this moon.
            if (k.HinderedMoons > 0)
            {
                k.HinderedMoons--;
                k.Plan = new RivalPlan();
                continue;
            }
            var next = ChoosePlan(cycle, kid, fronts);
            var was = k.Plan;
            bool changed = was == null || was.Kind != next.Kind
                           || was.TargetProvinceId != next.TargetProvinceId;
            k.Plan = next;
            if (changed && (next.Kind == RivalPlanKind.Expand || next.Kind == RivalPlanKind.Hunt))
            {
                Report(cycle, $"{RealmOf(k, kid)}'s plan this moon. {PlanText(cycle, kid, next)}");
            }
        }
    }

    /// <summary>The first that is true: it pushes a front, it leads a bid to annex, its court
    /// is Hostile to the guild, it holds a front, it works a supply cache.</summary>
    private static RivalPlan ChoosePlan(CycleState cycle, string kid, bool fronts)
    {
        var plan = new RivalPlan();
        if (cycle.Warfronts != null)
        {
            foreach (var wf in cycle.Warfronts)
            {
                // A siege of a supply cache is no expansion: its defender is the realm whose
                // land the cache stands in, which can be the besieger's own.
                if (wf != null && !wf.IsCacheSiege && wf.AggressorKingdomId == kid)
                {
                    plan.Kind = RivalPlanKind.Expand;
                    plan.TargetProvinceId = wf.ProvinceId ?? "";
                    plan.TargetKingdomId = wf.DefenderKingdomId ?? "";
                    return plan;
                }
            }
        }

        if (fronts)
        {
            var provinces = cycle.World.Provinces;
            int bestBar = -1;
            for (int i = 0; i < provinces.Count; i++)
            {
                var province = provinces[i];
                if (province == null || ProvinceControl.RulerOf(cycle, province) != ProvinceControl.Neutral)
                {
                    continue;
                }
                foreach (var bid in AnnexBids(cycle, i))
                {
                    if (bid.KingdomId == kid && bid.Gain > 0 && bid.Bar > bestBar)
                    {
                        bestBar = bid.Bar;
                        plan.Kind = RivalPlanKind.Expand;
                        plan.TargetProvinceId = province.Id;
                        plan.TargetKingdomId = "";
                    }
                }
            }
            if (plan.Kind == RivalPlanKind.Expand)
            {
                return plan;
            }
        }

        if (cycle.Council?.Courts != null && cycle.Council.Courts.ContainsKey(kid)
            && CouncilQueries.StanceFor(cycle, kid) == KingdomStance.Hostile)
        {
            plan.Kind = RivalPlanKind.Hunt;
            return plan;
        }

        if (cycle.Warfronts != null)
        {
            foreach (var wf in cycle.Warfronts)
            {
                if (wf != null && wf.DefenderKingdomId == kid)
                {
                    plan.Kind = RivalPlanKind.Fortify;
                    plan.TargetProvinceId = wf.ProvinceId ?? "";
                    plan.TargetKingdomId = wf.AggressorKingdomId ?? "";
                    return plan;
                }
            }
        }

        // R3: a shard vault in its own land that it does not yet hold.
        var vault = SeekTarget(cycle, kid);
        if (vault != null)
        {
            plan.Kind = RivalPlanKind.Seek;
            var at = cycle.World.ProvinceAt(vault.GateX, vault.GateY);
            plan.TargetProvinceId = at != null ? at.Id : "";
            return plan;
        }

        if (cycle.World.Pois != null)
        {
            foreach (var p in cycle.World.Pois)
            {
                if (p != null && p.Kind == PoiKind.SupplyCache && SupplyCacheSystem.ControllerOf(p) == kid)
                {
                    plan.Kind = RivalPlanKind.Gather;
                    return plan;
                }
            }
        }
        return plan;
    }

    // ── R3: what a plan does ─────────────────────────────────────────────

    /// <summary>Supply a realm adds to its stock for a moon spent gathering.</summary>
    public const int GatherYield = 6;

    /// <summary>Supply a realm gains when one of its patrols takes a site in the field.</summary>
    public const int RaidYield = 2;

    /// <summary>How far a moon spent seeking moves a realm toward garrisoning its vault.</summary>
    public const int SeekStep = 34;

    /// <summary>The shard vault a realm seeks: one in its own land, its shard not yet taken by
    /// the guild, that no realm's garrison holds. Null when there is none.</summary>
    public static ShardZone SeekTarget(CycleState cycle, string kid)
    {
        if (cycle?.World?.ShardZones == null || string.IsNullOrEmpty(kid))
        {
            return null;
        }
        // H4: realms do not reach for every vault at once.
        if (Shardfall.RivalVaults(cycle.World) >= Shardfall.MaxRivalVaults)
        {
            return null;
        }
        foreach (var zone in cycle.World.ShardZones)
        {
            // H1: only a live vault. Not an empty one, and not one sealed for the timeline.
            if (zone != null && zone.KingdomId == kid && Shardfall.Live(SaveManager.ActiveSave, zone)
                && string.IsNullOrEmpty(zone.HeldByKingdomId)
                && !Shardfall.GroveAwake(SaveManager.ActiveSave, zone))   // H5: a grove wards its shard
            {
                return zone;
            }
        }
        return null;
    }

    /// <summary>What the plan a realm held through the last moon earned it: supply for
    /// gathering, a guard for fortifying, ground toward the vault for seeking.</summary>
    private static void ApplyPlanYield(CycleState cycle, string kid, KingdomState k)
    {
        var plan = k.Plan;
        if (plan == null)
        {
            return;
        }
        switch (plan.Kind)
        {
            case RivalPlanKind.Gather:
                k.SupplyStock += GatherYield;
                break;
            case RivalPlanKind.Fortify:
            {
                var held = ProvinceControl.ProvinceById(cycle.World, plan.TargetProvinceId);
                if (held != null && ProvinceField.AddGuard(cycle.World, held))
                {
                    Report(cycle, $"{RealmOf(k, kid)} has posted a new guard in {ProvinceControl.Name(held)}.");
                }
                break;
            }
            case RivalPlanKind.Seek:
            {
                var vault = SeekTarget(cycle, kid);
                if (vault == null)
                {
                    break;
                }
                k.SeekProgress += SeekStep;
                if (k.SeekProgress >= 100)
                {
                    k.SeekProgress = 0;
                    if (ProvinceField.GarrisonVault(cycle.World, vault))
                    {
                        vault.HeldByKingdomId = kid;
                        vault.HeldMoons = 0;   // H4: its clock starts now
                        Report(cycle, $"{RealmOf(k, kid)} has garrisoned the shard vault at {vault.Name}. "
                                      + "Its shard is still inside. Beat the garrison to reach the gate.");
                    }
                }
                break;
            }
        }
    }

    /// <summary>H4 (shardfall_v1, S5): each new moon a garrison stands on a live vault brings its
    /// realm closer to the shard. At Shardfall.ClaimMoons the realm claims it: the vault seals
    /// for this timeline, and the shard is in its vault again in the next.</summary>
    private static void TickVaultClaims(CycleState cycle)
    {
        if (cycle?.World?.ShardZones == null)
        {
            return;
        }
        foreach (var zone in cycle.World.ShardZones)
        {
            if (zone == null || string.IsNullOrEmpty(zone.HeldByKingdomId) || Shardfall.Claimed(zone)
                || !Shardfall.Live(SaveManager.ActiveSave, zone))
            {
                continue;
            }
            string kid = zone.HeldByKingdomId;
            string realm = cycle.Kingdoms != null && cycle.Kingdoms.TryGetValue(kid, out var k) && k != null
                ? RealmOf(k, kid)
                : "A rival realm";
            zone.HeldMoons++;
            if (zone.HeldMoons >= Shardfall.ClaimMoons)
            {
                zone.ClaimedByKingdomId = kid;
                Report(cycle, $"{realm} has claimed the shard at {zone.Name}. The vault is sealed for this timeline. "
                              + "The shard will be in its vault again in the next.");
            }
            else
            {
                int left = Shardfall.ClaimMoons - zone.HeldMoons;
                Report(cycle, $"{realm}'s garrison still holds the vault at {zone.Name}. "
                              + $"It claims the shard in {left} moon(s) unless you beat it.");
            }
        }
    }

    /// <summary>A vault's garrison has been beaten: the vault is free, and the realm that held
    /// it starts again from nothing. Returns the line for the player, or "".</summary>
    public static string ReleaseVault(CycleState cycle, string fragmentKey)
    {
        if (cycle?.World?.ShardZones == null || string.IsNullOrEmpty(fragmentKey))
        {
            return "";
        }
        foreach (var zone in cycle.World.ShardZones)
        {
            if (zone == null || zone.FragmentKey != fragmentKey || string.IsNullOrEmpty(zone.HeldByKingdomId))
            {
                continue;
            }
            string holder = zone.HeldByKingdomId;
            zone.HeldByKingdomId = "";
            zone.HeldMoons = 0;   // H4
            if (cycle.Kingdoms != null && cycle.Kingdoms.TryGetValue(holder, out var realm) && realm != null)
            {
                realm.SeekProgress = 0;
            }
            return $"The garrison at {zone.Name} is broken. The way to the vault is open.";
        }
        return "";
    }

    /// <summary>A realm's patrol took a site in the field: its stock rises by RaidYield.</summary>
    public static void CreditRaid(CycleState cycle, string kid)
    {
        if (cycle?.Kingdoms != null && !string.IsNullOrEmpty(kid)
            && cycle.Kingdoms.TryGetValue(kid, out var realm) && realm != null)
        {
            realm.SupplyStock += RaidYield;
        }
    }

    /// <summary>The plan in plain words: the verb, then what it means on the map.</summary>
    public static string PlanText(CycleState cycle, string kid, RivalPlan plan)
    {
        if (plan == null)
        {
            return "";
        }
        string where = "";
        if (!string.IsNullOrEmpty(plan.TargetProvinceId) && cycle?.World != null)
        {
            where = ProvinceControl.Name(ProvinceControl.ProvinceById(cycle.World, plan.TargetProvinceId));
        }
        string whom = string.IsNullOrEmpty(plan.TargetKingdomId)
            ? ""
            : ProvinceControl.RealmName(cycle, plan.TargetKingdomId);
        switch (plan.Kind)
        {
            case RivalPlanKind.Expand:
                if (whom.Length > 0)
                {
                    return where.Length > 0
                        ? $"Expand: it is pushing a front into {where}, held by {whom}."
                        : $"Expand: it is pushing a front against {whom}.";
                }
                return where.Length > 0
                    ? $"Expand: it is annexing {where}."
                    : "Expand: it is taking land.";
            case RivalPlanKind.Hunt:
                return "Hunt: its patrols are looking for the guild.";
            case RivalPlanKind.Fortify:
                return where.Length > 0
                    ? $"Fortify: it is holding {where}" + (whom.Length > 0 ? $" against {whom}." : ".")
                    : "Fortify: it is holding its borders.";
            case RivalPlanKind.Gather:
                return "Gather: it is working its supply caches.";
            case RivalPlanKind.Seek:
            {
                var sought = SeekTarget(cycle, kid);
                int done = cycle?.Kingdoms != null && cycle.Kingdoms.TryGetValue(kid, out var seeker) && seeker != null
                    ? seeker.SeekProgress : 0;
                return sought != null
                    ? $"Seek: it is moving to garrison the shard vault at {sought.Name}. {done} of 100."
                    : "Seek: it is after a shard vault.";
            }
            case RivalPlanKind.Court:
                return "Court: it is winning a neighbour's favour.";
            default:
                return "";
        }
    }

    /// <summary>The province card's line for the realm that rules a province: "Ruler's plan
    /// this moon. Expand: ...". Empty for land no realm rules, land the guild rules, and a
    /// realm with no plan.</summary>
    public static string PlanCardLine(CycleState cycle, Province province)
    {
        if (cycle?.Kingdoms == null || province == null)
        {
            return "";
        }
        string ruler = ProvinceControl.RulerOf(cycle, province);
        if (!ProvinceControl.IsKingdom(ruler)
            || !cycle.Kingdoms.TryGetValue(ruler, out var k) || k?.Plan == null)
        {
            return "";
        }
        string text = PlanText(cycle, ruler, k.Plan);
        return text.Length > 0 ? "Ruler's plan this moon. " + text : "";
    }
}
