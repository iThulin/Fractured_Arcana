using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

// ============================================================
// CampusServicesAssert.cs
//
// Purpose:        Assertions for the restored landmarks and the way back
//                 from ruin: the new saved fields round-trip and read
//                 safely from an older save, all six doors open from
//                 their flags in any order, each limited service is used
//                 once, a layout is applied whole or not at all, and a
//                 guild with nothing can always raise a ruin and reopen
//                 an overrun hall.
//
//                 Everything runs on a guild made here.
// Layer:          Verification
// Collaborators:  CampusLandmarkServices.cs, AcademyWakes.cs,
//                 CampusRecovery.cs, YearTurn.cs, SaveFileAssert.cs
//                 (--verify-saves)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

public static class CampusServicesAssert
{
    private const string Party = "p1";
    private const string Library = "arcane_library";
    private const string Yard = "training_grounds";

    private static StringBuilder _sb;
    private static bool _ok;

    public static bool AssertAll()
    {
        _sb = new StringBuilder("=== CAMPUS SERVICES ASSERTIONS ===\n");
        _ok = true;
        AssertRoundTrip();
        AssertDoors();
        AssertBelfry();
        AssertInfirmary();
        AssertObservatory();
        AssertGatehouse();
        AssertLibraryWing();
        AssertWakes();
        AssertLayouts();
        AssertRecovery();
        AssertCleansing();
        _sb.AppendLine(_ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(_sb.ToString());
        if (!_ok)
        {
            GD.PushError("[CampusServicesAssert] FAILED. See Output panel.");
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

    private static GuildSaveData Guild(params string[] restored)
    {
        var save = new GuildSaveData { Ledger = new EternalLedger(), Cycle = new CycleState { CycleNumber = 3 } };
        save.Cycle.Calendar = new CalendarState { CurrentLunation = 4 };
        save.Ledger.CampusMap = CampusMapSaveData.GenerateDefault();
        foreach (string id in restored)
        {
            Restore(save, id);
        }
        return save;
    }

    private static void Restore(GuildSaveData save, string id)
        => save.Ledger.MetaNarrativeFlags.Add(CampusLandmarkRegistry.Get(id).RestoredFlag);

    /// <summary>A building on open ground of the default campus.</summary>
    private static BuildingSaveData Stand(GuildSaveData save, string id, int tier, int q = 0, int r = 0)
    {
        var b = new BuildingSaveData { Id = id, Name = id, Tier = tier, Q = q, R = r, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 };
        save.Buildings.Add(b);
        return b;
    }

    private static void AssertRoundTrip()
    {
        var cycle = new CycleState
        {
            InfirmaryMoon = 3, RecoveryMoon = 4, CleansingMoon = 5, StudiedFaction = "hess", GatehouseSpent = true, LibraryWingSpent = true,
            CampusFight = "recover|arcane_library",
        };
        cycle.PartyStudies[Party] = "wenna";
        var c = RoundTrip(cycle);
        Check("the timeline's fields", c.InfirmaryMoon == 3 && c.RecoveryMoon == 4 && c.CleansingMoon == 5 && c.StudiedFaction == "hess"
              && c.GatehouseSpent && c.LibraryWingSpent && c.CampusFight == "recover|arcane_library" && c.PartyStudies[Party] == "wenna");

        var ledger = new EternalLedger();
        ledger.Campus.CelebrationSeen = true;
        ledger.Campus.Chairs.AddRange(new[] { "Wren", "", "Ash" });
        ledger.Campus.DoctrineLayouts.Add(new Dictionary<string, string> { [Library] = "chancery" });
        ledger.Buildings.Add(new BuildingSaveData { Id = Library, RuinedAtTier = 2, RecoveryPaid = 40 });
        var back = RoundTrip(ledger);
        Check("the ledger's fields", back.Campus.CelebrationSeen && back.Campus.Chairs.SequenceEqual(new[] { "Wren", "", "Ash" })
              && back.Campus.DoctrineLayouts.Count == 1 && back.Campus.DoctrineLayouts[0][Library] == "chancery"
              && back.Buildings[0].RecoveryPaid == 40);

        var old = JsonSerializer.Deserialize<CycleState>("{\"gold\":50}", SaveManager.JsonOptions);
        var oldLedger = JsonSerializer.Deserialize<EternalLedger>("{\"campus\":{\"pinnedProjectId\":\"\"}}", SaveManager.JsonOptions);
        Check("an older save reads safely", old.InfirmaryMoon == 0 && old.StudiedFaction == "" && old.PartyStudies.Count == 0 && old.CampusFight == ""
              && !oldLedger.Campus.CelebrationSeen && oldLedger.Campus.Chairs.Count == 0 && oldLedger.Campus.DoctrineLayouts.Count == 0);

        cycle.Calendar = new CalendarState { CurrentLunation = 1 };
        YearTurn.Rebase(cycle, 12);
        Check("a new year frees every once-a-moon use", cycle.InfirmaryMoon == 0 && cycle.RecoveryMoon == 0 && cycle.CleansingMoon == 0);
    }

    /// <summary>A13: restored in reverse order on an old save, by the permanent flags alone.</summary>
    private static void AssertDoors()
    {
        var save = Guild();
        Check("nothing is open before", CampusLandmarkServices.Six.All(id => CampusLandmarkServices.Door(save, id) == null) && CampusLandmarkServices.Met(save) == 0);
        var umbrella = QuestLoader.LoadAll().Find(q => q.Id == "q_the_academy_wakes");
        Check("the umbrella quest waits for a first visit", QuestTracker.StatusOf(umbrella, save) == QuestStatus.Locked);
        save.Ledger.MetaNarrativeFlags.Add("campus_library_b1");
        Check("any landmark's first step shows it", QuestTracker.StatusOf(umbrella, save) == QuestStatus.Active);
        foreach (string id in CampusLandmarkServices.Six.Reverse())
        {
            Check($"{id}: not celebrated early", !AcademyWakes.Awake(save));
            Restore(save, id);
            var door = CampusLandmarkServices.Door(save, id);
            Check($"{id} is a door", door?.Page.Choices.Count > 0 && door.Page.Body.Length > 0);
            Check($"{id} is not asked for again in a later timeline", CampusLandmarkRegistry.Get(id).GetEncounter(save.HasFlag) == null);
        }
        Check("the Refectory last still wakes it", AcademyWakes.CelebrationDue(save) && QuestTracker.StatusOf(umbrella, save) == QuestStatus.Complete);
        save.Ledger.Campus.CelebrationSeen = true;
        Check("it is celebrated once", !AcademyWakes.CelebrationDue(save));
        foreach (var def in CampusProjects.All().Where(d => d.IsLandmark))
        {
            var lm = CampusLandmarkRegistry.Get(def.LandmarkId);
            Check($"{def.Id}: the project and the landmark agree", lm != null && lm.RestoredFlag == def.RestoredFlag
                  && lm.Beats.Exists(b => b.Encounter.Choices.Exists(c => c.RequiredFlag == def.EvidenceFlag))
                  && NarrativeEncounterLoader.FindGenericById(def.EncounterId).Choices.Exists(c => c.SetMetaFlags.Contains(def.EvidenceFlag)));
        }
        Check("five landmarks can be pinned", CampusProjects.All().Count(d => d.IsLandmark) == 5);
    }

    private static void AssertBelfry()
    {
        var save = Guild(CampusLandmarkServices.Belfry);
        Check("no Sigil, no risk", CampusLandmarkServices.HighestRisk(save) == null);
        Stand(save, TeleportSigil.Id, 1);
        foreach (string id in new[] { "a", "b", "c" })
        {
            save.Cycle.Kingdoms[id] = new KingdomState { DisplayName = id };
        }
        save.Cycle.PortalKnowledge = new Dictionary<string, int> { ["a"] = 1, ["b"] = 3, ["c"] = 0 };
        Check("the court that knows most is named", CampusLandmarkServices.HighestRisk(save) is { kingdomId: "b", known: 3 });
        Check("its page says so", CampusLandmarkServices.Door(save, CampusLandmarkServices.Belfry).Page.Body.Contains("They know 3 of the 4 parts"));
    }

    private static void AssertInfirmary()
    {
        var save = Guild(CampusLandmarkServices.Infirmary);
        save.Companions.Add(new Companion { Id = "hurt", Name = "Hurt", IsRecruited = true, InjuredLunationsRemaining = 2 });
        save.Companions.Add(new Companion { Id = "dead", Name = "Dead", IsRecruited = true, IsPermadead = true, InjuredLunationsRemaining = 1 });
        Check("the dead are not patients", CampusLandmarkServices.Patients(save).Count == 1 && CampusLandmarkServices.Treat(save, "dead") == null);
        Check("one moon sooner", CampusLandmarkServices.Treat(save, "hurt") != null && save.Companions[0].InjuredLunationsRemaining == 1);
        Check("once a moon", CampusLandmarkServices.Treat(save, "hurt") == null && save.Companions[0].InjuredLunationsRemaining == 1);
        save.Cycle.Calendar.CurrentLunation++;
        Check("again the next moon, down to nothing", CampusLandmarkServices.Treat(save, "hurt") != null && save.Companions[0].InjuredLunationsRemaining == 0
              && CampusLandmarkServices.Patients(save).Count == 0);
    }

    private static void AssertObservatory()
    {
        var save = Guild();
        save.Cycle.StudiedFaction = "hess";
        CampusLandmarkServices.PackStudy(save, Party);
        Check("no Observatory, no study", save.Cycle.PartyStudies.Count == 0);
        Restore(save, CampusLandmarkServices.Observatory);
        int before = CampusLandmarkServices.Door(save, CampusLandmarkServices.Observatory).Acts.Count;
        save.Ledger.RecordDeed(MarginaliaService.DeedKey("wenna"), 1);
        var door = CampusLandmarkServices.Door(save, CampusLandmarkServices.Observatory);
        Check("only a faction on record can be studied", before == 0 && door.Acts.Count == 1);
        door.Acts.Values.First()();
        CampusLandmarkServices.PackStudy(save, Party);
        Check("a party sets out with it", save.Cycle.PartyStudies[Party] == "wenna");
        Check("the Hall of Records is still there", door.Records != null && CampusLocationRegistry.ForLandmark(CampusLandmarkServices.Observatory).Panel == CampusPanelId.Records);
    }

    private static void AssertGatehouse()
    {
        var save = Guild();
        var hall = Stand(save, Library, 1);
        TeleportSigil.DamageBuilding(save, Library, 5);
        Check("no wards, full damage", hall.CurrentIntegrity == 15);
        Restore(save, CampusLandmarkServices.Gatehouse);
        TeleportSigil.DamageBuilding(save, Library, 0);
        TeleportSigil.DamageBuilding(save, "nowhere", 10);
        TeleportSigil.DamageBuilding(save, Library, 3, warded: false);
        Check("nothing hit, or hit by your own hand, spends nothing", hall.CurrentIntegrity == 12 && CampusLandmarkServices.WardLeft(save) == 10);
        TeleportSigil.DamageBuilding(save, Library, 14);
        Check("the first hit is cut by 10", hall.CurrentIntegrity == 8 && CampusLandmarkServices.WardLeft(save) == 0);
        TeleportSigil.DamageBuilding(save, Library, 4);
        Check("and only the first", hall.CurrentIntegrity == 4);
    }

    private static void AssertLibraryWing()
    {
        var save = Guild(CampusLandmarkServices.LibraryWing);
        var hall = Stand(save, Library, 1);
        var preview = CampusLandmarkServices.Preview(save);
        Check("a card is previewed, and it could be commissioned", preview == null || CardCommissionService.IsCommissionable(save, preview));
        hall.Tier = 2;
        save.Ledger.CardCommissions = new List<CardCommission>
        {
            new() { BlueprintId = "x_one", LunationsRemaining = 2, GoldPaid = 250 }, new() { BlueprintId = "x_two", LunationsRemaining = 1 },
        };
        var one = save.Ledger.CardCommissions[0];
        hall.ApplyDamage(50);
        CardCommissionService.TickLunation(save);
        Check("a ruined Library pauses research", CardCommissionService.Paused(save) && one.LunationsRemaining == 2 && one.GoldPaid == 250
              && save.Ledger.CardCommissions.Count == 2 && CampusLandmarkServices.Hurry(save, one) == null && !save.Cycle.LibraryWingSpent);
        save.BuildMaterials = 500;
        CampusConstruction.TryRebuild(save, Library);
        Check("a working one goes on", !CardCommissionService.Paused(save));
        Check("a commission is a moon closer", CampusLandmarkServices.Hurry(save, one) != null && one.LunationsRemaining == 1);
        Check("once a timeline", CampusLandmarkServices.Hurry(save, one) == null);
        save.Cycle.LibraryWingSpent = false;
        Check("at zero it arrives", CampusLandmarkServices.Hurry(save, one) != null && !save.Ledger.CardCommissions.Contains(one)
              && save.Ledger.UnlockedCardBlueprintIds.Contains("x_one"));
    }

    private static void AssertWakes()
    {
        var save = Guild();
        AcademyWakes.NameChair(save, 0, "Wren");
        Check("no chairs before the academy wakes", AcademyWakes.Chair(save, 0) == "");
        foreach (string id in CampusLandmarkServices.Six)
        {
            Restore(save, id);
        }
        AcademyWakes.NameChair(save, 2, "  " + new string('a', 40));
        Check("a name is trimmed to fit", AcademyWakes.Chair(save, 2).Length == AcademyWakes.ChairNameLength && AcademyWakes.Chair(save, 0) == "");
        AcademyWakes.NameChair(save, 2, "");
        Check("a chair can be opened again", AcademyWakes.Chair(save, 2) == "" && save.Ledger.Campus.Chairs.Count == 3);
    }

    private static void AssertLayouts()
    {
        var save = Guild(CampusLandmarkServices.Six);
        Stand(save, Charters.GrandHallId, 2);
        var halls = BuildingDatabase.LoadAll().Where(t => !t.IsSchoolSeat && t.Id != Charters.GrandHallId
            && Charters.DoctrineTier(t)?.Doctrines.Count(d => !d.IsBlocked) >= 2).OrderBy(t => t.Id, System.StringComparer.Ordinal).Take(3).ToList();
        Check("three halls with two doctrines each", halls.Count == 3);
        if (halls.Count < 3)
        {
            return;
        }
        foreach (var t in halls)
        {
            Stand(save, t.Id, 3);
        }
        string First(int i) => Charters.DoctrineTier(halls[i]).Doctrines.Where(d => !d.IsBlocked).ElementAt(0).Id;
        string Second(int i) => Charters.DoctrineTier(halls[i]).Doctrines.Where(d => !d.IsBlocked).ElementAt(1).Id;
        string Now() => string.Join(",", save.Cycle.Charters.Select(c => $"{c.BuildingId}:{c.DoctrineId}").OrderBy(x => x, System.StringComparer.Ordinal));

        int slots = Charters.Slots(save);
        Check("two places in a tier 2 hall", slots == 2);
        Check("nothing chosen, nothing to save", !AcademyWakes.SaveLayout(save, 0) && AcademyWakes.Preview(save, 0).Refusal != null);
        Charters.TryCharter(save, halls[0].Id, First(0));
        Charters.TryCharter(save, halls[1].Id, First(1));
        Check("a layout is saved", AcademyWakes.SaveLayout(save, 0) && AcademyWakes.Layout(save, 0).Count == 2);
        string first = Now();
        Check("the one in use is not a change", AcademyWakes.Preview(save, 0).Refusal != null);

        save.BuildMaterials = 500;
        Charters.TryCharter(save, halls[0].Id, Second(0));
        Charters.Unseat(save, halls[1].Id);
        Charters.TryCharter(save, halls[2].Id, First(2));
        AcademyWakes.SaveLayout(save, 1);
        string other = Now();
        var plan = AcademyWakes.Preview(save, 0);
        Check("a plan names every change and the whole cost", plan.Refusal == null && plan.TurnOn.Count == 2 && plan.TurnOff.SequenceEqual(new[] { halls[2].Id })
              && plan.Cost == 2 * Charters.RefitMaterials && plan.Used == 2 && plan.Slots == 2);
        Check("looking changes nothing", Now() == other);
        save.BuildMaterials = plan.Cost - 1;
        Check("one material short changes nothing", AcademyWakes.Apply(save, 0) == null && Now() == other && save.BuildMaterials == plan.Cost - 1);
        save.BuildMaterials = plan.Cost;
        Check("paid, it is all applied, for exactly that", AcademyWakes.Apply(save, 0) != null && Now() == first && save.BuildMaterials == 0);

        save.BuildMaterials = 500;
        CampusBuildings.Find(save, halls[0].Id).ApplyDamage(50);
        plan = AcademyWakes.Preview(save, 1);
        Check("a missing hall is left out and named", plan.Missing.SequenceEqual(new[] { halls[0].Id }) && plan.TurnOn.Count == 1 && plan.Refusal == null);
        CampusBuildings.Find(save, Charters.GrandHallId).Tier = 1;
        save.Ledger.Campus.DoctrineLayouts[2] = new Dictionary<string, string> { [halls[1].Id] = Second(1), [halls[2].Id] = First(2) };
        Check("too many for the hall is refused", AcademyWakes.Preview(save, 2).Refusal != null && AcademyWakes.Apply(save, 2) == null);
    }

    /// <summary>The package's test: a ruined late academy with nothing always has a way back.</summary>
    private static void AssertRecovery()
    {
        var save = Guild();
        var hall = Stand(save, Yard, 2);
        hall.ApplyDamage(50);
        int price = CampusConstruction.RebuildCost(hall);
        int fights = 0;
        while (CampusConstruction.CannotRebuildReason(save, hall) != null && fights < 10)
        {
            Check("the fight is offered", CampusRecovery.CannotFightReason(save, CampusRecovery.Recover, Yard) == null);
            if (fights == 0)
            {
                CampusRecovery.Settle(save, $"recover|{Yard}", won: false);
                Check("a loss uses the moon and takes nothing off", CampusRecovery.CannotFightReason(save, CampusRecovery.Recover, Yard) != null
                      && CampusConstruction.RebuildCost(hall) == price);
                save.Cycle.Calendar.CurrentLunation++;
            }
            CampusRecovery.Settle(save, $"recover|{Yard}", won: true);
            fights++;
            Check("a win takes 40 off, or what is left", CampusConstruction.RebuildCost(hall) == System.Math.Max(0, price - 40 * fights));
            Check("one a moon", !CampusRecovery.Offered(save, CampusRecovery.Recover, Yard) || CampusRecovery.CannotFightReason(save, CampusRecovery.Recover, Yard) != null);
            save.Cycle.Calendar.CurrentLunation++;
        }
        Check($"{fights} fights raise it with no materials at all", CampusConstruction.TryRebuild(save, Yard) && hall.Tier == 2 && save.BuildMaterials == 0);
        hall.ApplyDamage(50);
        Check("the next ruin costs its full price", CampusConstruction.RebuildCost(hall) == price);
        save.BuildMaterials = 500;
        Check("not offered to a guild that can pay", !CampusRecovery.Offered(save, CampusRecovery.Recover, Yard));
        foreach (string id in new[] { CampusRecovery.MasonId, CampusRecovery.CleanserId })
        {
            Check($"{id} is a unit", UnitRegistry.TryResolveId(id, out _));
        }
        var fight = CampusRecovery.Fight(save, CampusRecovery.Recover);
        Check("the fight keeps one person alive for four rounds", fight.Enemies.Count > 0 && fight.Waves.Count == 0 && fight.Objective.Rounds == 4
              && fight.Objective.Kind == CombatObjectiveDef.KindProtect && fight.Objective.WardUnitId == CampusRecovery.MasonId);
    }

    private static void AssertCleansing()
    {
        var save = Guild();
        var hall = Stand(save, Library, 2, 2, 0);
        CampusBlight.CorruptBuildingLand(save, Library, 3);
        Check("overrun", !hall.IsFunctional && hall.BlightLevel == CampusBlight.MaxLevel);
        Check("the fight is offered to a guild with nothing", CampusRecovery.CannotFightReason(save, CampusRecovery.Cleanse, Library) == null);
        save.BuildMaterials = 500;
        save.ArcaneSplinters = 500;
        Check("not to one that can pay", !CampusRecovery.Offered(save, CampusRecovery.Cleanse, Library));
        save.BuildMaterials = save.ArcaneSplinters = 0;
        CampusRecovery.Settle(save, $"cleanse|{Library}", won: true);
        Check("a win lifts one step and the hall works", hall.BlightLevel == CampusBlight.MaxLevel - 1 && hall.IsFunctional && save.BuildMaterials == 0);
        Check("tainted or blighted ground is not an emergency", !CampusRecovery.Offered(save, CampusRecovery.Cleanse, Library));
    }
}
