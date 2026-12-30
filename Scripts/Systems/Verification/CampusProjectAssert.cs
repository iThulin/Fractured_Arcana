using Godot;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

// ============================================================
// CampusProjectAssert.cs
//
// Purpose:        Assertions for the campus projects: the two saved
//                 structs and the timeline's new fields round-trip, an
//                 older save reads with safe defaults, and the rules hold
//                 (the founding purse builds once, a deposit is never
//                 shrunk or taken back, a proof counts once, a claim is
//                 settled or lost once, a ruin keeps its rank).
//
//                 Everything runs on a guild made here. The one step that
//                 raises a quest event runs only with no guild loaded.
// Layer:          Verification
// Collaborators:  CampusProjects.cs, CampusFunds.cs,
//                 CampusConstruction.cs, CampusMeals.cs, ReliefDrill.cs,
//                 SaveFileAssert.cs (--verify-saves)
// See:            docs/eternal_academy_v1.md section 9
// ============================================================

public static class CampusProjectAssert
{
    private const string Library = "arcane_library_2";
    private const string Party = "p1";

    private static StringBuilder _sb;
    private static bool _ok;

    public static bool AssertAll()
    {
        _sb = new StringBuilder("=== CAMPUS PROJECT ASSERTIONS ===\n");
        _ok = true;
        AssertRoundTrip();
        AssertFunds();
        AssertDefinitions();
        AssertDeposits();
        AssertProof();
        AssertClaims();
        AssertDeeds();
        AssertCourts();
        AssertDistricts();
        AssertRuins();
        AssertMeals();
        AssertDrill();
        _sb.AppendLine(_ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(_sb.ToString());
        if (!_ok)
        {
            GD.PushError("[CampusProjectAssert] FAILED. See Output panel.");
        }
        return _ok;
    }

    private static void Check(string what, bool pass)
    {
        _ok &= pass;
        if (!pass)
        {
            _sb.AppendLine($"    FAIL: {what}");
        }
    }

    private static T RoundTrip<T>(T value)
        => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, SaveManager.JsonOptions), SaveManager.JsonOptions);

    /// <summary>A guild with both tier 1 buildings standing and this much in the wallet.</summary>
    private static GuildSaveData Guild(int gold, int materials)
    {
        var save = new GuildSaveData { Ledger = new EternalLedger(), Cycle = new CycleState { CycleNumber = 3 } };
        save.Cycle.Gold = gold;
        save.Cycle.BuildMaterials = materials;
        foreach (string id in new[] { "arcane_library", "training_grounds" })
        {
            save.Buildings.Add(new BuildingSaveData { Id = id, Name = id, Tier = 1, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        }
        return save;
    }

    private static void AssertRoundTrip()
    {
        var ledger = new EternalLedger();
        ledger.Campus.PinnedProjectId = Library;
        ledger.Campus.Projects[Library] = new ProjectProgress
        {
            GoldPaid = 11, MaterialsPaid = 12, QuotedGold = 140, QuotedMaterials = 100, RouteId = "original",
            CreditGold = 13, CreditMaterials = 14, EvidenceId = "3:p1:cargo", StartedTimeline = 2, CompletedTimeline = 4,
            Endorsements = new List<string> { "north", "south:paid" },
        };
        ledger.Buildings.Add(new BuildingSaveData { Id = "arcane_library", RuinedAtTier = 2 });
        var back = RoundTrip(ledger);
        Check("ledger.PinnedProjectId", back.Campus.PinnedProjectId == Library);
        Check("ledger.Projects", back.Campus.Projects.TryGetValue(Library, out var p) && p.GoldPaid == 11 && p.MaterialsPaid == 12
              && p.QuotedGold == 140 && p.QuotedMaterials == 100 && p.RouteId == "original" && p.CreditGold == 13
              && p.CreditMaterials == 14 && p.EvidenceId == "3:p1:cargo" && p.StartedTimeline == 2 && p.CompletedTimeline == 4
              && p.Endorsements.Count == 2 && p.Endorsements[1] == "south:paid");
        Check("building.RuinedAtTier", back.Buildings[0].RuinedAtTier == 2);

        var cycle = new CycleState { Gold = 90, BuildMaterials = 80 };
        cycle.RestrictedGold = 40;
        cycle.RestrictedMaterials = 30;
        cycle.FoundingGoldLeft = 20;
        cycle.FoundingMaterialsLeft = 10;
        cycle.ProjectLeads[Party] = "arcane_library_2|4|5";
        cycle.ProjectClaims.Add("p1|arcane_library_2|copy|held");
        cycle.ProjectNotes.Add("p1|two_glass_spells|spark|held");
        cycle.MealPlan = CampusMeals.Supper;
        cycle.PartyMeals[Party] = "supper:1";
        var c = RoundTrip(cycle);
        Check("cycle wallet", c.Gold == 90 && c.BuildMaterials == 80 && c.RestrictedGold == 40 && c.RestrictedMaterials == 30
              && c.FoundingGoldLeft == 20 && c.FoundingMaterialsLeft == 10);
        Check("cycle project fields", c.ProjectLeads[Party] == "arcane_library_2|4|5" && c.ProjectClaims.Count == 1
              && c.ProjectNotes.Count == 1 && c.ProjectNotes[0] == "p1|two_glass_spells|spark|held"
              && c.MealPlan == CampusMeals.Supper && c.PartyMeals[Party] == "supper:1");

        var old = JsonSerializer.Deserialize<CycleState>("{\"gold\":50,\"buildMaterials\":60}", SaveManager.JsonOptions);
        Check("an older timeline keeps its wallet, all of it good for building",
              old.Gold == 50 && old.BuildMaterials == 60 && old.RestrictedGold == 0 && old.RestrictedMaterials == 0 && old.ProjectClaims.Count == 0
              && old.ProjectNotes.Count == 0);
        var oldLedger = JsonSerializer.Deserialize<EternalLedger>("{}", SaveManager.JsonOptions);
        Check("an older ledger has no projects", oldLedger.Campus != null && oldLedger.Campus.Projects.Count == 0);
    }

    private static void AssertFunds()
    {
        // The first timeline: the grant builds. Spending it uses up the allowance.
        var first = Guild(100, 60);
        first.Cycle.FoundingGoldLeft = 100;
        first.Cycle.FoundingMaterialsLeft = 60;
        Check("the founding grant builds", CampusFunds.SpendCapital(first, 70, 60));
        Check("and is used up", first.Cycle.FoundingGoldLeft == 30 && first.Cycle.FoundingMaterialsLeft == 0);

        // The next one: only what was left of the first grant builds.
        var second = Guild(100, 60);
        CampusFunds.RestrictGrant(first.Cycle, second.Cycle);
        Check("a later grant is restricted", CampusFunds.CapitalGold(second) == 30 && CampusFunds.CapitalMaterials(second) == 0);
        second.Gold += 50;
        Check("earned gold builds", CampusFunds.CapitalGold(second) == 80);
        second.Gold -= 60;
        Check("ordinary spending uses the restricted part first", second.Cycle.RestrictedGold == 10 && CampusFunds.CapitalGold(second) == 80);
        Check("too much is refused and takes nothing", !CampusFunds.SpendCapital(second, 81, 0) && second.Gold == 90);
        Check("capital leaves the restricted part", CampusFunds.SpendCapital(second, 80, 0) && second.Gold == 10 && second.Cycle.RestrictedGold == 10);

        // Restarting without playing never adds capital.
        var third = Guild(100, 60);
        CampusFunds.RestrictGrant(second.Cycle, third.Cycle);
        Check("an empty allowance stays empty", CampusFunds.CapitalGold(third) == 0 && CampusFunds.CapitalMaterials(third) == 0);
    }

    private static void AssertDefinitions()
    {
        Check($"every project loads ({CampusProjects.All().Count})", CampusProjects.All().Count == 25);
        foreach (var def in CampusProjects.All())
        {
            Check($"{def.Id} is sound", CampusProjects.Fault(def) == null);
            Check($"{def.Id}: its site's encounter exists", !def.IsLandmark || NarrativeEncounterLoader.FindGenericById(def.EncounterId) != null);
            foreach (var r in def.Routes)
            {
                Check($"{def.Id}.{r.Id}: its negotiation exists", r.Negotiation == "" || NegotiationEncounterLoader.Load(r.Negotiation) != null);
            }
        }
        foreach (var building in BuildingDatabase.LoadAll())
        {
            foreach (var tier in building.Tiers)
            {
                Check($"{building.Id} tier {tier.Tier}: its project exists", tier.ProjectId == "" || CampusProjects.Get(tier.ProjectId) != null);
                Check($"{building.Id} tier {tier.Tier}: a new guild cannot buy it before an expedition",
                      tier.GoldCost + tier.EffectiveMaterialsCost == 0 || tier.EffectiveMaterialsCost > SaveManager.FoundingMaterials);
                bool seat = building.Id == "crucible_of_storms";
                Check($"{building.Id} tier {tier.Tier}: a shared tier 2 or 3 is a project", tier.Tier == 1 || seat || tier.ProjectId != "");
            }
        }
    }

    private static void AssertDeposits()
    {
        var save = Guild(200, 200);
        var def = CampusProjects.Get(Library);
        Check("the project is open", CampusProjects.IsOpen(save, def));
        Check("no overpayment", CampusProjects.TryContribute(save, Library, 141, 0) == null && save.Gold == 200);
        Check("no negative payment", CampusProjects.TryContribute(save, Library, -5, 10) == null && save.Gold == 200);
        Check("a part payment", CampusProjects.TryContribute(save, Library, 40, 30) != null && save.Gold == 160 && save.BuildMaterials == 170);
        Check("the rest is still owed", CampusProjects.Remaining(save, def) == (100, 70));

        // The next timeline: a new wallet, the same deposit.
        save.Cycle = new CycleState { CycleNumber = 4, Gold = 500, BuildMaterials = 500 };
        Check("the deposit outlives the timeline", CampusProjects.Remaining(save, def) == (100, 70));
        Check("paid in full", CampusProjects.TryContribute(save, Library, 100, 70) != null && CampusProjects.Remaining(save, def) == (0, 0));
        Check("paid is not finished", CampusConstruction.CannotBuildReason(save, "arcane_library") != null);
        CampusProjects.SettleRoute(save, Library, "copy", "test");
        Check("a proof after full payment credits nothing", CampusProjects.Progress(save, Library).CreditMaterials == 0);
        Check("paid and proved can be finished", CampusConstruction.CannotBuildReason(save, "arcane_library") == null);
        CampusBuildings.Find(save, "arcane_library").CurrentIntegrity = 5;
        Check("but not while damaged", CampusConstruction.CannotBuildReason(save, "arcane_library") != null);
        CampusBuildings.Find(save, "arcane_library").CurrentIntegrity = 20;
        if (SaveManager.ActiveSave == null)
        {
            int gold = save.Gold;
            Check("finishing is free", CampusConstruction.TryBuildOrUpgrade(save, "arcane_library") && save.Gold == gold
                  && CampusBuildings.BuiltTier(save, "arcane_library") == 2);
            Check("and closes it", !CampusProjects.IsOpen(save, def) && CampusProjects.Progress(save, Library).CompletedTimeline == 4);
        }
    }

    private static void AssertProof()
    {
        var save = Guild(200, 200);
        var def = CampusProjects.Get(Library);
        Check("cargo credits 40 materials", CampusProjects.SettleRoute(save, Library, "original", "a") != null
              && CampusProjects.Remaining(save, def) == (140, 60));
        Check("a second proof is refused", CampusProjects.SettleRoute(save, Library, "rights", "b") == null
              && CampusProjects.Remaining(save, def) == (140, 60));
        var bought = Guild(200, 200);
        CampusProjects.SettleRoute(bought, Library, "rights", "a", paidFor: true);
        Check("bought access proves and credits nothing", CampusProjects.IsQualified(bought, def) && CampusProjects.Remaining(bought, def) == (140, 100));
        var near = Guild(200, 200);
        CampusProjects.TryContribute(near, Library, 0, 90);
        CampusProjects.SettleRoute(near, Library, "original", "a");
        Check("a credit stops at what is owed", CampusProjects.Progress(near, Library).CreditMaterials == 10);
    }

    private static void AssertClaims()
    {
        var save = Guild(200, 200);
        CampusProjects.StakeClaim(save.Cycle, Party, Library, "original", 4, 5);
        Check("a fight elsewhere settles nothing", CampusProjects.ResolveStake(save.Cycle, Party, 6, 5, true) == null
              && CampusProjects.Claims(save.Cycle, Party).Count == 1);
        Check("a withdrawal drops it", CampusProjects.ResolveStake(save.Cycle, Party, 4, 5, false) == null
              && CampusProjects.Claims(save.Cycle, Party).Count == 0);
        CampusProjects.StakeClaim(save.Cycle, Party, Library, "original", 4, 5);
        Check("a win puts it in hand", CampusProjects.ResolveStake(save.Cycle, Party, 4, 5, true)?.RouteId == "original");
        CampusProjects.HoldClaim(save.Cycle, "p2", Library, "copy");
        Check("a lost party loses only its own", CampusProjects.SettleClaims(save, Party, false, out _).Count == 1
              && !CampusProjects.IsQualified(save, CampusProjects.Get(Library)) && CampusProjects.Claims(save.Cycle, "p2").Count == 1);
        Check("coming home settles it", CampusProjects.SettleClaims(save, "p2", true, out int days).Count == 1 && days == 2
              && CampusProjects.IsQualified(save, CampusProjects.Get(Library)));
        Check("and only once", CampusProjects.SettleClaims(save, "p2", true, out _).Count == 0);
    }

    private static void AssertDeeds()
    {
        // No tier may depend on a friendly court: each has a route that asks nothing of one.
        foreach (var def in CampusProjects.All())
        {
            Check($"{def.Id} can be proved with every court hostile", def.IsLandmark || def.Routes.Exists(r =>
                r.Pattern != CampusProjects.PatternAccord
                && r.Event != CampusMilestones.PatronSworn && r.Event != CampusMilestones.TrustedParley));
        }

        var save = Guild(0, 0);
        save.Buildings.Add(new BuildingSaveData { Id = "scriptorum", Name = "s", Tier = 1, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        CampusBuildings.Find(save, "training_grounds").Tier = 2;
        const string Yard = "training_grounds_3";
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoGlassSpells, "spark");
        Check("a deed nobody asked for is not noted", save.Cycle.ProjectNotes.Count == 0);

        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "brace");
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "brace");
        Check("one maneuver twice is not two", CampusMilestones.FightOver(save, Party, true).Count == 0 && save.Cycle.ProjectNotes.Count == 0);
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "lunge");
        Check("nor are two in two battles", CampusMilestones.FightOver(save, Party, true).Count == 0);
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "brace");
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "lunge");
        Check("a fight not won shows nothing", CampusMilestones.FightOver(save, Party, false).Count == 0 && save.Cycle.ProjectNotes.Count == 0);
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "brace");
        CampusMilestones.NoteFight(save, Party, CampusMilestones.TwoManeuvers, "lunge");
        Check("two in one won battle do", CampusMilestones.FightOver(save, Party, true).Exists(d => d.Id == Yard));

        CampusMilestones.OnTheRoad(save, Party, CampusMilestones.FolioHalves, "spark:top");
        CampusMilestones.OnTheRoad(save, Party, CampusMilestones.FolioHalves, "ember:bottom");
        Check("halves of two cards are not one folio", !CampusMilestones.Shown(save, Party).Exists(s => s.def.Id == "scriptorum_2"));
        CampusMilestones.OnTheRoad(save, Party, CampusMilestones.FolioHalves, "spark:bottom");
        Check("both halves of one card are", CampusMilestones.Shown(save, Party).Exists(s => s.def.Id == "scriptorum_2"));

        var lost = RoundTrip(save.Cycle);
        Check("a failed expedition proves nothing", CampusMilestones.Settle(save, Party, false).Count == 2
              && !CampusProjects.IsQualified(save, CampusProjects.Get(Yard)) && save.Cycle.ProjectNotes.Count == 0);
        save.Cycle = lost;
        Check("coming home proves both", CampusMilestones.Settle(save, Party, true).Count == 2
              && CampusProjects.Progress(save, Yard).CreditMaterials == 40 && CampusProjects.Progress(save, "scriptorum_2").CreditMaterials == 25);

        save.Buildings.Add(new BuildingSaveData { Id = "dissolution_chamber", Name = "d", Tier = 1, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        Check("a deed at the campus counts at once, and once", CampusMilestones.Achieved(save, CampusMilestones.CardDisenchanted).Count == 1
              && CampusMilestones.Achieved(save, CampusMilestones.CardDisenchanted).Count == 0);
    }

    private static void AssertCourts()
    {
        const string Seat = "grand_hall_3";
        foreach (bool bought in new[] { false, true })
        {
            var save = Guild(0, 0);
            save.Buildings.Add(new BuildingSaveData { Id = "grand_hall", Name = "g", Tier = 2, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
            var def = CampusProjects.Get(Seat);
            Check("one court is not enough", CampusProjects.Endorse(save, Seat, "endorsements", "north", "a", bought) != null && !CampusProjects.IsQualified(save, def));
            Check("the same court does not count twice", CampusProjects.Endorse(save, Seat, "endorsements", "north", "a", false) == null);
            save.Cycle = new CycleState { CycleNumber = 5 };
            Check("a second court in a later timeline settles it", CampusProjects.Endorse(save, Seat, "endorsements", "south", "b", false) != null
                  && CampusProjects.IsQualified(save, def) && CampusProjects.Progress(save, Seat).CreditGold == (bought ? 0 : 60));
        }
    }

    private static void AssertDistricts()
    {
        var map = CampusMapSaveData.GenerateDefault();
        Check("the first district costs 120", map.NextDistrictCost() == 120);
        Check("a district has to touch the campus", map.CanAnnex(1, 1) && !map.CanAnnex(-2, -2) && !map.CanAnnex(0, 0));
        int tiles = map.Tiles.Count;
        int gain = map.TilesGained(1, 1);
        Check("looking at a district changes nothing", map.Tiles.Count == tiles && map.NextDistrictCost() == 120);
        map.UnlockDistrict(1, 1);
        Check($"it adds what it said ({gain})", map.Tiles.Count == tiles + gain && gain >= 7);
        Check("the second costs 180", map.NextDistrictCost() == 180);
        map.UnlockDistrict(-1, 0);
        Check("the rest cost 250", map.NextDistrictCost() == 250);
        map.UnlockDistrict(0, -1);
        Check("and stay there", map.NextDistrictCost() == 250);
    }

    private static void AssertRuins()
    {
        var save = Guild(0, 500);
        var bs = CampusBuildings.Find(save, "training_grounds");
        bs.Tier = 2;
        Check("destroyed", bs.ApplyDamage(50) && bs.Tier == 0 && bs.RuinedAtTier == 2);
        Check("a ruin is not for sale", CampusConstruction.CannotBuildReason(save, "training_grounds") != null
              && !CampusConstruction.Unbuilt(save).Exists(u => u.save.Id == "training_grounds"));
        Check("its project stays finished", CampusProjects.IsComplete(save, CampusProjects.Get("training_grounds_2")));
        int cost = CampusConstruction.RebuildCost(bs);
        Check($"rebuilding costs 60 to 120 and a little ground ({cost})", cost is >= 60 and <= 200);
        Check("it comes back at its rank", CampusConstruction.TryRebuild(save, "training_grounds") && bs.Tier == 2
              && bs.IsPlaced && bs.CurrentIntegrity == bs.MaxIntegrity && bs.RuinedAtTier == 0 && save.BuildMaterials == 500 - cost);
    }

    private static void AssertMeals()
    {
        var save = Guild(0, 0);
        save.Cycle.MealPlan = CampusMeals.Supper;
        CampusMeals.Pack(save, Party);
        Check("no Refectory, no meal", CampusMeals.Serve(save.Cycle, Party) == 0);
        save.Ledger.MetaNarrativeFlags.Add(CampusMeals.RestoredFlag);
        CampusMeals.Pack(save, Party);
        Check("supper serves twice", CampusMeals.Serve(save.Cycle, Party) == 5 && CampusMeals.Serve(save.Cycle, Party) == 5
              && CampusMeals.Serve(save.Cycle, Party) == 0);
        Check("a serving rounds up, stops at full, and raises nobody", CampusMeals.Healed(3, 18, 10) == 5
              && CampusMeals.Healed(17, 18, 10) == 18 && CampusMeals.Healed(0, 18, 10) == 0 && CampusMeals.Healed(-1, 18, 10) == -1);
    }

    private static void AssertDrill()
    {
        Vector2I a = new(1, 1), b = new(2, 1), off = new(5, 5);
        var marks = new List<Vector2I> { a, b };
        var watch = ReliefDrill.FirstWatch(marks, new Dictionary<string, Vector2I> { ["x"] = a, ["y"] = off });
        Check("drill: one on a mark", watch.Count == 1 && watch[a] == "x");
        Check("drill: nobody on a mark", ReliefDrill.FirstWatch(marks, new Dictionary<string, Vector2I> { ["x"] = off }).Count == 0);
        Check("drill: relieved", ReliefDrill.Relieved(watch, new Dictionary<string, Vector2I> { ["x"] = off, ["y"] = a }));
        Check("drill: the other mark does not count", !ReliefDrill.Relieved(watch, new Dictionary<string, Vector2I> { ["x"] = off, ["y"] = b }));
        Check("drill: nobody moved", !ReliefDrill.Relieved(watch, new Dictionary<string, Vector2I> { ["x"] = a, ["y"] = off }));
        Check("drill: the first is down", !ReliefDrill.Relieved(watch, new Dictionary<string, Vector2I> { ["y"] = a }));
        var pair = ReliefDrill.Pair(Guild(0, 0));
        Check("drill: two are lent", pair.Count == 2 && pair[0].Id != pair[1].Id && pair.TrueForAll(c => c.Id.StartsWith("drill_") && c.TrainedStanceIds.Count > 0));
    }
}
