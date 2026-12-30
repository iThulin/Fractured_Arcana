#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

// ============================================================
// CampusLifeWalk.cs  (partial of SceneMomentDrill, StrategicView)
//
// Purpose:        Walk the people and the grounds of the campus through
//                 the buttons a player presses: ask a companion to help
//                 and let a new moon pay it, move a hall and be refused
//                 on another, fill the campus wall to wall with only the
//                 landmarks left clear, connect two places, use the
//                 connection, and stand an honor at a building. Run
//                 as a part of the campus walk (--verify-campus-projects,
//                 FA_PART=grounds).
// Layer:          Debug tools
// Collaborators:  CampusProjectDrill.cs (the walk), CampusLifeAssert.cs
//                 (the rules one by one)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

public partial class SceneMomentDrill
{
    private async Task WalkGrounds()
    {
        GuildSaveData save = SaveManager.ActiveSave;
        foreach (string flag in new[] { CampusLandmarkRegistry.Get(CampusLandmarkServices.Infirmary).RestoredFlag, "fragment_axiom_collected", "fragment_binding_collected",
                     "fragment_deathless_collected", "fragment_moment_collected", "fragment_schema_collected", "fragment_primal_collected",
                     "chronicle_part_1", "chronicle_part_2", "chronicle_sky_rereads" })
        {
            save.Ledger.MetaNarrativeFlags.Add(flag);
        }
        foreach (int timeline in new[] { 1, 2, 3, 4 })
        {
            save.Ledger.LoopHistory.Add(new LoopRecord { CycleNumber = timeline, School = "Druid", Outcome = timeline == 4 ? "Victory" : "WizardFallen" });
        }
        save.Cycle.CycleNumber = 5;
        save.Cycle.WorldFlags.Add("new_reading_minuted");
        save.Ledger.RenownAnchors.Add(new RenownAnchor { SubjectId = "brannoc_helm", MilestoneId = "ArcComplete", CycleAnchored = 4 });
        save.Ledger.RenownAnchors.Add(new RenownAnchor { SubjectId = "wren_holloway", MilestoneId = "ArcComplete", CycleAnchored = 3 });
        CampusHonors.CameHome(save);
        save.Cycle.Gold = save.Cycle.BuildMaterials = 500;
        CampusBuildings.Find(save, "training_grounds").Tier = 2;
        foreach (string id in new[] { "brannoc_helm", "wren_holloway" })
        {
            Companion c = save.Companions.First(x => x.Id == id);
            c.IsRecruited = true;
            c.Posting = CompanionPosting.Campus;
        }
        save.Companions.First(c => c.Id == "wren_holloway").InjuredLunationsRemaining = 0;
        ExpeditionAnchors.ReconcilePostings(save.Cycle);
        SaveManager.Save();

        // Asking for help, and the new moon.
        StrategicView city = await City();
        save = SaveManager.ActiveSave;
        CampusProjectDefinition def = CampusProjects.Get("arcane_library_2");
        var owed = CampusProjects.Remaining(save, def);
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("50_ask_for_help");
        city.PressTestCard("Ask ");
        Check("a companion is asked from the Library's card", CampusAppointments.Current(save) is not null, save.Cycle.Appointment);
        string helper = CampusAppointments.Current(save)?.CompanionId ?? "";
        await Frames(5);
        await Shot("51_helping");
        Whereabout where = CompanionWhereabouts.Resolve(save.Cycle).Find(w => w.Companion.Id == helper);
        Check("the guild's lists say what they are doing", where?.Station == Station.Appointed && where.Detail.Contains(def.Name), where?.Detail);
        Check("and they cannot join the crew", !CompanionRoster.TryAddToParty(helper));
        city.TickTestMoon();
        Check("the new moon takes the help off the price", CampusProjects.Remaining(save, def) != owed && save.Cycle.Appointment == "");
        city = await City();
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("52_remembered");

        // Moving a hall.
        save = SaveManager.ActiveSave;
        BuildingSaveData hall = CampusBuildings.Find(save, "training_grounds");
        var from = new Vector2I(hall.Q, hall.R);
        city.OpenTestCard("training_grounds");
        await Frames(5);
        city.PressTestCard("Move this hall");
        await Frames(3);
        city.PickTestGround(new Vector2I(0, 0));
        await Frames(3);
        await Shot("53_move_refused");
        Check("it cannot stand on another hall", !city.PressTestMove("Move it here"));
        Vector2I to = city.TestOpenGround("training_grounds", from);
        city.PickTestGround(to);
        await Frames(3);
        await Shot("54_move_fits");
        Check("cancelling moves nothing", city.PressTestMove("Cancel") && new Vector2I(hall.Q, hall.R) == from);
        city.OpenTestCard("training_grounds");
        await Frames(5);
        city.PressTestCard("Move this hall");
        city.PickTestGround(to);
        await Frames(3);
        Check("confirming moves it, with its tier", city.PressTestMove("Move it here") && new Vector2I(hall.Q, hall.R) == to && hall.Tier == 2 && hall.IsPlaced);
        await Frames(10);
        SaveManager.Save();
        city = await City();
        hall = CampusBuildings.Find(SaveManager.ActiveSave, "training_grounds");
        Check("and it is still there after leaving the city", new Vector2I(hall.Q, hall.R) == to);

        await FillGrounds();

        // The Grand Hall: a connection, then the honors.
        save = SaveManager.ActiveSave;
        city.OpenTestCard(Charters.GrandHallId);
        await Frames(5);
        city.ShowTestText("Connections");
        await Frames(5);
        await Shot("55_connections");
        city.PressTestCard("Connect them");
        await Frames(5);
        Check("the pair that is ready is connected", CampusLinks.IsBuilt(save, CampusLinks.Ward), string.Join(",", save.Ledger.Campus.Links));
        city.PressTestCard("Make this connection active");
        await Frames(5);
        Companion martial = save.Companions.First(c => c.Id == "brannoc_helm");
        Companion other = save.Companions.First(c => c.Id == "wren_holloway");
        martial.InjuredLunationsRemaining = other.InjuredLunationsRemaining = 2;
        CampusLandmarkServices.Treat(save, martial.Id);
        city.OpenTestCard(Charters.GrandHallId);
        await Frames(5);
        city.PressTestCard("Help this companion recover");
        Check("using it from the hall helps the other one", martial.InjuredLunationsRemaining == 1 && other.InjuredLunationsRemaining == 1 && CampusLinks.Used(save, CampusLinks.Ward));
        await Frames(5);
        city.ShowTestText("Connections");
        await Frames(5);
        await Shot("56_connection_used");
        city.ShowTestText("Monuments");
        await Frames(5);
        await Shot("57_honors");
        string keepsake = CampusHonors.Keepsake + "wren_holloway";
        city.PickTestHonor("wren_holloway", "Arcane Library");
        Check("an honor is stood at a building from the hall", CampusHonors.At(save, "arcane_library")?.Key == keepsake, CampusHonors.At(save, "arcane_library")?.Key);
        await Frames(10);
        city.CloseTestPanel();
        await Frames(30);
        await Shot("58_city");
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("59_on_show");
    }
}

public partial class SceneMomentDrill
{
    /// <summary>Halls may stand wall to wall on every open hex, and never on a landmark (ruled
    /// 2026-12-30). Works on a copy of the buildings, so the walk's campus stays as it is.</summary>
    private async Task FillGrounds()
    {
        GuildSaveData save = SaveManager.ActiveSave;
        CampusMapSaveData map = save.Ledger.CampusMap;
        var copy = JsonSerializer.Deserialize<List<BuildingSaveData>>(JsonSerializer.Serialize(save.Buildings, SaveManager.JsonOptions), SaveManager.JsonOptions);
        var grounds = new CampusGridManager { HexTileScene3D = GD.Load<PackedScene>("res://Scenes/Combat/HexTile.tscn"), Visible = false };
        AddChild(grounds);
        grounds.LoadFromSave(map, copy);
        grounds.LoadLandmarks(save.HasFlag);

        List<Vector2I> hexes = map.Tiles.Select(t => new Vector2I(t.Q, t.R)).ToList();
        var landmarks = CampusLandmarkRegistry.All.Select(l => new Vector2I(l.Q, l.R)).Where(hexes.Contains).ToHashSet();
        Building small = BuildingDatabase.GetTemplate("scribes_tower");
        int room = hexes.Count(h => grounds.CanPlaceBuilding(small, h, 0));
        var halls = new Queue<BuildingSaveData>(copy.Where(b => !b.IsPlaced
            && CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(b.Id), Vector2I.Zero, 0).Count == 1));
        int waiting = halls.Count;
        int stood = 0;
        while (stood < Math.Min(room, waiting))
        {
            BuildingSaveData next = halls.Dequeue();
            next.Tier = 1;
            grounds.PlaceBuilding(next.Id, hexes.First(h => grounds.CanPlaceBuilding(BuildingDatabase.GetTemplate(next.Id), h, 0)), 0, copy);
            stood++;
        }
        Check($"halls fill the open ground wall to wall ({stood} on {room} free hexes)", stood > 6 && copy.Count(b => b.IsPlaced) == save.Buildings.Count(b => b.IsPlaced) + stood, $"{waiting} waiting");
        Check($"none stands on a landmark ({landmarks.Count} on the campus)", landmarks.Count > 0
            && !copy.Exists(b => b.IsPlaced && CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(b.Id), new Vector2I(b.Q, b.R), b.Rotation).Exists(landmarks.Contains)));
        grounds.QueueFree();
        await Frames(2);
    }
}

public partial class StrategicView
{
    internal void TickTestMoon() => RunLunationTick(SaveManager.ActiveSave.Cycle);

    internal void PickTestGround(Vector2I coord) => OnHomeGroundPicked(coord);

    /// <summary>The first ground this hall may move to that is not where it stands.</summary>
    internal Vector2I TestOpenGround(string buildingId, Vector2I notHere)
        => SaveManager.ActiveSave.Ledger.CampusMap.Tiles.Select(t => new Vector2I(t.Q, t.R))
            .First(c => c != notHere && _atlas3D.HomePlacementRefusal(buildingId, c, 0) == null);

    /// <summary>Press a button on the move card. False when it is off.</summary>
    internal bool PressTestMove(string startsWith)
    {
        Button button = _moveBox.FindChildren("*", nameof(Button), true, false).OfType<Button>()
            .FirstOrDefault(b => !b.Disabled && !b.IsQueuedForDeletion() && b.Text.StartsWith(startsWith));
        button?.EmitSignal(BaseButton.SignalName.Pressed);
        return button != null;
    }

    /// <summary>Scroll the open card to the line that starts with this.</summary>
    internal void ShowTestText(string startsWith)
    {
        Label line = _floatingPanel.FindChildren("*", nameof(Label), true, false).OfType<Label>()
            .FirstOrDefault(l => !l.IsQueuedForDeletion() && l.Text.StartsWith(startsWith)) ?? throw new InvalidOperationException($"The card has no line '{startsWith}'.");
        Node at = line;
        while (at is not ScrollContainer)
        {
            at = at.GetParent();
        }
        var scroll = (ScrollContainer)at;
        scroll.ScrollVertical = (int)(line.GlobalPosition.Y - scroll.GlobalPosition.Y) + scroll.ScrollVertical;
    }

    /// <summary>Choose a building in the row of the honor whose picker does not hold it yet.</summary>
    internal void PickTestHonor(string companionId, string building)
    {
        string title = CampusHonors.Title(CampusHonors.All(SaveManager.ActiveSave).Find(h => h.Key.EndsWith(companionId)));
        Label line = _floatingPanel.FindChildren("*", nameof(Label), true, false).OfType<Label>().First(l => !l.IsQueuedForDeletion() && l.Text.StartsWith(title));
        OptionButton picker = line.GetParent().GetChild(line.GetIndex() + 1).GetChildren().OfType<OptionButton>().Last();
        int at = Enumerable.Range(0, picker.ItemCount).First(i => picker.GetItemText(i) == building);
        picker.Select(at);
        picker.EmitSignal(OptionButton.SignalName.ItemSelected, at);
    }
}
#endif
