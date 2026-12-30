#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CampusWelcomeWalk.cs  (partial of SceneMomentDrill, StrategicView)
//
// Purpose:        Walk the first return and a deck that is too small
//                 through the real screens: the campus page and each of
//                 its answers, then "Take the field" with seven cards.
//                 Run as a part of the campus walk
//                 (--verify-campus-projects, FA_PART=welcome).
// Layer:          Debug tools
// Collaborators:  CampusProjectDrill.cs (the walk), CampusReadyAssert.cs
//                 (the rules one by one)
// See:            docs/eternal_academy_v1.md section 18
// ============================================================

public partial class SceneMomentDrill
{
    private async Task WalkWelcome()
    {
        GuildSaveData save = SaveManager.ActiveSave;
        // The walk starts with both halls standing. This guild has only the Library.
        save.Ledger.MetaNarrativeFlags.Remove(FirstLunation.SkippedFlag);
        BuildingSaveData yard = CampusBuildings.Find(save, "training_grounds");
        yard.Tier = 0;
        yard.IsPlaced = false;
        save.TotalRuns = 1;
        SaveManager.Save();

        StrategicView hub = await Hub();
        await WelcomePage(hub);
        await Shot("80_first_return");
        Check("a hall that stands is offered as its next step", hub.WelcomeText().Contains("Expanded Stacks"), hub.WelcomeText());
        Check("the other is offered with its price", hub.WelcomeText().Contains("Raise the Training Grounds: 80 gold and 80 materials"), hub.WelcomeText());
        hub = await Hub();
        await WelcomePage(hub);   // the game was closed on the page
        hub.PressWelcome("Raise the Training Grounds");
        await Frames(3);
        Check("and says which hall to look for", hub.TestHints().Contains("Then choose Training Grounds from the list."), hub.TestHints());
        await Shot("81_build_on");
        Check("choosing a hall enters the city with Build on", hub.TestBuildOn(), "");
        Check("and it buys nothing", CampusBuildings.BuiltTier(SaveManager.ActiveSave, "training_grounds") == 0);

        hub = await Hub();
        await Seconds(4);
        Check("the page is shown once", !hub.WelcomeShown());

        foreach (var (answer, what) in new[] { ("Go to the Arcane Library", "card"), ("Restore the Refectory", "landmark"), ("Not now", "nothing") })
        {
            SaveManager.ActiveSave.Ledger.Campus.WelcomeSeen = false;
            SaveManager.Save();
            hub = await Hub();
            await WelcomePage(hub);
            hub.PressWelcome(answer);
            await Frames(20);
            await Shot("82_" + what);
            Check($"\"{answer}\" leads to the {what}", hub.TestLedTo(what), what);
        }

        // Thin Deck has ended, and seven cards are left in the deck.
        save = SaveManager.ActiveSave;
        while (save.PlayerDeck.ActiveDeckInstanceIds.Count > CardHalls.ThinDeckFloor)
        {
            PlayerDeckService.UnslotCard(save, save.PlayerDeck.ActiveDeckInstanceIds[0]);
        }
        SaveManager.Save();
        hub = await Hub();
        ConfirmationDialog picker = hub.OpenTestPicker();
        await Frames(10);
        await Shot("83_deck_too_small");
        Check("Go is off, and the reason is written out", picker.GetOkButton().Disabled
            && picker.FindChildren("*", nameof(Label), true, false).OfType<Label>().Any(l => l.Visible && l.Text.Contains("needs 10. Add 3")));
        picker.Hide();
        hub.DeployTestParty(SaveManager.ActiveSave.Cycle, ExpeditionAnchors.EnsurePrimaryParty(SaveManager.ActiveSave.Cycle));
        await Frames(10);
        Check("no other way sets out either", GetTree().CurrentScene == hub && !SceneTransition.IsTransitioning);
        picker.EmitSignal(AcceptDialog.SignalName.CustomAction, "open_deck");
        DeckEditorUi editor = await Arrive<DeckEditorUi>();
        await Shot("84_deck_editor");
        Check("the button opens the deck, which says what to add", editor.FindChildren("*", nameof(Label), true, false).OfType<Label>()
            .Any(l => l.Text.StartsWith("Add 3 more cards from your stash")));

        save = SaveManager.ActiveSave;   // every close loads the save again
        foreach (OwnedCard card in save.PlayerDeck.Cards.Where(c => !save.PlayerDeck.ActiveDeckInstanceIds.Contains(c.InstanceId)).Take(3).ToList())
        {
            PlayerDeckService.SlotCard(save, card.InstanceId);
        }
        SaveManager.Save();
        hub = await Hub();
        picker = hub.OpenTestPicker();
        await Frames(10);
        Check("a full deck may go", !picker.GetOkButton().Disabled);

        // A collection of six cards: the school lends four.
        save = SaveManager.ActiveSave;
        foreach (OwnedCard card in save.PlayerDeck.Cards.Skip(6).ToList())
        {
            save.PlayerDeck.Cards.Remove(card);
            save.PlayerDeck.ActiveDeckInstanceIds.Remove(card.InstanceId);
        }
        SaveManager.Save();
        hub = await Hub();
        hub.FirstLunationGo(FirstLunation.Deck);
        await Arrive<DeckEditorUi>();
        await Shot("85_lent_cards");
        hub = await Hub();
        hub.DeployTestParty(SaveManager.ActiveSave.Cycle, ExpeditionAnchors.EnsurePrimaryParty(SaveManager.ActiveSave.Cycle));
        ExpeditionManager field = await Arrive<ExpeditionManager>();
        field.OpenTestFight();
        CombatManager fight = await Arrive<CombatManager>();
        Check("a guild with six cards sets out and is dealt ten", fight.TestWizardDeck() >= 10, $"{fight.TestWizardDeck()}");
        Check("and still owns six", SaveManager.ActiveSave.PlayerDeck.Cards.Count == 6);
    }

    /// <summary>The hub on the world map, as after an expedition.</summary>
    private async Task<StrategicView> Hub()
    {
        PlayerSession.StartInCityOnOpen = false;
        return await CloseAndLoad<StrategicView>();
    }

    private async Task Seconds(double seconds)
    {
        for (double t = 0; t < seconds; t += GetProcessDeltaTime())
        {
            await Frames(1);
        }
    }

    private async Task WelcomePage(StrategicView hub)
    {
        for (int i = 0; i < 3000 && !hub.WelcomeShown(); i++)
        {
            await Frames(1);
            hub.PassOtherPages();
        }
        Check("the campus page is shown", hub.WelcomeShown());
    }
}

public partial class StrategicView
{
    private bool PageIs(string id) => _cityNarrativePanel is { Visible: true } && _cityNarrativePanel.TestPage == id;

    internal bool WelcomeShown() => PageIs("campus_welcome");

    /// <summary>Answer any story page that comes first with its last choice.</summary>
    internal void PassOtherPages()
    {
        if (_cityNarrativePanel is { Visible: true } && !WelcomeShown())
        {
            _cityNarrativePanel.TestAnswer("");
        }
    }

    internal string WelcomeText() => string.Join("\n", _cityNarrativePanel.FindChildren("*", nameof(Button), true, false).OfType<Button>().Select(b => b.Text));

    internal void PressWelcome(string startsWith) => _cityNarrativePanel.TestAnswer(startsWith);

    internal string TestHints() => string.Join("\n", _cityExploreToasts.FindChildren("*", nameof(Label), true, false).OfType<Label>().Select(l => l.Text));

    internal bool TestBuildOn() => _atlas3D.CityMode && _atlas3D.ActiveCityIsHome && _buildMode;

    internal bool TestLedTo(string what) => what switch
    {
        "card" => _floatingPanel != null && _atlas3D.CityMode,
        "landmark" => PageIs("campus_refectory_beat1"),
        _ => _floatingPanel == null && !_cityNarrativePanel.Visible && !_buildMode,
    };

    internal ConfirmationDialog OpenTestPicker()
    {
        FieldParty party = ExpeditionAnchors.EnsurePrimaryParty(SaveManager.ActiveSave.Cycle);
        _selectedPieceId = party.Id;
        OpenFieldPartyPicker(new StagingPoint { X = party.X, Y = party.Y, Name = party.Name });
        return GetChildren().OfType<ConfirmationDialog>().Last();
    }
}

public partial class NarrativeEncounterPanel
{
    internal string TestPage => _encounter?.Id ?? "";

    /// <summary>Press the choice that starts with this, or the last one for "", and go on past its result.</summary>
    internal void TestAnswer(string startsWith)
    {
        Button pick = _choiceContainer.GetChildren().OfType<Button>().LastOrDefault(b => !b.IsQueuedForDeletion() && !b.Disabled && b.Text.StartsWith(startsWith))
            ?? throw new InvalidOperationException($"No choice starts with '{startsWith}'.");
        string page = TestPage;
        pick.EmitSignal(BaseButton.SignalName.Pressed);
        if (Visible && TestPage == page)
        {
            OnContinuePressed();
        }
    }
}

public partial class CombatManager
{
    internal int TestWizardDeck() => playerUnits.Find(u => u.CompanionId == "wizard")?.DeckData?.TotalCards ?? 0;
}
#endif
