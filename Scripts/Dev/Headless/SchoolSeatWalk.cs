#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// SchoolSeatWalk.cs
//
// Purpose:        The school seats in the real screens: a seat is sited
//                 in the city, its card and the School Seats room open,
//                 the choices are made with the room's own pickers, and
//                 a party sets out and meets a fight where the wizard
//                 has the Hall of Hours, a companion Adept has the lent
//                 card and a martial has the lent stance. Part of the
//                 campus walk (--verify-campus-projects, FA_PART=seats).
// Layer:          Debug tools
// Collaborators:  CampusProjectDrill.cs (the walk's helpers),
//                 CampusSeatPanel.cs, Collegium.cs, SchoolSeats.cs
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

public partial class SceneMomentDrill
{
    private async Task WalkSeats(CampusGridManager grounds)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        // Three seats are more than the founding districts hold, so annex one, as a player would.
        CampusMapSaveData map = save.Ledger.CampusMap;
        CampusDistrict next = map.Districts.First(d => map.CanAnnex(d.Q, d.R));
        map.UnlockDistrict(next.Q, next.R);
        grounds.LoadFromSave(map, save.Buildings);
        foreach (var (id, doctrine) in new[] { (SchoolSeats.HoursId, SchoolSeats.PhaseEcho), (SchoolSeats.CollegiumId, SchoolSeats.Practicum) })
        {
            BuildingSaveData entry = CampusBuildings.Find(save, id);
            entry.Tier = 3;
            entry.CurrentIntegrity = entry.MaxIntegrity;
            Building template = BuildingDatabase.GetTemplate(id);
            Vector2I at = save.Ledger.CampusMap.Tiles.Select(t => new Vector2I(t.Q, t.R)).First(c => grounds.CanPlaceBuilding(template, c, 0));
            grounds.PlaceBuilding(id, at, 0, save.Buildings);
            save.Cycle.Charters.Add(new CharterEntry { BuildingId = id, DoctrineId = doctrine, ActiveFromLunation = 1 });
        }
        CampusBuildings.Find(save, "grand_hall").Tier = 3;
        BuildingSaveData shed = CampusBuildings.Find(save, SchoolSeats.ManufactoryId);
        shed.Tier = 1;
        shed.CurrentIntegrity = shed.MaxIntegrity;
        Vector2I open = save.Ledger.CampusMap.Tiles.Select(t => new Vector2I(t.Q, t.R)).First(c => grounds.CanPlaceBuilding(BuildingDatabase.GetTemplate(shed.Id), c, 0));
        grounds.PlaceBuilding(shed.Id, open, 0, save.Buildings);
        save.Ledger.MetaNarrativeFlags.Add(DeclarationService.DeclaredFlag("Tinker"));
        foreach (string id in new[] { "brannoc_helm", "wren_holloway" })
        {
            Companion member = save.Companions.First(c => c.Id == id);
            member.IsRecruited = true;
            member.Posting = CompanionPosting.Field;
        }
        ExpeditionAnchors.ReconcilePostings(save.Cycle);
        Check("both seats stand", CampusBuildings.WorkingTier(save, SchoolSeats.HoursId) == 3 && Charters.IsActive(save, SchoolSeats.CollegiumId, SchoolSeats.Practicum));
        SaveManager.Save();

        StrategicView city = await City();
        await Shot("40_city");
        city.OpenTestCard(SchoolSeats.ManufactoryId);
        await Frames(5);
        await Shot("41_seat_project");
        city.OpenTestCard(SchoolSeats.HoursId);
        await Frames(5);
        await Shot("42_seat_card");
        List<OptionButton> Pickers() => GetTree().Root.FindChildren("*", nameof(OptionButton), true, false).OfType<OptionButton>()
            .Where(p => p.IsVisibleInTree() && !p.IsQueuedForDeletion()).ToList();
        async Task Pick(string item)
        {
            OptionButton picker = Pickers().First(p => Enumerable.Range(0, p.ItemCount).Any(i => p.GetItemText(i).StartsWith(item)));
            int at = Enumerable.Range(0, picker.ItemCount).First(i => picker.GetItemText(i).StartsWith(item));
            picker.Select(at);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, at);
            await Frames(5);
        }
        save = SaveManager.ActiveSave;
        await Pick("Sequence");
        string starter = StarterDeckLoader.BuildStarterCards(CardSchool.Adept)[0].BlueprintId;
        await Pick(SignatureService.Name(CardDatabase.Blueprints.Find(b => b.Id == starter)));
        CardBlueprint lent = Collegium.Offer(save)[0];
        await Pick(SignatureService.Name(lent));
        Companion martial = save.Companions.First(c => c.Id == "brannoc_helm");
        await Pick(martial.Name);
        string stance = SchoolSeats.ChoicesAt(save, Collegium.StanceIn)[1].id;
        await Pick(StanceRegistry.Get(stance).DisplayName);
        Check("the room's pickers keep every choice", SchoolSeats.Choice(save, SchoolSeats.HoursId) == SchoolSeats.Sequence
            && SchoolSeats.Choice(save, Collegium.CardOut) == starter && SchoolSeats.Choice(save, Collegium.CardIn) == lent.Id
            && SchoolSeats.Choice(save, Collegium.StanceIn) == stance, string.Join(", ", save.Cycle.SeatChoices));
        await Shot("43_seat_room");
        string trained = string.Join(",", martial.TrainedStanceIds);
        SaveManager.Save();

        ExpeditionManager field = await SetOut();
        field.OpenTestFight();
        CombatManager fight = await Arrive<CombatManager>();
        fight.WalkDeploy();
        await Frames(30);
        var (seat, loans, stances) = fight.WalkSeat("wren_holloway", "brannoc_helm");
        Check("the wizard has the Hall of Hours", seat is { Tier: 3, Doctrine: SchoolSeats.PhaseEcho, Choice: SchoolSeats.Sequence }, $"{seat?.BuildingId} {seat?.Doctrine} {seat?.Choice}");
        Check("the companion Adept has the lent card", loans.SequenceEqual(new[] { lent.Id }), string.Join(",", loans));
        Check("the martial has the lent stance", stances.Contains(stance), string.Join(",", stances));
        await Shot("44_seat_button");
        save = SaveManager.ActiveSave;
        Check("nobody has learned anything", string.Join(",", save.Companions.First(c => c.Id == "brannoc_helm").TrainedStanceIds) == trained);
        Check("the party carries the loan", save.Cycle.SeatLoans.Count == 1);
    }
}

public partial class CombatManager
{
    /// <summary>The wizard's seat, the cards lent to one member and the stances of another.</summary>
    internal (SeatState seat, List<string> loans, List<string> stances) WalkSeat(string adept, string martial)
    {
        Unit wizard = playerUnits.First(u => u.CompanionId == "wizard");
        SelectUnit(wizard);
        UnitDeckData deck = playerUnits.First(u => u.CompanionId == adept).DeckData;
        return (wizard.Seat, deck.DrawPile.Concat(deck.Hand).Where(c => c.OnLoan).Select(c => c.BlueprintId).ToList(),
            playerUnits.First(u => u.CompanionId == martial).AvailableStances.Select(s => s.Id).ToList());
    }
}
#endif
