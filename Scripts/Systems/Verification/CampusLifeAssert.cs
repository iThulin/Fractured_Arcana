using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

// ============================================================
// CampusLifeAssert.cs
//
// Purpose:        Assertions for the people and the grounds of the
//                 campus: the new saved fields round-trip and read
//                 safely from an older save, a companion's help is paid
//                 once and only at the new moon, no hall is put where it
//                 closes the way to another, a connection is bought once
//                 and used once a moon, and an honor is given once and
//                 stands in one place.
//
//                 Everything runs on a guild made here.
// Layer:          Verification
// Collaborators:  CampusAppointments.cs, CampusGrounds.cs,
//                 CampusLinks.cs, CampusHonors.cs, YearTurn.cs,
//                 SaveFileAssert.cs (--verify-saves)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

public static class CampusLifeAssert
{
    private const string Library = "arcane_library";
    private const string Project = "arcane_library_2";

    private static StringBuilder _sb;
    private static bool _ok;

    public static bool AssertAll()
    {
        _sb = new StringBuilder("=== CAMPUS LIFE ASSERTIONS ===\n");
        _ok = true;
        AssertRoundTrip();
        AssertAppointments();
        AssertGrounds();
        AssertBuildingLinks();
        AssertUsingLinks();
        AssertLenses();
        AssertHonors();
        _sb.AppendLine(_ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(_sb.ToString());
        if (!_ok)
        {
            GD.PushError("[CampusLifeAssert] FAILED. See Output panel.");
        }
        return _ok;
    }

    private static void Check(string what, bool pass, string got = "")
    {
        _ok &= pass;
        if (!pass)
        {
            _sb.AppendLine($"    FAIL: {what} {got}");
        }
    }

    private static T RoundTrip<T>(T value)
        => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, SaveManager.JsonOptions), SaveManager.JsonOptions);

    private static GuildSaveData Guild()
    {
        var save = new GuildSaveData { Ledger = new EternalLedger(), Cycle = new CycleState { CycleNumber = 3, SelectedSchool = "Tinker" } };
        save.Cycle.Calendar = new CalendarState { CurrentLunation = 4 };
        save.Ledger.CampusMap = CampusMapSaveData.GenerateDefault();
        save.Cycle.Gold = 1000;
        save.Cycle.BuildMaterials = 1000;
        Stand(save, Charters.GrandHallId, 1, 0, 0);
        Stand(save, CampusGrounds.GateId, 1, -1, 0);
        return save;
    }

    private static BuildingSaveData Stand(GuildSaveData save, string id, int tier, int q, int r)
    {
        var b = new BuildingSaveData { Id = id, Name = id, Tier = tier, Q = q, R = r, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 };
        save.Buildings.Add(b);
        return b;
    }

    private static Companion Hire(GuildSaveData save, string id, string unitClass, string vocation = "")
    {
        var c = new Companion { Id = id, Name = id, IsRecruited = true, UnitClass = unitClass, Vocation = vocation, School = "Arcanist", Posting = CompanionPosting.Campus };
        save.Companions.Add(c);
        return c;
    }

    private static void Restore(GuildSaveData save, string id)
        => save.Ledger.MetaNarrativeFlags.Add(CampusLandmarkRegistry.Get(id).RestoredFlag);

    // ── Saves ────────────────────────────────────────────────────────────

    private static void AssertRoundTrip()
    {
        var ledger = new EternalLedger();
        ledger.Campus.Links.Add(CampusLinks.Trade);
        ledger.Campus.RemoteLinks.Add(CampusLinks.Trade);
        ledger.Campus.RefineMark = "wait|x_one";
        ledger.Campus.Honors["keepsake:wren"] = "2|dormitory|tool|Wren";
        ledger.Campus.Projects[Project] = new ProjectProgress { HelpGold = 25, HelpMaterials = 3, Helpers = new List<string> { "wren|Wren|Druid|2|25|0" } };
        var back = RoundTrip(ledger).Campus;
        var p = back.Projects[Project];
        Check("the ledger's fields", back.Links.SequenceEqual(new[] { CampusLinks.Trade }) && back.RemoteLinks.Count == 1 && back.RefineMark == "wait|x_one"
              && back.Honors["keepsake:wren"] == "2|dormitory|tool|Wren" && p.HelpGold == 25 && p.HelpMaterials == 3 && p.Helpers.Count == 1);

        var cycle = new CycleState { Appointment = "wren|arcane_library_2|gold", GlassMoon = 4, TreatedMartial = "bran" };
        cycle.ActiveLinks.Add(CampusLinks.Glass);
        cycle.LinkMoons[CampusLinks.Glass] = 4;
        var c = RoundTrip(cycle);
        Check("the timeline's fields", c.Appointment == cycle.Appointment && c.GlassMoon == 4 && c.TreatedMartial == "bran"
              && c.ActiveLinks.SequenceEqual(new[] { CampusLinks.Glass }) && c.LinkMoons[CampusLinks.Glass] == 4);

        var old = JsonSerializer.Deserialize<EternalLedger>("{\"campus\":{\"projects\":{\"arcane_library_2\":{\"goldPaid\":10}}}}", SaveManager.JsonOptions).Campus;
        var oldCycle = JsonSerializer.Deserialize<CycleState>("{\"gold\":50}", SaveManager.JsonOptions);
        Check("an older save reads safely", old.Links.Count == 0 && old.RemoteLinks.Count == 0 && old.RefineMark == "" && old.Honors.Count == 0
              && old.Projects[Project].Helpers.Count == 0 && old.Projects[Project].HelpGold == 0
              && oldCycle.Appointment == "" && oldCycle.ActiveLinks.Count == 0 && oldCycle.LinkMoons.Count == 0 && oldCycle.GlassMoon == 0);

        cycle.Calendar = new CalendarState { CurrentLunation = 1 };
        YearTurn.Rebase(cycle, 12);
        Check("a new year frees the connections and ends the glass price", cycle.LinkMoons.Count == 0 && cycle.GlassMoon == 0 && cycle.ActiveLinks.Count == 1);
    }

    // ── Appointments ─────────────────────────────────────────────────────

    private static void AssertAppointments()
    {
        var save = Guild();
        Stand(save, Library, 1, 1, 0);
        var wizard = Hire(save, "wren", "Arcane");
        var martial = Hire(save, "bran", "Fighter");
        var def = CampusProjects.Get(Project);
        var (gold, materials) = CampusProjects.Remaining(save, def);
        Check("a wizard fits the Library and a fighter does not", CampusAppointments.Worth(save, wizard, def, CampusAppointments.Gold) == 25
              && CampusAppointments.Worth(save, martial, def, CampusAppointments.Gold) == 20 && CampusAppointments.Worth(save, martial, def, CampusAppointments.Materials) == 15);

        martial.Posting = CompanionPosting.Field;
        Check("someone in the field cannot help", CampusAppointments.Appoint(save, Project, "bran", CampusAppointments.Gold) == null);
        martial.Posting = CompanionPosting.Campus;
        Check("a companion is asked", CampusAppointments.Appoint(save, Project, "wren", CampusAppointments.Gold) != null && CampusAppointments.IsAppointed(save, "wren"));
        Check("one at a time", CampusAppointments.Appoint(save, Project, "bran", CampusAppointments.Gold) == null);
        Check("nothing is paid before the moon", CampusProjects.Remaining(save, def) == (gold, materials));
        Check("letting them go pays nothing", CampusAppointments.Release(save) != null && CampusAppointments.NewMoon(save) == null && CampusProjects.Remaining(save, def) == (gold, materials));

        CampusAppointments.Appoint(save, Project, "wren", CampusAppointments.Gold);
        wizard.InjuredLunationsRemaining = 1;
        Check("an injury ends it with nothing paid", CampusAppointments.NewMoon(save) == null && save.Cycle.Appointment == "" && CampusProjects.Remaining(save, def) == (gold, materials));
        wizard.InjuredLunationsRemaining = 0;
        CampusAppointments.Appoint(save, Project, "wren", CampusAppointments.Gold);
        CampusBuildings.Find(save, Library).IsPlaced = false;
        Check("so does a building that stops working", CampusAppointments.Current(save) == null);
        CampusBuildings.Find(save, Library).IsPlaced = true;

        CampusAppointments.Appoint(save, Project, "wren", CampusAppointments.Gold);
        Check("the moon pays it", CampusAppointments.NewMoon(save) != null && CampusProjects.Remaining(save, def) == (gold - 25, materials) && !CampusAppointments.IsAppointed(save, "wren"));
        Check("once for each tier", CampusAppointments.NewMoon(save) == null && CampusAppointments.Appoint(save, Project, "bran", CampusAppointments.Materials) == null);
        Check("the hall remembers who and when", CampusAppointments.Remembered(save, Library).Single() is { } line && line.Contains("wren") && line.Contains("timeline 3") && line.Contains("25 gold"));

        var close = Guild();
        Stand(close, Library, 1, 1, 0);
        Hire(close, "wren", "Arcane");
        CampusProjects.TryContribute(close, Project, CampusProjects.Remaining(close, def).gold - 7, 0);
        CampusAppointments.Appoint(close, Project, "wren", CampusAppointments.Gold);
        CampusAppointments.NewMoon(close);
        Check("help never goes past what is owed", CampusProjects.Remaining(close, def).gold == 0 && CampusProjects.Progress(close, Project).HelpGold == 7);
    }

    // ── Grounds ──────────────────────────────────────────────────────────

    private static void AssertGrounds()
    {
        var save = Guild();
        var map = save.Ledger.CampusMap;
        var one = Stand(save, Library, 2, 1, 0);
        string Cuts(string id, int q, int r) => CampusGrounds.CutsOff(map, save.Buildings, id, new List<Vector2I> { new(q, r) });
        Check("open ground cuts nothing off", Cuts("scriptorum", 2, 0) == null);

        // Close a ring round one hex, all but a last gap, with buildings that stand elsewhere in play.
        var ring = Enumerable.Range(0, 6).Select(i => new Vector2I(3, 0) + CampusGrounds.Way(i)).ToList();
        var open = map.Tiles.Select(t => new Vector2I(t.Q, t.R)).ToHashSet();
        Check("the test's ring is on the campus", ring.Count(open.Contains) >= 4 && open.Contains(new Vector2I(3, 0)));
        one.Q = 3;
        one.R = 0;
        // The gap comes last, and has to have the rest of the campus beside it.
        int Outside(Vector2I h) => Enumerable.Range(0, 6).Select(i => h + CampusGrounds.Way(i)).Count(n => open.Contains(n) && !ring.Contains(n) && n != new Vector2I(3, 0));
        var walls = ring.Where(open.Contains).OrderBy(Outside).ToList();
        string[] ids = { "scriptorum", "embassy", "undercroft", "training_grounds", "courier_station", "dissolution_chamber" };
        for (int i = 0; i < walls.Count - 1; i++)
        {
            Stand(save, ids[i], 1, walls[i].X, walls[i].Y);
        }
        string last = ids[walls.Count - 1];
        Vector2I gap = walls[^1];
        Check("the last gap may not be closed", Cuts(last, gap.X, gap.Y) is { } cut && cut != BuildingDatabase.GetTemplate(last).Name, Cuts(last, gap.X, gap.Y));
        Stand(save, last, 1, gap.X, gap.Y);
        Vector2I far = open.Where(o => o != new Vector2I(3, 0) && !save.Buildings.Exists(b => b.Q == o.X && b.R == o.Y))
            .OrderByDescending(o => Mathf.Abs(o.X - 3) + Mathf.Abs(o.Y)).First();
        Check("a hall that is cut off already stops nothing", Cuts("scrying_chambers", far.X, far.Y) != BuildingDatabase.GetTemplate(Library).Name);
        Check("nothing is put where nobody can reach it", Cuts("scribes_tower", 3, 0) == BuildingDatabase.GetTemplate("scribes_tower").Name);

        Check("a hall can be moved, and the yard cannot", CampusGrounds.CannotMoveReason(save, Library) == null && CampusGrounds.CannotMoveReason(save, CampusGrounds.GateId) != null);
        one.BlightLevel = 1;
        Check("not off fouled ground", CampusGrounds.CannotMoveReason(save, Library) != null);
        one.BlightLevel = 0;
        save.Cycle.PendingPortalStrikeKingdomId = "a";
        Check("not while an attack waits", CampusGrounds.CannotMoveReason(save, Library) != null);
    }

    // ── Connections ──────────────────────────────────────────────────────

    private static void AssertBuildingLinks()
    {
        var save = Guild();
        var library = Stand(save, Library, 2, 1, 0);
        var scriptorum = Stand(save, "scriptorum", 1, 2, 0);
        var pair = CampusLinks.Get(CampusLinks.Folios);
        Check("both have to work at tier 2", CampusLinks.Build(save, pair.Id) == null);
        scriptorum.Tier = 2;
        Check("side by side they cost 40 and 25", CampusLinks.Cost(save, pair) == (40, 25));
        var tiles = save.Ledger.CampusMap.Tiles;
        var far = tiles.OrderByDescending(t => Mathf.Abs(t.Q - 1) + Mathf.Abs(t.R) + Mathf.Abs(t.Q - 1 + t.R)).First();
        (scriptorum.Q, scriptorum.R) = (far.Q, far.R);
        Check("apart they cost 30 gold more", !CampusLinks.Near(save, pair) && CampusLinks.Cost(save, pair) == (70, 25));
        (scriptorum.Q, scriptorum.R) = (2, 0);

        save.Cycle.RestrictedGold = save.Cycle.Gold;
        Check("the founding purse does not pay for it", CampusLinks.Build(save, pair.Id) == null);
        save.Cycle.RestrictedGold = 0;
        Check("it is bought once", CampusLinks.Build(save, pair.Id) != null && save.Gold == 960 && save.BuildMaterials == 975 && CampusLinks.Build(save, pair.Id) == null && save.Gold == 960);
        (scriptorum.Q, scriptorum.R) = (far.Q, far.R);
        Check("moved apart it sleeps until the distance is paid", CampusLinks.AsleepReason(save, pair) != null && CampusLinks.Cost(save, pair) == (30, 0)
              && CampusLinks.Build(save, pair.Id) != null && save.Gold == 930 && CampusLinks.AsleepReason(save, pair) == null);
        library.BlightLevel = 2;
        Check("fouled ground puts it to sleep", CampusLinks.AsleepReason(save, pair) != null);
        library.BlightLevel = 0;

        foreach (var d in CampusLinks.All)
        {
            foreach (string end in new[] { d.A, d.B })
            {
                Check($"{d.Id}: {end} is a real place", CampusLandmarkRegistry.Get(end) != null || BuildingDatabase.GetTemplate(end) != null);
            }
        }
        save.Ledger.Campus.Links = CampusLinks.All.Select(d => d.Id).ToList();
        Check("two are active at most", CampusLinks.Switch(save, CampusLinks.Folios) && CampusLinks.Switch(save, CampusLinks.Trade) && !CampusLinks.Switch(save, CampusLinks.Glass));
        save.Cycle.LinkMoons[CampusLinks.Trade] = 4;
        Check("one that was used stays until the next moon", !CampusLinks.Switch(save, CampusLinks.Trade) && CampusLinks.Switch(save, CampusLinks.Folios));
        save.Cycle.Calendar.CurrentLunation++;
        Check("and can be let go then", CampusLinks.Switch(save, CampusLinks.Trade) && save.Cycle.ActiveLinks.Count == 0);
    }

    private static GuildSaveData Linked(string id)
    {
        var save = Guild();
        var d = CampusLinks.Get(id);
        int r = 0;
        foreach (string end in new[] { d.A, d.B })
        {
            if (CampusLandmarkRegistry.Get(end) != null)
            {
                Restore(save, end);
            }
            else
            {
                Stand(save, end, 2, 1, r++);
            }
        }
        save.Ledger.Campus.Links.Add(id);
        save.Ledger.Campus.RemoteLinks.Add(id);
        save.Cycle.ActiveLinks.Add(id);
        return save;
    }

    private static void AssertUsingLinks()
    {
        var save = Linked(CampusLinks.Folios);
        Check("no commission, nothing spent", CampusLinks.Use(save, CampusLinks.Folios, "x_one") == null && save.Cycle.LinkMoons.Count == 0);
        save.Ledger.CardCommissions = new List<CardCommission> { new() { BlueprintId = "x_one", LunationsRemaining = 1 } };
        Check("a commission is marked", CampusLinks.Use(save, CampusLinks.Folios, "x_one") != null && CampusLinks.UpgradeDiscount(save, "x_one") == 0);
        CardCommissionService.TickLunation(save);
        int full = CardUpgradeScreen.CardUpgradeCosts.Shared(save, "x_two");
        Check("it counts once the card arrives, for that card", CardUpgradeScreen.CardUpgradeCosts.Shared(save, "x_one") == full - 5);
        CampusLinks.UpgradeBought(save, "x_two");
        CampusLinks.UpgradeBought(save, "x_one");
        Check("and once only", CardUpgradeScreen.CardUpgradeCosts.Shared(save, "x_one") == full && save.Ledger.Campus.RefineMark == "");

        save = Linked(CampusLinks.Glass);
        int price = ScribesTower.SealCost(save, CardRarity.Common);
        save.Armory.OwnedItems.Add(new ItemInstance { InstanceId = "a", EnchantKey = "stat_armor" });
        Check("a stat enchant does not count", CampusLinks.Use(save, CampusLinks.Glass, "") == null);
        save.Armory.OwnedItems.Add(new ItemInstance { InstanceId = "b", EnchantKey = "aegis_script" });
        Check("one that acts in fights does", CampusLinks.Use(save, CampusLinks.Glass, "") != null && ScribesTower.SealCost(save, CardRarity.Common) == price * 3 / 4);
        CampusLinks.GlassSealed(save);
        Check("for one glass, once a moon", ScribesTower.SealCost(save, CardRarity.Common) == price && CampusLinks.Use(save, CampusLinks.Glass, "") == null);
        save.Cycle.Calendar.CurrentLunation++;
        CampusLinks.Use(save, CampusLinks.Glass, "");
        save.Cycle.Calendar.CurrentLunation++;
        Check("and not in a later moon", ScribesTower.SealCost(save, CardRarity.Common) == price);

        save = Linked(CampusLinks.Trade);
        save.Cycle.Kingdoms["a"] = new KingdomState { DisplayName = "a" };
        var court = new CourtState { KingdomId = "a", HasContact = true };
        save.Cycle.Council ??= new CouncilState();
        save.Cycle.Council.Courts["a"] = court;
        Check("a court that is not friendly trades nothing", CampusLinks.Use(save, CampusLinks.Trade, "") == null && save.Gold == 1000);
        court.PinnacleStanding = 5;
        Check("a friendly one trades 60 for 35", CampusLinks.Use(save, CampusLinks.Trade, "") != null && save.Gold == 940 && save.BuildMaterials == 1035
              && CampusLinks.Use(save, CampusLinks.Trade, "") == null && save.Gold == 940);

        save = Linked(CampusLinks.Ward);
        Hire(save, "bran", "Fighter").InjuredLunationsRemaining = 2;
        Hire(save, "wren", "Arcane").InjuredLunationsRemaining = 2;
        Check("the Infirmary has to go first", CampusLinks.Use(save, CampusLinks.Ward, "wren") == null);
        CampusLandmarkServices.Treat(save, "bran");
        Check("then another recovers sooner, not the same one", CampusLinks.Use(save, CampusLinks.Ward, "bran") == null && CampusLinks.Use(save, CampusLinks.Ward, "wren") != null
              && save.Companions[0].InjuredLunationsRemaining == 1 && save.Companions[1].InjuredLunationsRemaining == 1);

        save = Linked(CampusLinks.Pattern);
        foreach (string id in new[] { "a", "b" })
        {
            save.Cycle.Kingdoms[id] = new KingdomState { DisplayName = id };
        }
        save.Cycle.PortalKnowledge = new Dictionary<string, int> { ["a"] = 4, ["b"] = 2 };
        save.Cycle.PendingPortalStrikeKingdomId = "a";
        Check("an attack that waits is not undone", CampusLinks.Use(save, CampusLinks.Pattern, "a") == null && save.Cycle.PortalKnowledge["a"] == 4);
        Check("a court forgets one part", CampusLinks.Use(save, CampusLinks.Pattern, "b") != null && save.Cycle.PortalKnowledge["b"] == 1);
    }

    private static void AssertLenses()
    {
        var save = Linked(CampusLinks.Lenses);
        save.Ledger.RecordDeed(MarginaliaService.DeedKey("hess"), 1);
        save.Ledger.RecordDeed(MarginaliaService.DeedKey("wenna"), 1);
        var world = new WorldData { Width = 30, Height = 20, HomeX = 2, HomeY = 10, Tiles = new WorldTile[600] };
        for (int i = 0; i < world.Tiles.Length; i++)
        {
            world.Tiles[i].KingdomId = i % 30 < 15 ? "west" : "east";
            world.Tiles[i].Terrain = OverworldHex.TerrainType.Grassland;
            world.Tiles[i].SettlementIndex = -1;
        }
        world.Pois.AddRange(new[]
        {
            new WorldPoi { Kind = PoiKind.Rest, X = 3, Y = 10 },
            new WorldPoi { Kind = PoiKind.Combat, X = 4, Y = 10, Discovered = true },
            new WorldPoi { Kind = PoiKind.Combat, X = 20, Y = 10 },
            new WorldPoi { Kind = PoiKind.Combat, X = 8, Y = 10 },
        });
        save.Cycle.World = world;
        save.Cycle.Kingdoms["west"] = new KingdomState { TemplateRegionId = "r_west" };
        save.Cycle.Kingdoms["east"] = new KingdomState { TemplateRegionId = "r_east" };
        save.Cycle.Campaign = new CampaignState();
        save.Cycle.Campaign.RegionArchmageMap["r_west"] = "hess";
        save.Cycle.Leads = new List<Lead>();
        Check("only a faction with a fight left is offered", CampusLinks.Choices(save, CampusLinks.Lenses).Select(c => c.id).SequenceEqual(new[] { "hess" }));
        Check("its nearest unknown fight gets a ring", CampusLinks.Use(save, CampusLinks.Lenses, "hess") != null && save.Cycle.Leads.Single().PoiIndex == 3);
        save.Cycle.Calendar.CurrentLunation++;
        Check("with none left it is not spent", CampusLinks.Use(save, CampusLinks.Lenses, "hess") == null && !CampusLinks.Used(save, CampusLinks.Lenses));
    }

    // ── Honors ───────────────────────────────────────────────────────────

    private static void AssertHonors()
    {
        var save = Guild();
        Stand(save, "dormitory", 1, 1, 0);
        var library = Stand(save, Library, 3, 2, 0);
        CampusHonors.Sweep(save);
        Check("a new guild has none", CampusHonors.All(save).Count == 0);
        CampusHonors.CameHome(save);
        save.Cycle.CycleNumber = 4;
        CampusHonors.CameHome(save);
        Check("the banner is given once, at the Grand Hall", CampusHonors.All(save).Single() is { Timeline: 3, Building: Charters.GrandHallId });

        save.Ledger.LoopHistory.Add(new LoopRecord { CycleNumber = 2, School = "Druid", Outcome = "WizardFallen" });
        save.Ledger.Campus.Projects["arcane_library_3"] = new ProjectProgress { CompletedTimeline = 2, Helpers = new List<string> { "wren|Wren|Arcanist|2|25|0" } };
        save.Ledger.RenownAnchors.Add(new RenownAnchor { SubjectId = "wren", MilestoneId = "ArcComplete", CycleAnchored = 2 });
        save.Ledger.RenownAnchors.Add(new RenownAnchor { SubjectId = "bran", MilestoneId = "ArcComplete", CycleAnchored = 3 });
        save.Ledger.MetaNarrativeFlags.Add("fragment_axiom_collected");
        Hire(save, "wren", "Arcane");
        CampusHonors.Sweep(save, loading: true);
        CampusHonors.Sweep(save);
        string trim = CampusHonors.Trim + "Druid";
        string wren = CampusHonors.Keepsake + "wren";
        string bran = CampusHonors.Keepsake + "bran";
        CampusHonors.Honor Get(string key) => CampusHonors.All(save).Find(h => h.Key == key);
        Check("the records give the rest, once", CampusHonors.All(save).Count == 4 && Get(trim) is { Timeline: 2, Building: Library });
        Check("a full place sends it to the collection", Get(wren).Building == "" && Get(bran).Building == "dormitory");
        Check("a shard found while loading has no timeline", CampusHonors.ShardTimeline(save, Pinnacles.Athenaeum) == 0);

        Check("placing one sends back what stood there", CampusHonors.Place(save, wren, Library) != null && Get(wren).Building == Library && Get(trim).Building == "");
        CampusHonors.Place(save, wren, "dormitory");
        Check("and it stands in one place", CampusHonors.At(save, Library) == null && CampusHonors.At(save, "dormitory")?.Key == wren && Get(bran).Building == "");
        Check("a keepsake's kind is chosen", CampusHonors.SetKind(save, wren, "tool") && CampusHonors.Title(Get(wren)) == "wren's tool" && !CampusHonors.SetKind(save, trim, "tool"));
        Check("not where nothing stands", CampusHonors.Place(save, wren, "embassy") == null);

        TeleportSigil.DamageBuilding(save, Library, 5);
        Check("a hit it survives leaves a seam", Get(CampusHonors.Seam + Library) is { Building: Library, Timeline: 4 });
        library.CurrentIntegrity = 1;
        TeleportSigil.DamageBuilding(save, "dormitory", 50);
        Check("one that ruins it does not", !CampusHonors.All(save).Exists(h => h.Key == CampusHonors.Seam + "dormitory"));
        Check("every ended timeline reads on its tablet", CampusHonors.Tablet(save.Ledger.LoopHistory[0]) == "Timeline 2, Druid: the wizard fell.");
    }
}
