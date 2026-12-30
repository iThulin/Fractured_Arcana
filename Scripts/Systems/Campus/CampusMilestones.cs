using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CampusMilestones.cs
//
// Purpose:        Proof of a campus project from ordinary play. The game
//                 says what the player just did, and this decides whether
//                 an open project was asking for it.
//
//                 What is done at the campus or at a new moon proves the
//                 project at once. What is done in the field is a note the
//                 party carries: a note made in a fight stands only if the
//                 fight is won, and all of them count only when the party
//                 comes home. Nothing is noted unless an open project
//                 wants it, so nothing is guessed about the past.
// Layer:          Systems (campus)
// Collaborators:  CampusProjects.cs (settles the route),
//                 CycleState.ProjectNotes (the notes),
//                 ExpeditionManager.CampusProjects.cs (fight over, home),
//                 CombatManager (the deeds done in a fight),
//                 CardCommissionService.cs, DeckEditorUi.cs,
//                 ShadowTick.cs, CouncilTick.cs, FieldMarch.cs,
//                 StrategicView.cs (the deeds done outside one)
// See:            docs/eternal_academy_v1.md section 13
// ============================================================

/// <summary>Deeds that prove campus projects (see the file header). Stateless.</summary>
public static class CampusMilestones
{
    // In the field.
    public const string MarkedObjective = "marked_objective";
    public const string FolioHalves = "folio_halves";
    public const string StageTwoHalf = "stage_two_half";
    public const string TenCardWin = "ten_card_win";
    public const string BenchEnchant = "bench_enchant";
    public const string ScriptedEnchant = "scripted_enchant";
    public const string ScribedConsumable = "scribed_consumable";
    public const string TwoGlassSpells = "two_glass_spells";
    public const string TwoManeuvers = "two_maneuvers";
    public const string RemoteLens = "remote_lens";
    public const string SigilVisit = "sigil_visit";
    public const string DispatchDelivered = "dispatch_delivered";
    public const string DruidHome = "druid_home";
    public const string WitnessedRiot = "witnessed_riot";

    // At the campus, at court or at a new moon.
    public const string CommissionCompleted = "commission_completed";
    public const string CardDisenchanted = "card_disenchanted";
    public const string PatronSworn = "patron_sworn";
    public const string TrustedParley = "trusted_parley";
    public const string InformantReport = "informant_report";
    public const string CovertContract = "covert_contract";
    public const string SupplyHeld = "supply_held";

    private static readonly HashSet<string> _known = new()
    {
        MarkedObjective, FolioHalves, StageTwoHalf, TenCardWin, BenchEnchant, ScriptedEnchant, ScribedConsumable,
        TwoGlassSpells, TwoManeuvers, RemoteLens, SigilVisit, DispatchDelivered, CommissionCompleted, CardDisenchanted,
        PatronSworn, TrustedParley, InformantReport, CovertContract, SupplyHeld, DruidHome, WitnessedRiot,
    };

    /// <summary>The deck Master Deconstruction asks for.</summary>
    public const int TenCards = 10;

    private const string InFight = "fight";
    private const string Kept = "held";
    private const string Top = ":top";
    private const string Bottom = ":bottom";

    public static bool IsKnown(string deed) => _known.Contains(deed ?? "");

    /// <summary>The first open, unproved project's route that a deed would prove, for each project.</summary>
    private static List<(CampusProjectDefinition def, CampusProjectRoute route)> Wanting(GuildSaveData save, string deed)
    {
        var list = new List<(CampusProjectDefinition, CampusProjectRoute)>();
        if (save?.Cycle == null || string.IsNullOrEmpty(deed))
        {
            return list;
        }
        foreach (var def in CampusProjects.All())
        {
            var route = def.Routes.Find(r => r.Event == deed);
            if (route != null && CampusProjects.IsOpen(save, def) && !CampusProjects.RouteDone(save, def))
            {
                list.Add((def, route));
            }
        }
        return list;
    }

    public static bool IsWanted(GuildSaveData save, string deed) => Wanting(save, deed).Count > 0;

    // ── At once ──────────────────────────────────────────────────────────

    /// <summary>Done outside the field: every project that asks for it is proved now, and the scrying desk
    /// says so. The caller saves. Returns what was said.</summary>
    public static List<string> Achieved(GuildSaveData save, string deed, string evidence = "")
    {
        var lines = new List<string>();
        foreach (var (def, route) in Wanting(save, deed))
        {
            string line = CampusProjects.SettleRoute(save, def.Id, route.Id, evidence.Length > 0 ? evidence : deed);
            if (line == null)
            {
                continue;
            }
            lines.Add(line);
            ScryInbox.Post(save.Cycle, ScryChannel.Note, def.Name, line, "", "project");
        }
        return lines;
    }

    /// <summary>What the guild's own records already show. Run when a save loads and at each new
    /// moon.</summary>
    public static List<string> ReadRecords(GuildSaveData save)
        => CouncilQueries.PatronsUsed(save?.Cycle) > 0 ? Achieved(save, PatronSworn) : new List<string>();

    /// <summary>A new moon has turned: the guild's overseen caches that are still its own.</summary>
    public static void NewMoon(GuildSaveData save)
    {
        ReadRecords(save);
        if (save?.Cycle?.World?.Pois == null || !IsWanted(save, SupplyHeld))
        {
            return;
        }
        if (save.Cycle.World.Pois.Exists(p => p != null && p.Kind == PoiKind.SupplyCache
                && SupplyCacheSystem.ControllerOf(p) == SupplyCacheSystem.GuildId && !string.IsNullOrEmpty(p.OverseerCompanionId)))
        {
            Achieved(save, SupplyHeld);
        }
    }

    // ── In a fight ───────────────────────────────────────────────────────

    /// <summary>Done in the fight now being fought. Does nothing outside an expedition.</summary>
    public static void InBattle(string deed, string detail = "")
    {
        var save = SaveManager.ActiveSave;
        string party = PlayerSession.ExpeditionFieldPartyId;
        if (!PlayerSession.IsOnExpedition || save?.Cycle == null)
        {
            return;
        }
        NoteFight(save, string.IsNullOrEmpty(party) ? ExpeditionAnchors.PrimaryFieldPartyId : party, deed, detail);
    }

    internal static void NoteFight(GuildSaveData save, string partyId, string deed, string detail = "")
        => Add(save, partyId, deed, detail, InFight);

    /// <summary>A card half was cast. <paramref name="top"/> says which, and the tiers are the card's own.</summary>
    public static void CastInBattle(string blueprintId, bool top, int topTier, int bottomTier)
    {
        if (string.IsNullOrEmpty(blueprintId))
        {
            return;
        }
        if (topTier + bottomTier > 0)
        {
            InBattle(FolioHalves, blueprintId + (top ? Top : Bottom));
        }
        if ((top ? topTier : bottomTier) >= 2)
        {
            InBattle(StageTwoHalf);
        }
    }

    /// <summary>A fight is about to start: forget what an unfinished one left.</summary>
    public static void FightStarts(CycleState cycle, string partyId)
        => cycle?.ProjectNotes?.RemoveAll(t => Read(t) is { } n && n.party == partyId && n.state == InFight);

    /// <summary>The party's fight is over. A win keeps what was done in it; anything else forgets it.
    /// Returns the projects that have what they need now and did not before.</summary>
    public static List<CampusProjectDefinition> FightOver(GuildSaveData save, string partyId, bool won)
    {
        var fresh = new List<CampusProjectDefinition>();
        var cycle = save?.Cycle;
        if (cycle?.ProjectNotes == null)
        {
            return fresh;
        }
        var before = Shown(save, partyId);
        var done = Notes(cycle, partyId, InFight);
        FightStarts(cycle, partyId);
        if (!won)
        {
            return fresh;
        }
        foreach (var (deed, detail) in done)
        {
            // Two maneuvers have to share one battle, so they become one note here or none.
            if (deed != TwoManeuvers)
            {
                Add(save, partyId, deed, detail, Kept);
            }
            else if (done.Exists(o => o.deed == TwoManeuvers && o.detail != detail))
            {
                Add(save, partyId, deed, "", Kept);
            }
        }
        foreach (var (def, _) in Shown(save, partyId))
        {
            if (!before.Exists(b => b.def == def))
            {
                fresh.Add(def);
            }
        }
        return fresh;
    }

    // ── On the road ──────────────────────────────────────────────────────

    /// <summary>Done by a party outside a fight. True when it is new and some project wanted it.</summary>
    public static bool OnTheRoad(GuildSaveData save, string partyId, string deed, string detail = "")
        => Add(save, partyId, deed, detail, Kept);

    /// <summary>The projects this party has shown everything for, and would prove by coming home.</summary>
    public static List<(CampusProjectDefinition def, CampusProjectRoute route)> Shown(GuildSaveData save, string partyId)
    {
        var list = new List<(CampusProjectDefinition, CampusProjectRoute)>();
        var notes = Notes(save?.Cycle, partyId, Kept);
        var deeds = new HashSet<string>();
        foreach (var (deed, _) in notes)
        {
            if (deeds.Add(deed) && Enough(deed, notes))
            {
                list.AddRange(Wanting(save, deed));
            }
        }
        return list;
    }

    /// <summary>The party's expedition is over. Home with it: what it showed proves its projects. Either
    /// way nothing is left to count twice. Returns what to say.</summary>
    public static List<string> Settle(GuildSaveData save, string partyId, bool extracted)
    {
        var lines = new List<string>();
        if (save?.Cycle?.ProjectNotes == null)
        {
            return lines;
        }
        var shown = Shown(save, partyId);
        Forget(save.Cycle, partyId);
        foreach (var (def, route) in shown)
        {
            string line = extracted
                ? CampusProjects.SettleRoute(save, def.Id, route.Id, $"{partyId}:{route.Event}")
                : $"{def.Name}: what you did for it counts only if the party comes home. You can do it again on another expedition.";
            if (line != null)
            {
                lines.Add(line);
            }
        }
        return lines;
    }

    /// <summary>A party sets out: only a step through the Sigil comes before the expedition it is part
    /// of.</summary>
    public static void SetOut(CycleState cycle, string partyId)
        => cycle?.ProjectNotes?.RemoveAll(t => Read(t) is not { } n || n.party == partyId && n.deed != SigilVisit);

    private static void Forget(CycleState cycle, string partyId)
        => cycle.ProjectNotes.RemoveAll(t => Read(t) is not { } n || n.party == partyId);

    // ── The notes ────────────────────────────────────────────────────────

    private static bool Enough(string deed, List<(string deed, string detail)> notes) => deed switch
    {
        FolioHalves => notes.Exists(n => n.deed == deed && n.detail.EndsWith(Top, StringComparison.Ordinal)
                                         && notes.Contains((deed, n.detail[..^Top.Length] + Bottom))),
        TwoGlassSpells => notes.FindAll(n => n.deed == deed).Count >= 2,   // a note is never written twice
        _ => true,
    };

    private static bool Add(GuildSaveData save, string partyId, string deed, string detail, string state)
    {
        if (string.IsNullOrEmpty(partyId) || !IsWanted(save, deed))
        {
            return false;
        }
        save.Cycle.ProjectNotes ??= new List<string>();
        string note = $"{partyId}|{deed}|{detail}|{state}";
        if (save.Cycle.ProjectNotes.Contains(note))
        {
            return false;
        }
        save.Cycle.ProjectNotes.Add(note);
        SaveManager.MarkDirty();
        GD.Print($"[CampusProjects] Noted {note}.");
        return true;
    }

    private static List<(string deed, string detail)> Notes(CycleState cycle, string partyId, string state)
    {
        var list = new List<(string, string)>();
        foreach (string text in cycle?.ProjectNotes ?? new List<string>())
        {
            if (Read(text) is { } n && n.party == partyId && n.state == state)
            {
                list.Add((n.deed, n.detail));
            }
        }
        return list;
    }

    private static (string party, string deed, string detail, string state)? Read(string text)
    {
        string[] f = (text ?? "").Split('|');
        return f.Length == 4 ? (f[0], f[1], f[2], f[3]) : null;
    }
}
