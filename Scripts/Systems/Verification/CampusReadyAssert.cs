using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

// ============================================================
// CampusReadyAssert.cs
//
// Purpose:        The rules for setting out and for the first return, one
//                 by one: the deck minimum with and without Thin Deck,
//                 the cards a small collection is lent, and when the
//                 campus page is due and what it offers.
// Layer:          Verification
// Collaborators:  CardHalls.cs, PlayerDeckService.cs, CampusWelcome.cs,
//                 SaveFileAssert.cs (--verify-saves)
// See:            docs/eternal_academy_v1.md section 18
// ============================================================

public static class CampusReadyAssert
{
    private static StringBuilder _sb;
    private static bool _ok;

    public static bool AssertAll()
    {
        _sb = new StringBuilder("=== CAMPUS READY ASSERTIONS ===\n");
        _ok = true;
        AssertDeckMinimum();
        AssertLentCards();
        AssertWelcome();
        _sb.AppendLine(_ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(_sb.ToString());
        if (!_ok)
        {
            GD.PushError("[CampusReadyAssert] FAILED. See Output panel.");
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

    private static GuildSaveData Guild()
    {
        var save = new GuildSaveData { Ledger = new EternalLedger(), Cycle = new CycleState { CycleNumber = 1, SelectedSchool = "Druid" } };
        save.Cycle.Calendar = new CalendarState { CurrentLunation = 4 };
        StarterDeckLoader.SeedStarterDeck(save, CardSchool.Druid);
        return save;
    }

    private static void AssertDeckMinimum()
    {
        var save = Guild();
        var deck = save.PlayerDeck;
        string party = ExpeditionAnchors.PrimaryFieldPartyId;
        Check("a starter deck may set out", CardHalls.CannotSetOutReason(save, party) == null, CardHalls.CannotSetOutReason(save, party));

        save.Buildings.Add(new BuildingSaveData { Id = Charters.GrandHallId, Tier = 3, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        save.Buildings.Add(new BuildingSaveData { Id = CardHalls.DissolutionId, Tier = 3, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        save.Cycle.Charters.Add(new CharterEntry { BuildingId = CardHalls.DissolutionId, DoctrineId = CardHalls.ThinDeck, ActiveFromLunation = 1 });
        while (deck.ActiveDeckInstanceIds.Count > CardHalls.ThinDeckFloor)
        {
            PlayerDeckService.UnslotCard(save, deck.ActiveDeckInstanceIds[0]);
        }
        Check("Thin Deck is on", CardHalls.ThinDeckActive(save));
        Check("seven cards may set out under Thin Deck", CardHalls.CannotSetOutReason(save, party) == null);

        save.Cycle.Charters.Clear();
        string why = CardHalls.CannotSetOutReason(save, party);
        Check("not once it ends", why != null && why.Contains("7 cards") && why.Contains("needs 10") && why.Contains("Add 3"), why);
        Check("nothing is lent while the stash can fill the deck", CardHalls.LentCards(save).Count == 0);

        save.Cycle.FieldParties.Add(new FieldParty { Id = "field_2" });
        Check("a party without the wizard may go", CardHalls.CannotSetOutReason(save, "field_2") == null);

        foreach (var card in deck.Cards.Where(c => !deck.ActiveDeckInstanceIds.Contains(c.InstanceId)).ToList())
        {
            PlayerDeckService.SlotCard(save, card.InstanceId);
        }
        Check("a filled deck may set out again", CardHalls.CannotSetOutReason(save, party) == null && deck.ActiveDeckInstanceIds.Count == 10);
    }

    private static void AssertLentCards()
    {
        var save = Guild();
        var deck = save.PlayerDeck;
        string party = ExpeditionAnchors.PrimaryFieldPartyId;
        List<string> gone = deck.Cards.Take(4).Select(c => c.BlueprintId).ToList();
        foreach (var card in deck.Cards.Take(4).ToList())
        {
            deck.Cards.Remove(card);
            deck.ActiveDeckInstanceIds.Remove(card.InstanceId);
        }
        List<string> lent = CardHalls.LentCards(save);
        Check("the school lends exactly what is missing", lent.OrderBy(i => i).SequenceEqual(gone.OrderBy(i => i)), string.Join(", ", lent));
        Check("and the party may go", CardHalls.CannotSetOutReason(save, party) == null);
        string before = JsonSerializer.Serialize(deck, SaveManager.JsonOptions);
        Check("a fight is dealt ten cards", PlayerDeckService.HydrateActiveDeck(save).Count(c => c != null) == 10);
        Check("nothing lent is saved", JsonSerializer.Serialize(deck, SaveManager.JsonOptions) == before);

        // A card of your own waits in the stash: it goes in first, and the rest is still lent.
        var stashed = deck.Cards[0];
        PlayerDeckService.UnslotCard(save, stashed.InstanceId);
        string why = CardHalls.CannotSetOutReason(save, party);
        Check("your own card goes in before any is lent", CardHalls.CardsToAdd(save) == 1 && why != null && why.Contains("Add 1 "), why);
        PlayerDeckService.SlotCard(save, stashed.InstanceId);

        // A card whose blueprint is gone cannot be played, so it does not count.
        deck.Cards[0].BlueprintId = "druid:No Such Card|Nothing";
        Check("a card the game no longer knows does not count", CardHalls.CardsInDeck(save) == 5 && CardHalls.LentCards(save).Count == 5);

        foreach (string id in gone.Append(gone[0]))
        {
            PlayerDeckService.SlotCard(save, PlayerDeckService.AddCardToCollection(save, id).InstanceId);
        }
        Check("enough cards of your own send them back", CardHalls.LentCards(save).Count == 0 && CardHalls.CannotSetOutReason(save, party) == null);
    }

    private static void AssertWelcome()
    {
        var save = Guild();
        save.Buildings.Add(new BuildingSaveData { Id = "arcane_library" });
        save.Buildings.Add(new BuildingSaveData { Id = "training_grounds" });
        Check("nothing before the first expedition", !CampusWelcome.Due(save));
        save.TotalRuns = 1;
        Check("due after it", CampusWelcome.Due(save));
        save.Cycle.CycleNumber = 2;
        Check("not in a later timeline", !CampusWelcome.Due(save));
        save.Cycle.CycleNumber = 1;
        save.Ledger.MetaNarrativeFlags.Add(FirstLunation.SkippedFlag);
        Check("not for a guild that skipped the tutorial", !CampusWelcome.Due(save));
        save.Ledger.MetaNarrativeFlags.Remove(FirstLunation.SkippedFlag);

        // Both purses empty: the Refectory is still free, and a hall says what is missing.
        var page = CampusWelcome.Build(save);
        List<string> labels = page.Story.Choices.Select(c => c.Label).ToList();
        Check("it offers three goals, the list and a way out", labels.Count == 5 && page.Goals.Count == 5, string.Join(" / ", labels));
        Check("a hall says its price and what is missing", labels[0].Contains("100 gold and 100 materials") && labels[0].Contains("Not yet: Needs"), labels[0]);
        Check("the Refectory's first step is free", labels[2].Contains("Clearing the hall is free") && page.Goals[page.Story.Choices[2]] == (CampusWelcome.Goal.Landmark, CampusWelcome.RefectoryId));

        save.Ledger.MetaNarrativeFlags.Add("campus_refectory_b1");
        save.Ledger.MetaNarrativeFlags.Add(IntervalStore.KitchenOrderFlag);
        Check("its last step says what it takes", CampusWelcome.Build(save).Story.Choices[2].Label.Contains("up to 15 gold"));

        save.Buildings.RemoveAll(b => b.Id == "arcane_library");
        save.Buildings.Add(new BuildingSaveData { Id = "arcane_library", Tier = 1, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 });
        save.Ledger.MetaNarrativeFlags.Add(CampusLandmarkRegistry.Get(CampusWelcome.RefectoryId).RestoredFlag);
        page = CampusWelcome.Build(save);
        Check("a hall that stands offers its next project", page.Goals.Values.Contains((CampusWelcome.Goal.Hall, "arcane_library"))
            && page.Story.Choices.Exists(c => c.Label.Contains("Expanded Stacks")), string.Join(" / ", page.Story.Choices.Select(c => c.Label)));
        Check("a restored Refectory is not offered", !page.Goals.Values.Contains((CampusWelcome.Goal.Landmark, CampusWelcome.RefectoryId)));

        save.Ledger.Campus.WelcomeSeen = true;
        var back = JsonSerializer.Deserialize<EternalLedger>(JsonSerializer.Serialize(save.Ledger, SaveManager.JsonOptions), SaveManager.JsonOptions);
        Check("seen is saved", back.Campus.WelcomeSeen && !CampusWelcome.Due(save));
        Check("an older save has not seen it", !JsonSerializer.Deserialize<EternalLedger>("{}", SaveManager.JsonOptions).Campus.WelcomeSeen);
    }
}
