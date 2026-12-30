#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CampusProjectDrill.cs  (partial of SceneMomentDrill)
//
// Purpose:        Walk the campus projects through the scenes a player
//                 goes through: pay for the Library, pin it, find its
//                 site on the field map, win the original, carry it home
//                 and finish the tier; lose one on a failed expedition;
//                 fail and pass the relief drill on its real board;
//                 restore the Refectory and carry a meal.
//
//                 `godot --headless -- --verify-campus-projects`, with a
//                 user folder that holds no saves (set XDG_DATA_HOME to
//                 an empty folder). Exit 0 when everything passed. With a
//                 display, FA_SHOTS names a folder for pictures.
// Layer:          Debug tools
// Collaborators:  SceneMomentDrill.cs (getting about),
//                 ExpeditionManager.CampusProjects.cs, ReliefDrill.cs,
//                 GameBootstrap.cs (the argument)
// See:            docs/eternal_academy_v1.md section 9
// ============================================================

public partial class SceneMomentDrill
{
    /// <summary>Walk the campus projects instead of the closed and reopened outing.</summary>
    internal bool Campus;

    private async Task Shot(string name)
    {
        string folder = OS.GetEnvironment("FA_SHOTS");
        if (folder.Length == 0 || DisplayServer.GetName() == "headless")
        {
            return;
        }
        RenderingServer.RenderLoopEnabled = true;   // off between pictures: a software renderer needs seconds a frame
        await Frames(12);
        foreach (Button button in GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>())
        {
            if (button.Text is "Understood" or "Noted" && button.IsVisibleInTree())
            {
                button.EmitSignal(BaseButton.SignalName.Pressed);   // first-visit notes over the thing pictured
            }
        }
        await Frames(4);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        RenderingServer.RenderLoopEnabled = false;
    }

    private async Task<StrategicView> City()
    {
        PlayerSession.StartInCityOnOpen = true;
        return await CloseAndLoad<StrategicView>();
    }

    private async Task RunCampusProjects()
    {
        _copy = ProjectSettings.GlobalizePath("user://saves_before");
        Engine.TimeScale = 5;
        GD.Seed(5);
        SaveManager.NewGame(Slot, "Drill", "Chronomancer");
        GuildSaveData save = SaveManager.ActiveSave;
        CycleState cycle = save.Cycle;
        cycle.WorldSeed = 9;
        PrologueDirector.ForceComplete(save);
        CycleInitializer.EnsureSaveSeeded();
        CycleInitializer.EnsureCycleWorld();
        ExpeditionAnchors.EnsureCastleSited(cycle);
        ExpeditionAnchors.EnsureFieldPartySited(cycle);
        ExpeditionAnchors.EnsurePrimaryParty(cycle);
        ExpeditionAnchors.ReconcilePostings(cycle);
        save.Gold += 400;
        save.BuildMaterials += 400;
        var grounds = new CampusGridManager { HexTileScene3D = GD.Load<PackedScene>("res://Scenes/Combat/HexTile.tscn") };
        AddChild(grounds);
        grounds.LoadFromSave(save.Ledger.CampusMap, save.Buildings);
        foreach (string id in new[] { "arcane_library", "training_grounds" })
        {
            if (CampusBuildings.BuiltTier(save, id) == 0)
            {
                CampusConstruction.TryBuildOrUpgrade(save, id);
            }
            if (!CampusBuildings.Find(save, id).IsPlaced)
            {
                Building template = BuildingDatabase.GetTemplate(id);
                Vector2I at = save.Ledger.CampusMap.Tiles.Select(t => new Vector2I(t.Q, t.R)).First(c => grounds.CanPlaceBuilding(template, c, 0));
                grounds.PlaceBuilding(id, at, 0, save.Buildings);
            }
            Check($"{id} stands at tier 1", CampusBuildings.WorkingTier(save, id) == 1);
        }
        grounds.QueueFree();
        Check("the Library's project can be pinned", CampusProjects.Pin(save, "arcane_library_2"));
        SaveManager.Save();

        StrategicView city = await City();
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("1_library_card");
        city.OpenTestCard("training_grounds");
        await Frames(5);
        await Shot("2_training_card");
        city.OpenTestCard("grand_hall");
        await Frames(5);
        await Shot("3_grand_hall");

        await RecoverOriginal(lose: true);
        await RecoverOriginal(lose: false);
        await FinishLibrary();
        CampusProjects.TryContribute(SaveManager.ActiveSave, "training_grounds_2", 60, 50);
        await RunReliefDrills();
        await RestoreRefectory();
    }

    private async Task<ExpeditionManager> SetOut()
    {
        StrategicView map = await CloseAndLoad<StrategicView>();
        CycleState cycle = SaveManager.ActiveSave.Cycle;
        FieldParty party = ExpeditionAnchors.EnsurePrimaryParty(cycle);
        party.BusyUntilDay = 0;
        map.DeployTestParty(cycle, party);
        return await Arrive<ExpeditionManager>();
    }

    private async Task<ExpeditionManager> WinFight()
    {
        await Arrive<CombatManager>();
        EncounterRouter.Instance.OnCombatFinished(playerWon: true);
        (await Arrive<CardRewardScreen>()).SkipTest();
        return await Arrive<ExpeditionManager>();
    }

    private async Task<ExpeditionManager> WalkToSite(ExpeditionManager field)
    {
        for (int i = 0; i < 4000 && !field.AtTestPage; i++)
        {
            if (i % 30 == 0)
            {
                field.WalkTestLead();
            }
            await Frames(1);
            if (!IsInstanceValid(field) || !field.IsInsideTree() || SceneTransition.IsTransitioning)
            {
                field = await WinFight();   // a patrol on the way
            }
        }
        Check("the party walks to the marked site and its page opens", field.AtTestPage, field.TestStanding());
        return field;
    }

    private async Task RecoverOriginal(bool lose)
    {
        ExpeditionManager field = await SetOut();
        Check("an expedition with a pinned project gets a site", field.TestLead().Length > 0,
            $"pinned {CampusProjects.Pinned(SaveManager.ActiveSave)?.Id}, interval {Interval.Walking(SaveManager.ActiveSave.Cycle)}, "
            + $"lead {string.Join(";", SaveManager.ActiveSave.Cycle.ProjectLeads)}, party {field.TestPartyId}");
        string lead = field.TestLead();
        field = await CloseAndLoad<ExpeditionManager>();
        Check("the site is where it was after a restart", field.TestLead() == lead, $"{lead} became {field.TestLead()}");
        if (!lose)
        {
            await Shot("4_field_mark");
        }
        field = await WalkToSite(field);
        if (!lose)
        {
            await Shot("5_site_page");
        }
        string party = field.TestPartyId;
        field.ChooseTestPage(0);
        await Arrive<CombatManager>();
        Check("the original is guarded", CampusProjects.Claims(SaveManager.ActiveSave.Cycle, party).Exists(c => c.State.StartsWith("staked")));
        await WinFight();
        field = await CloseAndLoad<ExpeditionManager>();
        Check("the won original is carried, after a restart too", CampusProjects.Claims(SaveManager.ActiveSave.Cycle, field.TestPartyId)
            .Exists(c => c.State == CampusProjects.ClaimHeld && c.RouteId == "original"));
        Check("and proves nothing yet", !CampusProjects.IsQualified(SaveManager.ActiveSave, CampusProjects.Get("arcane_library_2")));
        if (!lose)
        {
            await Shot("6_carried_home");
        }
        field.EndTestExpedition(lose);
        await Frames(10);
        GuildSaveData save = SaveManager.ActiveSave;
        bool proved = CampusProjects.IsQualified(save, CampusProjects.Get("arcane_library_2"));
        Check(lose ? "a failed expedition loses it" : "coming home proves it", proved == !lose);
        Check("and nothing is carried any more", CampusProjects.Claims(save.Cycle, field.TestPartyId).Count == 0);
    }

    private async Task FinishLibrary()
    {
        await City();
        GuildSaveData save = SaveManager.ActiveSave;
        CampusProjectDefinition def = CampusProjects.Get("arcane_library_2");
        save.Gold += 300;
        save.BuildMaterials += 300;
        var (gold, materials) = CampusProjects.Remaining(save, def);
        Check($"the original covers 40 materials ({gold} gold, {materials} materials left)", materials == 60);
        Check("the rest is paid in", CampusProjects.TryContribute(save, def.Id, gold, materials) != null,
            CampusProjects.CannotContributeReason(save, def, gold, materials));
        Check("nothing stands in the way of finishing", CampusConstruction.CannotBuildReason(save, "arcane_library") == null,
            CampusConstruction.CannotBuildReason(save, "arcane_library"));
        SaveManager.Save();
        StrategicView city = await City();
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("7_library_ready");
        city.PressTestCard("Finish ");
        Check("the card's button raises the Library", CampusBuildings.BuiltTier(SaveManager.ActiveSave, "arcane_library") == 2);
    }

    private async Task RunReliefDrills()
    {
        StrategicView city = await City();
        string party = string.Join(",", SaveManager.ActiveSave.Companions.Select(c => $"{c.Id}:{c.ExpeditionHP}:{c.InjuredLunationsRemaining}"));
        int day = SaveManager.ActiveSave.Cycle.Calendar.AbsoluteDay;
        int gold = SaveManager.ActiveSave.Gold;
        CampusProjectDefinition def = CampusProjects.Get(ReliefDrill.ProjectId);
        foreach (bool pass in new[] { false, true })
        {
            city.OpenTestCard("training_grounds");
            await Frames(5);
            city.PressTestCard("Run the relief drill");
            CombatManager fight = await Arrive<CombatManager>();
            await fight.WalkReliefDrill(pass, Frames, Shot);
            city = await Arrive<StrategicView>();
            await Frames(60);
            await Shot(pass ? "10_drill_passed" : "9_drill_failed");
            Check(pass ? "the handoff passes the drill" : "standing still fails the drill",
                CampusProjects.IsQualified(SaveManager.ActiveSave, def) == pass);
            if (!pass)
            {
                city = await City();
            }
        }
        GuildSaveData save = SaveManager.ActiveSave;
        Check("the drill cost and paid nothing", save.Gold == gold && save.Cycle.Calendar.AbsoluteDay == day
            && string.Join(",", save.Companions.Select(c => $"{c.Id}:{c.ExpeditionHP}:{c.InjuredLunationsRemaining}")) == party);
        Check("the next fight brings the guild's own party", PlayerSession.ScriptedParty == null);
    }

    private async Task RestoreRefectory()
    {
        GuildSaveData save = SaveManager.ActiveSave;
        CampusProjects.Pin(save, "refectory");
        CampusProjectDefinition def = CampusProjects.Get("refectory");
        SaveManager.Save();
        ExpeditionManager field = await SetOut();
        field = await WalkToSite(field);
        await Shot("11_refectory_site");
        field.ChooseTestPage(0);
        await Frames(20);
        Check("the ledger is found at once", CampusProjects.IsQualified(SaveManager.ActiveSave, def));
        field.EndTestExpedition(lose: false);
        await Frames(10);
        SaveManager.ActiveSave.Ledger.MetaNarrativeFlags.Add(CampusMeals.RestoredFlag);
        SaveManager.Save();
        StrategicView city = await City();
        city.OpenTestMeals();
        await Shot("12_meal_picker");
        SaveManager.ActiveSave.Cycle.MealPlan = CampusMeals.Lunch;
        SaveManager.Save();

        field = await SetOut();
        Check("the party carries the meal", CampusMeals.Carried(SaveManager.ActiveSave.Cycle, field.TestPartyId).left == 1);
        field.OpenTestFight();
        field = await WinFight();
        await Frames(20);
        await Shot("13_after_meal");
        Check("a won fight serves it", CampusMeals.Carried(SaveManager.ActiveSave.Cycle, field.TestPartyId).left == 0);
        Check("the timeline's end lists what it keeps", CampusProjects.CarriedLines(SaveManager.ActiveSave) != null);
    }
}

public partial class ExpeditionManager
{
    internal string TestPartyId => _fieldPartyId;

    internal bool AtTestPage => _narrativePanel.Visible;

    internal string TestLead() => TryProjectLead(out var def, out _, out int x, out int y) ? $"{def.Id} at {x},{y}" : "";

    internal string TestStanding() =>
        $"{TestPlace()}, wants {TestLead()}, moving {_party.IsMoving}, striding {_striding}, ambush {_ambushPending}, over {ExpeditionComplete}, "
        + $"path {(TryProjectLead(out _, out Vector2I at, out _, out _) ? string.Join(" ", TestPath(at) ?? new List<Vector2I>()) : "")}, "
        + $"scout {_pendingEncounter != null}, says '{_infoLabel?.Text}'";

    internal void WalkTestLead()
    {
        if (_party.IsMoving || _striding || !TryProjectLead(out _, out Vector2I at, out _, out _))
        {
            return;
        }
        CombatSummaryPanel summary = GetNodeOrNull<CombatSummaryPanel>("CombatSummaryPanel");
        if (summary != null)
        {
            summary.ContinueTest();
            return;
        }
        List<Vector2I> path = TestPath(at);
        HandleTileOrder(path?.Count > 0 ? path[0] : at);
    }

    /// <summary>Press the page's nth choice and then Continue.</summary>
    internal void ChooseTestPage(int index) => _narrativePanel.PressTest(index);

    internal void EndTestExpedition(bool lose)
    {
        if (lose)
        {
            FailExpedition("The drill lost this one.");
        }
        else
        {
            Extract();
        }
    }
}

public partial class NarrativeEncounterPanel
{
    internal void PressTest(int index)
    {
        _choiceContainer.GetChildren().OfType<Button>().Where(b => !b.IsQueuedForDeletion()).ElementAt(index)
            .EmitSignal(BaseButton.SignalName.Pressed);
        if (Visible && _continueButton.Visible)
        {
            OnContinuePressed();
        }
    }
}

public partial class StrategicView
{
    internal void OpenTestCard(string buildingId) => OnHomeBuildingPicked(buildingId, Vector2I.Zero);

    internal void OpenTestMeals() => ShowMealPicker();

    internal void PressTestCard(string startsWith)
    {
        Button button = _floatingPanel.FindChildren("*", nameof(Button), true, false).OfType<Button>()
            .FirstOrDefault(b => !b.Disabled && !b.IsQueuedForDeletion() && b.Text.StartsWith(startsWith))
            ?? throw new InvalidOperationException($"The card has no live button '{startsWith}'.");
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }
}

public partial class CombatManager
{
    /// <summary>Play the relief drill on its own board: the handoff, or two rounds of standing still.</summary>
    internal async Task WalkReliefDrill(bool pass, Func<int, Task> frames, Func<string, Task> shot)
    {
        if (isInDeploymentPhase)
        {
            OnConfirmDeploymentPressed();
        }
        await SettleDrill(frames);
        List<Unit> pair = playerUnits.Where(u => u.CompanionId?.StartsWith("drill_") == true).ToList();
        if (pair.Count != 2 || _drillMarks?.Count != 2 || playerUnits.Any(u => u.CompanionId == "wizard"))
        {
            throw new InvalidOperationException($"The drill opened with {playerUnits.Count} units and {_drillMarks?.Count} marks.");
        }
        GD.Print($"[MomentDrill] {ObjectiveBannerText()}");
        await shot(pass ? "8_drill_round_1" : "8_drill_start");
        if (!pass)
        {
            await EndDrillRound(frames);
            return;
        }
        var (first, mark) = pair.SelectMany(u => _drillMarks.Select(m => (u, m)))
            .OrderBy(p => grid.Distance(p.u.CurrentTile.Axial, p.m)).First();
        Unit second = pair.Find(u => u != first);
        StepDrill(first, a => grid.Distance(a, mark));
        StepDrill(second, a => _drillMarks.Contains(a) ? 99 : grid.Distance(a, mark));
        await EndDrillRound(frames);
        GD.Print($"[MomentDrill] {ObjectiveBannerText()}");
        await shot("8_drill_round_2");
        if (!IsValidActor(first) || !IsValidActor(second))
        {
            throw new InvalidOperationException("A martial fell in round 1.");
        }
        StepDrill(first, a => a == mark ? 99 : 0);
        StepDrill(second, a => grid.Distance(a, mark));
        await EndDrillRound(frames);
    }

    private void StepDrill(Unit unit, Func<Vector2I, int> score)
    {
        Vector2I from = unit.CurrentTile.Axial;
        Vector2I to = from;
        for (int i = 0; i < 6 && IsValidActor(unit) && unit.CanMove() && unit.CurrentActionPoints > 0; i++)
        {
            Vector2I at = unit.CurrentTile.Axial;
            SelectUnit(unit);
            to = grid.GetReachableTilesWithCost(unit).Keys.Append(at).OrderBy(score).ThenBy(a => a == at ? 0 : 1).First();
            if (to == at)
            {
                break;
            }
            TryMoveSelectedUnit(grid.GetTileView(to));
        }
        GD.Print($"[MomentDrill] {unit.DisplayName} goes from {from} to {to}, and stands on {unit.CurrentTile?.Axial}.");
    }

    private async Task SettleDrill(Func<int, Task> frames)
    {
        for (int i = 0; i < 1200 && IsInstanceValid(this) && IsInsideTree() && (currentPhase != CombatPhase.PlayerTurn
             || enemyPhaseRunning || _triggerDrainRunning || PriorityWindowOpen || _activeChoice != null); i++)
        {
            if (_activeChoice != null)
            {
                OnChoiceCancelled();
            }
            else if (PriorityWindowOpen)
            {
                OnPriorityPassPressed();
            }
            await frames(1);
        }
        await frames(10);
    }

    private async Task EndDrillRound(Func<int, Task> frames)
    {
        OnEndTurnPressed();
        if (_endTurnConfirmPending)
        {
            OnEndTurnPressed();
        }
        await frames(5);
        await SettleDrill(frames);
    }
}
#endif
