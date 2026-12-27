using System;
using System.Collections.Generic;

// ============================================================
// ConvergencePowers.cs
//
// Purpose:        What the player's earlier choices give in the finale:
//                 which archmages can be posted and when their power
//                 works, which one-use powers are left, and the words
//                 for each. The posting screen, What You Carry In and
//                 the fight all read it, so they cannot disagree.
// Layer:          Data / campaign rules
// Collaborators:  ConvergenceState.cs (ArchmagePostings, PowersSpent,
//                 UsedThisFight), StrategicView.Convergence.cs (the
//                 panel, and when a use counts),
//                 StrategicView.ConvergencePosting.cs,
//                 CombatManager.ConvergencePowers.cs (what each does),
//                 Data/Archmagi (the archmages' rules),
//                 Data/Story/chronicle_finale.json (the shards' rules)
// See:            docs/convergence_finale_v3_siege.md (section 6)
// ============================================================

public static class ConvergencePowers
{
    /// <summary>At most this many archmages are posted to one place.</summary>
    public const int ArchmagesPerPlace = 2;

    /// <summary>A one-use power: a shard, or an overthrown archmage's.</summary>
    public sealed record Power(string Id, bool IsShard, string Name, string Rule, int Uses);

    /// <summary>The shards that have a power, and what each shard is called. The Binding Thread
    /// has none of its own: it doubles the others.</summary>
    private static readonly Dictionary<string, string> Shards = new()
    {
        [Pinnacles.Athenaeum] = "The Axiom Stone",
        [Pinnacles.Ossuary] = "The Deathless Covenant",
        [Pinnacles.StilledHour] = "The Moment Eternal",
        [Pinnacles.PatternFoundry] = "The Schema Core",
        [Pinnacles.Hearth] = "The Primal Shard",
    };

    public const string BindingThread = "The Binding Thread";

    public static string ShardTitle(string key) => Shards.TryGetValue(key, out string name) ? name : key;

    public static string ShardName(string piece) => Line("invocation_name", piece);
    public static string ShardRule(string piece) => Line("invocation_desc", piece);
    /// <summary>Dominion's line for a shard used at the Threshold.</summary>
    public static string WeaponLine(string piece) => Line("weapon", piece);

    private static string Line(string key, string piece) =>
        ChronicleScheduler.Line("chronicle_finale", key, new Dictionary<string, string> { ["piece"] = piece }) ?? "";

    public static bool WardenWatches(GuildSaveData save) => save.HasFlag("warden_communion_earned");

    /// <summary>What the path does to the shards from the Threshold on, in a sentence.</summary>
    public static string PathRule(string path) => path switch
    {
        "Restoration" => "On Restoration the shards go back into the glass at the Threshold. Use their powers before then: at the walls or in the Fracture.",
        "Harness" => "On Dominion you can use each shard once in the Threshold fight for free, even one you have already used up.",
        _ => "On Synthesis you keep the shards to the end.",
    };

    private static bool HallAfterFracture(string step) => step is ConvergenceState.ThresholdFight
        or ConvergenceState.ReckoningFight or ConvergenceState.ReckoningSecondFight;

    /// <summary>Dominion's Threshold: each shard may be used once there and it costs nothing.</summary>
    public static bool ShardsAreFree(ConvergenceState conv) =>
        conv.Step == ConvergenceState.ThresholdFight && conv.Path == "Harness";

    /// <summary>Every one-use power the player holds at the step in progress, with the uses
    /// left. A power with no use left is listed with 0. The shards are gone from the Threshold
    /// on when the path is Restoration.</summary>
    public static List<Power> Invocations(GuildSaveData save)
    {
        var powers = new List<Power>();
        ConvergenceState conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            return powers;
        }
        if (conv.Path != "Restoration" || !HallAfterFracture(conv.Step))
        {
            int each = Pinnacles.Has(save, Pinnacles.Oathhall) ? 2 : 1;
            foreach (string key in Shards.Keys)
            {
                if (Pinnacles.Has(save, key))
                {
                    int uses = ShardsAreFree(conv) ? 1 : each - Spent(conv, key);
                    powers.Add(new Power(key, true, ShardName(key), ShardRule(key), Math.Max(0, uses - UsedNow(key))));
                }
            }
        }
        foreach (string id in save.Cycle.Campaign?.GetShardInvocations() ?? new List<string>())
        {
            ArchmageDefinition who = ArchmageRegistry.Get(id);
            if (who != null && !who.IsVillainFaction)
            {
                powers.Add(new Power(id, false, $"{who.CallName}'s power", who.ShardInvocationDescription,
                    Math.Max(0, 1 - Spent(conv, id) - UsedNow(id))));
            }
        }
        return powers;
    }

    private static int Spent(ConvergenceState conv, string id) =>
        conv.PowersSpent != null && conv.PowersSpent.TryGetValue(id, out int n) ? n : 0;

    private static int UsedNow(string id) => ConvergenceState.UsedThisFight.FindAll(used => used == id).Count;

    /// <summary>The fight counts: what was used in it is spent.</summary>
    public static void CommitUses(ConvergenceState conv)
    {
        conv.PowersSpent ??= new Dictionary<string, int>();
        foreach (string id in ConvergenceState.UsedThisFight)
        {
            if (!ShardsAreFree(conv) || !Shards.ContainsKey(id))
            {
                conv.PowersSpent[id] = Spent(conv, id) + 1;
            }
        }
        ConvergenceState.UsedThisFight.Clear();
        SaveManager.MarkDirty();
    }

    /// <summary>Allied and coerced archmages, who can be posted.</summary>
    public static List<string> Postable(GuildSaveData save)
    {
        List<string> ids = save?.Cycle?.Campaign?.GetAllies() ?? new List<string>();
        ids.RemoveAll(id => ArchmageRegistry.Get(id) is not { IsVillainFaction: false });
        ids.Sort(StringComparer.Ordinal);
        return ids;
    }

    /// <summary>The traitor of the prologue when they were coerced: at the mirror they turn, so
    /// their power is gone and two of their units join the Fracture. Null when nobody turns.</summary>
    public static string TurnedTraitor(GuildSaveData save)
    {
        string traitor = save?.Ledger?.CoConspiratorId ?? "";
        return traitor.Length > 0 && save.Cycle?.Campaign?.GetDisposition(traitor) == ArchmageDisposition.Coerced
            ? traitor : null;
    }

    /// <summary>The archmages posted where the fight in progress is fought. A coerced traitor
    /// stands at a wall, and is gone from every fight in the hall.</summary>
    public static List<string> PostedNow(GuildSaveData save)
    {
        ConvergenceState conv = save?.Cycle?.Convergence;
        string place = conv?.PostingPlaceNow() ?? "";
        if (place.Length == 0 || conv.ArchmagePostings == null
            || !conv.ArchmagePostings.TryGetValue(place, out List<string> ids) || ids == null)
        {
            return new List<string>();
        }
        List<string> able = Postable(save);
        string turned = place == ConvergenceState.HallPosting ? TurnedTraitor(save) : null;
        return ids.FindAll(id => able.Contains(id) && id != turned);
    }

    /// <summary>An ally's power works every round, a coerced archmage's every second one.</summary>
    public static bool WorksInRound(GuildSaveData save, string archmageId, int round) =>
        save.Cycle.Campaign.GetDisposition(archmageId) == ArchmageDisposition.Allied || round % 2 == 0;
}
