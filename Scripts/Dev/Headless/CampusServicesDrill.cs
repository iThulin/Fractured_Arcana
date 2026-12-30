#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CampusServicesDrill.cs  (partial of SceneMomentDrill)
//
// Purpose:        Walk the restored landmarks and the way back from ruin
//                 through the scenes a player goes through: finish all
//                 six landmarks in reverse order from the city, take the
//                 celebration to the Grand Hall, name a chair, win and lose
//                 the recovery and cleansing fights from their buttons, and
//                 read a studied faction's plans in a field fight. The
//                 doctrine layouts are asserted in CampusServicesAssert.cs.
//
//                 FA_PART=services of --verify-campus-projects.
// Layer:          Debug tools
// Collaborators:  CampusProjectDrill.cs (getting about),
//                 StrategicView.CampusServices.cs, CampusRecovery.cs
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

public partial class SceneMomentDrill
{
    private async Task WalkServices()
    {
        SaveManager.Save();
        StrategicView city = await City();
        GuildSaveData save = SaveManager.ActiveSave;
        save.Ledger.RecordDeed(MarginaliaService.DeedKey("hess"), 1);
        Companion hurt = save.Companions.First(c => c.Id == "brannoc_helm");
        hurt.IsRecruited = true;
        hurt.InjuredLunationsRemaining = 2;
        foreach (string id in CampusLandmarkServices.Six.Reverse())
        {
            foreach (var beat in CampusLandmarkRegistry.Get(id).Beats)
            {
                foreach (string evidence in beat.Encounter.Choices.Select(c => c.RequiredFlag).Where(f => f != ""))
                {
                    save.Ledger.MetaNarrativeFlags.Add(evidence);
                }
                city.PickTestLandmark(id);
                await Frames(3);
                city.PressTestPage(0);
                await Frames(3);
            }
            Check($"{id} opens its service as it is restored", city.TestPageId is { } page && (page == $"campus_service_{id}" || page == "campus_meal_picker"), city.TestPageId);
            await Shot($"20_{id}");
            int choice = city.TestPageChoices().FindIndex(l => l.StartsWith("Treat") || l.StartsWith("Study") || l.StartsWith("Packed"));
            city.PressTestPage(choice >= 0 ? choice : city.TestPageChoices().Count - 1);
            await Frames(3);
        }
        Check("the choices were kept", hurt.InjuredLunationsRemaining == 1 && save.Cycle.StudiedFaction == "hess" && save.Cycle.MealPlan == CampusMeals.Lunch,
            $"{hurt.InjuredLunationsRemaining}, {save.Cycle.StudiedFaction}, {save.Cycle.MealPlan}");
        city.CloseTestPanel();
        for (int i = 0; i < 1500 && city.TestPageId != "campus_academy_wakes"; i++)
        {
            await Frames(1);
            if (city.TestPageId is { } other && other != "campus_academy_wakes")
            {
                GD.Print($"[MomentDrill] First: {other}");
                city.PressTestPage(0);
            }
        }
        Check("the celebration comes by itself", city.TestPageId == "campus_academy_wakes", city.TestQuiet());
        await Shot("21_celebration");
        city.PressTestPage(0);
        await Frames(10);
        Check("and is not owed again", !AcademyWakes.CelebrationDue(save));

        // The Grand Hall, with a ruin and an overrun hall that nothing can pay for.
        BuildingSaveData ruin = CampusBuildings.Find(save, "training_grounds");
        BuildingSaveData fouled = CampusBuildings.Find(save, "arcane_library");
        TeleportSigil.DamageBuilding(save, ruin.Id, 25);
        Check("the wards take the first hit", ruin.CurrentIntegrity == 5 && save.Cycle.GatehouseSpent);
        TeleportSigil.DamageBuilding(save, ruin.Id, 25);
        CampusBlight.CorruptBuildingLand(save, fouled.Id, 3);
        save.BuildMaterials = 0;
        save.ArcaneSplinters = 0;
        int price = CampusConstruction.RebuildCost(ruin);
        SaveManager.Save();
        city = await City();
        await Shot("22_courtyard");
        city.OpenTestCard("grand_hall");
        await Frames(5);
        city.NameTestChair("Wren");
        Check("a chair takes a name", AcademyWakes.Chair(SaveManager.ActiveSave, 0) == "Wren");
        await Frames(5);
        await Shot("23_hall_damage");
        city.ShowTestChairs();
        await Frames(5);
        await Shot("23_hall_chairs");

        await RecoveryFight(city, "Fight to recover", won: true, "24_mason");
        save = SaveManager.ActiveSave;
        ruin = CampusBuildings.Find(save, "training_grounds");
        Check("a won fight takes 40 off the ruin", CampusConstruction.RebuildCost(ruin) == price - 40 && save.BuildMaterials == 0, $"{price} became {CampusConstruction.RebuildCost(ruin)}, {save.BuildMaterials} materials");
        Check("and uses the moon", CampusRecovery.CannotFightReason(save, CampusRecovery.Recover, ruin.Id) != null && save.Cycle.CampusFight == "");
        city = await Arrive<StrategicView>();
        city.OpenTestCard("arcane_library");
        await Frames(5);
        await Shot("25_overrun_card");
        await RecoveryFight(city, "Fight to cleanse", won: false, "26_cleanser");
        save = SaveManager.ActiveSave;
        Check("a lost one changes nothing but the moon", CampusBuildings.Find(save, "arcane_library").BlightLevel == CampusBlight.MaxLevel
            && CampusRecovery.CannotFightReason(save, CampusRecovery.Cleanse, "arcane_library") != null);
        save.Cycle.CleansingMoon = 0;
        city = await Arrive<StrategicView>();
        city.OpenTestCard("grand_hall");
        await Frames(5);
        await RecoveryFight(city, "Fight to cleanse", won: true, "");
        Check("a won one reopens the hall", CampusBuildings.Find(SaveManager.ActiveSave, "arcane_library").IsFunctional);

        // A fight that was closed is offered again.
        save = SaveManager.ActiveSave;
        save.Cycle.CampusFight = "recover|training_grounds";
        save.Cycle.RecoveryMoon = 0;
        SaveManager.Save();
        await City();
        save = SaveManager.ActiveSave;
        Check("a fight that never came back is offered again", save.Cycle.CampusFight == "" && CampusRecovery.CannotFightReason(save, CampusRecovery.Recover, "training_grounds") == null);

        // The reading, in the first field fight that has the faction.
        ExpeditionManager field = await SetOut();
        Check("the party carries the study", SaveManager.ActiveSave.Cycle.PartyStudies.GetValueOrDefault(field.TestPartyId) == "hess");
        field.OpenTestFight();
        CombatManager fight = await Arrive<CombatManager>();
        fight.WalkDeploy();
        await Frames(30);
        Check("a fight without the faction keeps the study", SaveManager.ActiveSave.Cycle.PartyStudies.ContainsKey(field.TestPartyId));
        var (hidden, read, others) = fight.WalkStudy("hess");
        Check("round 1 shows the faction's plan and nobody else's", hidden && read && others);
        Check("and that uses it", !SaveManager.ActiveSave.Cycle.PartyStudies.ContainsKey(field.TestPartyId));
    }

    private async Task RecoveryFight(StrategicView city, string button, bool won, string picture)
    {
        city.PressTestCard(button);
        CombatManager fight = await Arrive<CombatManager>();
        await Frames(30);
        string banner = fight.TestGoal(out string kind, out int ward);
        Check($"'{button}' keeps one person alive", kind == CombatObjectiveDef.KindProtect && ward > 0, $"{kind}, {ward}, '{banner}'");
        if (picture != "")
        {
            await Shot(picture);
        }
        EncounterRouter.Instance.OnCombatFinished(playerWon: won);
        await Arrive<StrategicView>();
        await Frames(60);
    }
}

public partial class NarrativeEncounterPanel
{
    internal string TestId => Visible ? _encounter?.Id : null;

    internal List<string> TestLabels()
        => _choiceContainer.GetChildren().OfType<Button>().Where(b => !b.IsQueuedForDeletion()).Select(b => b.Text).ToList();
}

public partial class StrategicView
{
    /// <summary>What a story page is waiting for, for a failed check.</summary>
    internal string TestQuiet() => $"page {TestPageId ?? "none"}, quiet {ChronicleQuiet()}, takes input {_atlas3D?.AcceptInput}, home {InCityView && _atlas3D?.ActiveCityIsHome == true}, "
        + $"founding due {FoundingStage.Due(SaveManager.ActiveSave)}, due {AcademyWakes.CelebrationDue(SaveManager.ActiveSave)}, wait {_chronicleWait:0.00}, "
        + $"panel {TopMapPanelClose()?.Method.DeclaringType?.Name}, dialogs {string.Join(",", GetChildren().OfType<Window>().Where(w => w.Visible).Select(w => w.Name))}";

    /// <summary>Put away the panel on top, as Escape does.</summary>
    internal void CloseTestPanel()
    {
        GD.Print($"[MomentDrill] Closing: {TopMapPanelClose()?.Method.Name}");
        TopMapPanelClose()?.Invoke();
    }

    internal string TestPageId => _cityNarrativePanel?.TestId;

    internal List<string> TestPageChoices() => _cityNarrativePanel.TestLabels();

    internal void PressTestPage(int index) => _cityNarrativePanel.PressTest(index);

    internal void PickTestLandmark(string id)
    {
        var lm = CampusLandmarkRegistry.Get(id);
        OnHomeLandmarkPicked(id, new Vector2I(lm.Q, lm.R));
    }

    internal void ShowTestChairs()
    {
        Button last = _floatingPanel.FindChildren("*", nameof(Button), true, false).OfType<Button>().Last(b => b.Text.StartsWith("Save to layout"));
        Node up = last;
        while (up is not ScrollContainer and not null)
        {
            up = up.GetParent();
        }
        (up as ScrollContainer)?.EnsureControlVisible(last);
    }

    internal void NameTestChair(string name)
    {
        LineEdit chair = _floatingPanel.FindChildren("*", nameof(LineEdit), true, false).OfType<LineEdit>().First(e => e.PlaceholderText == "Left open");
        chair.Text = name;
        chair.EmitSignal(LineEdit.SignalName.TextSubmitted, name);
    }
}

public partial class CombatManager
{
    internal void WalkDeploy() => OnConfirmDeploymentPressed();

    /// <summary>Give one enemy the faction and plan the round again: its plan was hidden, is shown now, and the
    /// others' stay as they were.</summary>
    internal (bool hidden, bool read, bool others) WalkStudy(string faction)
    {
        Unit one = enemyUnits.First(u => IsValidActor(u) && u.CurrentIntent is { Revealed: false });
        bool hidden = !one.CurrentIntent.Revealed;
        one.FactionId = faction;
        PlanAllEnemyIntents();
        bool read = one.CurrentIntent.Revealed;
        bool others = enemyUnits.Where(u => u != one && IsValidActor(u) && u.CurrentIntent != null)
            .All(u => u.CurrentIntent.Revealed == (u.IntentPermanentlyRevealed || AlwaysShowPlan(u)));
        return (hidden, read, others);
    }
}
#endif
