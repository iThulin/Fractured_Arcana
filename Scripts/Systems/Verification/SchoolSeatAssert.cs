using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

// ============================================================
// SchoolSeatAssert.cs
//
// Purpose:        Assertions for the school seats at home: the saved
//                 choices and loans round-trip, every seat is raised by
//                 its own gates, what a wizard brings to a fight
//                 follows the tier, the doctrine and the ground, and
//                 what the Collegium lends never touches the deck the
//                 guild owns.
//
//                 Everything runs on a guild made here. What the seats
//                 do in a fight is the playtest suite "seats".
// Layer:          Verification
// Collaborators:  SchoolSeats.cs, SchoolSeatGates.cs, Collegium.cs,
//                 CampusProjects.cs, Charters.cs, SaveFileAssert.cs
//                 (--verify-saves)
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

public static class SchoolSeatAssert
{
    private static StringBuilder _sb;
    private static bool _ok;

    public static bool AssertAll()
    {
        _sb = new StringBuilder("=== SCHOOL SEAT ASSERTIONS ===\n");
        _ok = true;
        AssertRoundTrip();
        AssertGates();
        if (SaveManager.ActiveSave == null)
        {
            AssertRaising();   // building saves the game, so never while a guild is open
        }
        AssertStates();
        AssertChoices();
        AssertCollegium();
        _sb.AppendLine(_ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(_sb.ToString());
        if (!_ok)
        {
            GD.PushError("[SchoolSeatAssert] FAILED. See Output panel.");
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

    private static GuildSaveData Guild(string school)
    {
        var save = new GuildSaveData { Ledger = new EternalLedger(), Cycle = new CycleState { CycleNumber = 3, SelectedSchool = school } };
        save.Cycle.Calendar = new CalendarState { CurrentLunation = 4 };
        save.Ledger.CampusMap = CampusMapSaveData.GenerateDefault();
        return save;
    }

    private static BuildingSaveData Stand(GuildSaveData save, string id, int tier)
    {
        var b = new BuildingSaveData { Id = id, Name = id, Tier = tier, IsPlaced = true, MaxIntegrity = 20, CurrentIntegrity = 20 };
        save.Buildings.Add(b);
        return b;
    }

    private static void Choose(GuildSaveData save, string id, string doctrine)
    {
        save.Cycle.Charters.RemoveAll(c => c.BuildingId == id);
        save.Cycle.Charters.Add(new CharterEntry { BuildingId = id, DoctrineId = doctrine, ActiveFromLunation = 1 });
    }

    private static void GiveFacets(GuildSaveData save, string school, int count)
    {
        foreach (string source in Facets.FragmentSources.Take(count))
        {
            save.Ledger.MetaNarrativeFlags.Remove(Facets.Flag(school, source));
            save.Ledger.MetaNarrativeFlags.Add(Facets.Flag(school, source));
        }
    }

    private static List<Building> Seats() => BuildingDatabase.LoadAll().Where(b => b.IsSchoolSeat).ToList();

    private static void AssertRoundTrip()
    {
        var cycle = new CycleState();
        cycle.SeatChoices[SchoolSeats.ManufactoryId] = SchoolSeats.Calibration;
        cycle.SeatLoans["p1"] = "a|b|c|d|e";
        var back = RoundTrip(cycle);
        Check("choices and loans are saved", back.SeatChoices[SchoolSeats.ManufactoryId] == SchoolSeats.Calibration && back.SeatLoans["p1"] == "a|b|c|d|e");
        var old = JsonSerializer.Deserialize<CycleState>("{\"gold\":50}", SaveManager.JsonOptions);
        Check("an older save reads safely", old.SeatChoices.Count == 0 && old.SeatLoans.Count == 0);
    }

    private static void AssertGates()
    {
        foreach (string school in Seats().Select(s => s.SchoolAffinity).Where(s => s != SchoolSeatGates.Druid && s != SchoolSeatGates.Adept))
        {
            var save = Guild(school);
            GiveFacets(save, school, 2);
            Check($"{school}: 2 facets are not 3", SchoolSeatGates.Missing(save, school, 2) != null);
            GiveFacets(save, school, 3);
            Check($"{school}: 3 open tier 2 alone", SchoolSeatGates.Missing(save, school, 2) == null && SchoolSeatGates.Missing(save, school, 3) != null);
            GiveFacets(save, school, 5);
            Check($"{school}: 5 open tier 3", SchoolSeatGates.Missing(save, school, 3) == null);
        }
        var adept = Guild("Adept");
        GiveFacets(adept, "Tinker", 5);
        Check("the Adept counts any school", SchoolSeatGates.Missing(adept, "Adept", 2) == null);
        GiveFacets(adept, "Arcanist", 5);
        Check("two schools are not three", SchoolSeatGates.Missing(adept, "Adept", 3) != null);
        GiveFacets(adept, "Enchanter", 1);
        Check("three schools are enough", SchoolSeatGates.Missing(adept, "Adept", 3) == null);
        var druid = Guild("Druid");
        Check("the Druid needs the Infirmary, then the facet", SchoolSeatGates.Missing(druid, "Druid", 2) != null && SchoolSeatGates.Missing(druid, "Druid", 3) != null);
        druid.Ledger.MetaNarrativeFlags.Add(CampusLandmarkRegistry.Get(CampusLandmarkServices.Infirmary).RestoredFlag);
        druid.Ledger.MetaNarrativeFlags.Add(Facets.Flag("Druid", Facets.Seat));
        Check("and with both is open", SchoolSeatGates.Missing(druid, "Druid", 2) == null && SchoolSeatGates.Missing(druid, "Druid", 3) == null);
    }

    /// <summary>From bare ground to tier 3, through the same steps the player takes.</summary>
    private static void AssertRaising()
    {
        Check($"there are eight seats ({Seats().Count})", Seats().Count == 8);
        foreach (var seat in Seats())
        {
            string id = seat.Id, school = seat.SchoolAffinity;
            var save = Guild("Adept");
            save.Gold = 5000;
            save.BuildMaterials = 5000;
            Stand(save, id, 0);
            if (school != "Adept")
            {
                Check($"{id}: locked without the discipline", CampusConstruction.CannotBuildReason(save, id)?.Contains("Unlock") == true);
                save.Ledger.MetaNarrativeFlags.Add(DeclarationService.DeclaredFlag(school));
            }
            Check($"{id}: tier 1 is bought", CampusConstruction.TryBuildOrUpgrade(save, id) && CampusBuildings.BuiltTier(save, id) == 1);
            for (int tier = 2; tier <= 3; tier++)
            {
                var def = CampusProjects.Get($"{id}_{tier}");
                CampusProjects.TryContribute(save, def.Id, seat.Tiers[tier - 1].GoldCost, seat.Tiers[tier - 1].EffectiveMaterialsCost);
                Check($"{def.Id}: paid is not enough", !CampusConstruction.TryBuildOrUpgrade(save, id)
                      && CampusConstruction.CannotBuildReason(save, id)?.StartsWith("You still need") == true);
                foreach (var route in def.Routes.Take(1))
                {
                    CampusProjects.SettleRoute(save, def.Id, route.Id, "test");
                    Check($"{def.Id}: its deed is not enough", !CampusConstruction.TryBuildOrUpgrade(save, id));
                }
                foreach (string other in new[] { "Tinker", "Enchanter", "Arcanist" })
                {
                    GiveFacets(save, other, 5);
                }
                GiveFacets(save, school, 5);
                save.Ledger.MetaNarrativeFlags.Add(CampusLandmarkRegistry.Get(CampusLandmarkServices.Infirmary).RestoredFlag);
                Check($"{def.Id}: gate and payment are", CampusConstruction.TryBuildOrUpgrade(save, id) && CampusBuildings.BuiltTier(save, id) == tier);
                save.Ledger.MetaNarrativeFlags.RemoveAll(f => f.StartsWith("facet_") || f == CampusLandmarkRegistry.Get(CampusLandmarkServices.Infirmary).RestoredFlag);
            }
            save.Cycle.SelectedSchool = school;   // its own seat needs no place in the Grand Hall
            Check($"{id}: it offers two doctrines", seat.Tiers[2].Doctrines.Count == 2);
            foreach (var d in seat.Tiers[2].Doctrines)
            {
                Check($"{id}: {d.Id} can be chosen", Charters.CannotCharterReason(save, id, d.Id) == null);
            }
        }
    }

    /// <summary>What a wizard brings into a fight.</summary>
    private static void AssertStates()
    {
        foreach (var seat in Seats())
        {
            if (!System.Enum.TryParse(seat.SchoolAffinity, out CardSchool school) || SchoolSeats.SeatOf(school) == "")
            {
                continue;   // the Crucible and the Collegium work before the fight
            }
            string doctrine = seat.Tiers[2].Doctrines[0].Id;
            var save = Guild(seat.SchoolAffinity);
            Check($"{seat.Id}: nothing unbuilt", SchoolSeats.StateFor(save, school, "wizard") == null);
            var hall = Stand(save, seat.Id, 3);
            Choose(save, seat.Id, doctrine);
            Check($"{seat.Id}: a companion has it too", SchoolSeats.StateFor(save, school, "somebody") is { Tier: 3 } mate && mate.Doctrine == doctrine);
            Check($"{seat.Id}: another school does not", SchoolSeats.StateFor(save, CardSchool.Elementalist, "wizard") == null);
            hall.BlightLevel = 2;
            Check($"{seat.Id}: blight takes the doctrine and leaves the tier", SchoolSeats.StateFor(save, school, "wizard") is { Tier: 3, Doctrine: "" });
            Check($"{seat.Id}: its card says so", BlightedForms.Describe(seat.Id) != null);
            hall.BlightLevel = 0;
            hall.CurrentIntegrity = 0;
            Check($"{seat.Id}: a hall that does not work gives nothing", hall.IsFunctional || SchoolSeats.StateFor(save, school, "wizard") == null);
            hall.CurrentIntegrity = 20;
            hall.Tier = 2;
            Check($"{seat.Id}: tier 2 has no doctrine", SchoolSeats.StateFor(save, school, "wizard") is { Tier: 2, Doctrine: "" });
        }
    }

    private static void AssertChoices()
    {
        var save = Guild("Arcanist");
        Stand(save, SchoolSeats.ManufactoryId, 1);
        Check("the first choice is the start", SchoolSeats.StateFor(save, CardSchool.Tinker, "wizard").Choice == SchoolSeats.Casing);
        SchoolSeats.SetChoice(save, SchoolSeats.ManufactoryId, "nonsense");
        Check("nonsense is refused", save.Cycle.SeatChoices.Count == 0);
        SchoolSeats.SetChoice(save, SchoolSeats.ManufactoryId, SchoolSeats.Calibration);
        Check("a choice holds", SchoolSeats.StateFor(save, CardSchool.Tinker, "wizard").Choice == SchoolSeats.Calibration);

        Stand(save, SchoolSeats.TheoremId, 1);
        StarterDeckLoader.SeedStarterDeck(save, CardSchool.Arcanist);
        var cards = SchoolSeats.ChoicesAt(save, SchoolSeats.TheoremId);
        SchoolSeats.SetChoice(save, SchoolSeats.TheoremId, cards[^1].id);
        Check("the marked card is one of the deck's", cards.Count > 1 && SchoolSeats.StateFor(save, CardSchool.Arcanist, "wizard").Choice == cards[^1].id);
        Check("a companion does not use the wizard's", SchoolSeats.StateFor(save, CardSchool.Arcanist, "somebody").Choice == "");
        save.PlayerDeck.Cards.RemoveAll(c => c.BlueprintId == cards[^1].id);
        Check("a card that has left the deck is not marked", SchoolSeats.Choice(save, SchoolSeats.TheoremId) == cards[0].id);
    }

    private static void AssertCollegium()
    {
        var save = Guild("Adept");
        StarterDeckLoader.SeedStarterDeck(save, CardSchool.Adept);
        StarterDeckLoader.SeedUnlockedPool(save);
        Check("no seat, no offer", Collegium.Offer(save).Count == 0);
        var hall = Stand(save, SchoolSeats.CollegiumId, 1);
        var starters = StarterDeckLoader.BuildStarterCards(CardSchool.Adept).Select(c => c.BlueprintId).ToList();
        var two = Collegium.Offer(save);
        Check("tier 1 offers two Commons", two.Count == 2 && two.All(b => b.Rarity == CardRarity.Common && b.School == CardSchool.Adept && !starters.Contains(b.Id)));
        Check("the offer waits for you", Collegium.Offer(save).SequenceEqual(two));
        hall.Tier = 2;
        var three = Collegium.Offer(save);
        Check("tier 2 adds an Uncommon", three.Count == 3 && three.Count(b => b.Rarity == CardRarity.Uncommon) == 1);
        var seen = new HashSet<string>();
        for (int i = 0; i < 6; i++)
        {
            save.TotalRuns++;
            seen.UnionWith(Collegium.Offer(save).Select(b => b.Id));
        }
        Check($"it changes after an expedition ({seen.Count} seen)", seen.Count > 3);
        hall.Tier = 3;
        save.Ledger.SchoolMastery["Tinker"] = new SchoolMasteryTrack { Points = SchoolMasteryService.DeclarableThreshold };
        Choose(save, SchoolSeats.CollegiumId, SchoolSeats.VisitingFaculty);
        var four = Collegium.Offer(save);
        Check("Visiting Faculty adds a Common of an open school", four.Count == 4 && four[3] is { Rarity: CardRarity.Common, School: CardSchool.Tinker });

        // The loan.
        string own = JsonSerializer.Serialize(save.PlayerDeck, SaveManager.JsonOptions);
        Collegium.Pack(save, ExpeditionAnchors.PrimaryFieldPartyId);
        Check("nothing chosen, nothing lent", save.Cycle.SeatLoans.Count == 0);
        SchoolSeats.SetChoice(save, Collegium.CardOut, starters[0]);
        SchoolSeats.SetChoice(save, Collegium.CardIn, four[2].Id);
        Collegium.Pack(save, ExpeditionAnchors.PrimaryFieldPartyId);
        bool out_ = PlayerSession.IsOnExpedition;
        string party = PlayerSession.ExpeditionFieldPartyId;
        try
        {
            PlayerSession.IsOnExpedition = true;
            PlayerSession.ExpeditionFieldPartyId = ExpeditionAnchors.PrimaryFieldPartyId;
            var deck = StarterDeckLoader.BuildStarterCards(CardSchool.Adept);
            Collegium.Lend(save, CardSchool.Adept, deck);
            Check("one starter makes way for the lent card", deck.Count == starters.Count
                  && deck.Count(c => c.OnLoan) == 1 && deck.Find(c => c.OnLoan).BlueprintId == four[2].Id
                  && deck.Count(c => c.BlueprintId == starters[0]) == starters.Count(id => id == starters[0]) - 1);
            var other = StarterDeckLoader.BuildStarterCards(CardSchool.Tinker);
            Collegium.Lend(save, CardSchool.Tinker, other);
            Check("another school's deck is left alone", other.TrueForAll(c => !c.OnLoan));
            Check("the owned deck has not changed", JsonSerializer.Serialize(save.PlayerDeck, SaveManager.JsonOptions) == own);

            // The Practicum.
            var stances = StanceRegistry.All.Values.Where(s => s.FitsClass(MartialClass.Fighter) && !s.IsSignature).Select(s => s.Id).ToList();
            var fighter = new Companion { Id = "ash", Name = "Ash", UnitClass = "Fighter", IsRecruited = true, TrainedStanceIds = stances.Take(2).ToList() };
            save.Companions.Add(fighter);
            Check("without the doctrine there is no stance to set aside", SchoolSeats.ChoicesAt(save, Collegium.StanceOut).Count == 1);
            Choose(save, SchoolSeats.CollegiumId, SchoolSeats.Practicum);
            SchoolSeats.SetChoice(save, Collegium.StanceOut, $"ash|{stances[1]}");
            var legal = SchoolSeats.ChoicesAt(save, Collegium.StanceIn).Skip(1).Select(o => o.id).ToList();
            Check("only stances of the class that are not known", legal.Count > 0 && legal.TrueForAll(id => stances.Contains(id) && !fighter.TrainedStanceIds.Contains(id)));
            SchoolSeats.SetChoice(save, Collegium.StanceIn, legal[0]);
            Collegium.Pack(save, ExpeditionAnchors.PrimaryFieldPartyId);
            Check("the stance is swapped", Collegium.Stances(save, fighter).SequenceEqual(new[] { stances[0], legal[0] }));
            Check("and the companion still knows the old one", fighter.TrainedStanceIds.SequenceEqual(stances.Take(2)));
            PlayerSession.IsOnExpedition = false;
            Check("at home nothing is lent", Collegium.Stances(save, fighter).SequenceEqual(stances.Take(2)));
        }
        finally
        {
            PlayerSession.IsOnExpedition = out_;
            PlayerSession.ExpeditionFieldPartyId = party;
        }
    }
}
