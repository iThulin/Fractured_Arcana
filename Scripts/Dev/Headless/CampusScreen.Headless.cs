#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusScreen.Headless.cs
//
// Purpose:        Play one campus visit and resolve available choices.
// Layer:          Debug tools
// Collaborators:  CampusConstruction, CampusGridManager, QuestTracker
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class CampusScreen
{
    internal void PrepareTestVisit(GuildSaveData save, ExpeditionOptions options)
    {
        RefreshAll();
        var grid = new CampusGridManager
        {
            HexTileScene3D = GD.Load<PackedScene>("res://Scenes/Combat/HexTile.tscn"),
            UseBlendedTerrainMesh = false, ShowNameLabels = false, Visible = false
        };
        AddChild(grid);
        grid.LoadFromSave(save.Ledger.CampusMap, save.Buildings);
        grid.LoadLandmarks(save.HasFlag);
        if (options.Quests != "off")
            ChooseMission(save, grid);
        if (options.Campus != "off")
            Invest(save, grid, options);
        grid.QueueFree();
    }

    private void ChooseMission(GuildSaveData save, CampusGridManager grid)
    {
        foreach (CompanionArcStatus mission in CompanionArcTracker.AvailableMissions(save)
            .OrderByDescending(m => m.CompanionId == HeadlessCombat.Ally.Id)
            .ThenBy(m => m.CompanionId, StringComparer.Ordinal))
        {
            if (!save.Companions.Any(c => c.Id == mission.CompanionId && c.IsRecruited && !c.IsPermadead))
                continue;
            string id = CompanionArcTracker.GetStageEncounterId(mission.CompanionId, save, isExpedition: false);
            if (!string.IsNullOrEmpty(id) && TryTestMission(NarrativeEncounterLoader.FindMissionById(id)))
                return;
        }
        foreach (CampusLandmarkData place in CampusLandmarkRegistry.All)
        {
            if (place.ChronicleHall || grid.GetLandmarkIdAt(new Vector2I(place.Q, place.R)) != place.Id)
                continue;
            if (TryTestMission(place.GetEncounter(save.HasFlag)))
                return;
        }
        HeadlessCombat.Decision("skip_mission", "campus", "No eligible mission.");
    }

    private bool TryTestMission(NarrativeEncounterData encounter)
    {
        if (encounter == null || !string.IsNullOrEmpty(encounter.ArchmageId) ||
            SaveManager.ActiveSave.CompletedEvents.Contains(encounter.Id))
            return false;
        ShowCampusNarrative(encounter);
        if (!_campusNarrativePanel.ChooseTestAnswer(atHome: true))
        {
            _campusNarrativePanel.Hide();
            return false;
        }
        return true;
    }

    private void Invest(GuildSaveData save, CampusGridManager grid, ExpeditionOptions options)
    {
        string[] priorities = options.Campus == "training"
            ? new[] { "training_grounds", "enchanters_workshop", "scriptorum", "arcane_library" }
            : new[] { "arcane_library", "scriptorum", "scribes_tower", "scrying_chambers" };
        foreach (string id in priorities)
        {
            BuildingSaveData entry = save.Buildings.Find(b => b.Id == id);
            if (entry == null || CampusConstruction.CannotBuildReason(save, id) != null)
                continue;
            Building template = BuildingDatabase.GetTemplate(id);
            int tier = entry.Tier + 1;
            BuildingTier price = template.Tiers.Find(t => t.Tier == tier);
            // A project tier was paid for in deposits, so finishing it costs nothing.
            bool prepaid = CampusProjects.Get(price.ProjectId) != null;
            int goldCost = prepaid ? 0 : price.GoldCost;
            int materialsCost = prepaid ? 0 : price.EffectiveMaterialsCost;
            if (save.Gold - goldCost < options.ReserveGold)
                continue;
            Vector2I? anchor = null;
            if (!entry.IsPlaced)
            {
                foreach (CampusTileSaveData tile in save.Ledger.CampusMap.Tiles.OrderBy(t => t.Corruption)
                    .ThenBy(t => t.Q).ThenBy(t => t.R))
                {
                    var coord = new Vector2I(tile.Q, tile.R);
                    if (!grid.CanPlaceBuilding(template, coord, 0))
                        continue;
                    anchor = coord;
                    break;
                }
                if (!anchor.HasValue)
                    continue;
            }
            int gold = save.Gold;
            int materials = save.BuildMaterials;
            if (!CampusConstruction.TryBuildOrUpgrade(save, id) ||
                anchor.HasValue && !grid.PlaceBuilding(id, anchor.Value, 0, save.Buildings) ||
                !entry.IsFunctional || entry.Tier != tier || gold - save.Gold != goldCost ||
                materials - save.BuildMaterials != materialsCost)
                throw new InvalidOperationException($"Invalid construction or payment for {id} tier {tier}.");
            RefreshAll();
            HeadlessCombat.Decision("invest", id, $"Tier {tier} at ({entry.Q}, {entry.R})",
                save.Gold - gold, save.BuildMaterials - materials);
            return;
        }
        HeadlessCombat.Decision("skip_invest", options.Campus, "No eligible tier fits the budget and campus.");
    }
}

public sealed partial class CityServicesHost
{
    internal static void VisitKnownCity(CycleState cycle, FieldParty party, ExpeditionOptions options)
    {
        // Match WorldAtlas3D.HandlePick. A staging tile outside a seat opens
        // deployment, so a non-seat city needs a different discovered tile.
        WorldData world = cycle.World;
        bool Accessible(WorldSettlement s) => s.Tiles.Any(t =>
        {
            WorldTile tile = world.GetTile(t.x, t.y);
            return tile.Discovery != TileDiscovery.Unseen && (s.IsSeat || !tile.IsStagingPoint);
        });
        bool HasPayment(WorldSettlement s) => options.Quests != "off" && cycle.CityContractBoards.Any(b =>
            b.CityId == CityExploreService.CityId(s) && b.Offers.Any(c => c.Completed));
        WorldSettlement city = world.Settlements.Where(s => s.Tier == SettlementTier.City && !s.IsGuildHome && Accessible(s))
            .OrderByDescending(HasPayment)
            .ThenBy(s => world.HexDistance(party.X, party.Y, s.CenterX, s.CenterY))
            .ThenBy(CityExploreService.CityId, StringComparer.Ordinal).FirstOrDefault();
        if (city == null)
        {
            HeadlessCombat.Decision("skip_city", "atlas", "No discovered city with services.");
            return;
        }
        ChronicleScheduler.RaiseSettlementEnter(false, city.KingdomId, city.Name);
        CityExploreState districts = CityExploreService.GetOrGenerate(cycle, city, WorldAtlas3D.DistrictDeltas(city));
        UseTestServices(city, options, districts);
    }

    internal void VisitTestCity(ExpeditionOptions options)
    {
        if (_city is { Tier: SettlementTier.City, IsGuildHome: false } &&
            (options.Quests != "off" || HeadlessCombat.Recruiting))
            UseTestServices(_city, options, null);
        Close();
    }

    private static void UseTestServices(WorldSettlement city, ExpeditionOptions options, CityExploreState districts)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        CycleState cycle = save.Cycle;
        HeadlessCombat.VisitedCity = true;
        HeadlessCombat.Decision("visit", CityExploreService.CityId(city), city.Name);
        if (options.Quests != "off")
        {
            CityContractBoardState board = CityContractService.GetOrRefresh(cycle, city);
            int unseen = districts?.Districts.Count(d => !d.Revealed) ?? 0;
            CityContract offer = board.Offers.Where(c => !c.Accepted)
                .OrderByDescending(c => c.Kind == "scout" && c.Target <= unseen)
                .ThenByDescending(c => options.Quests == "reward" ? c.GoldReward : -c.Target)
                .ThenByDescending(c => c.GoldReward).FirstOrDefault();
            if (offer != null)
            {
                offer.Accepted = true;
                HeadlessCombat.Decision("accept", offer.Id, $"{board.CityId} {offer.Kind} x{offer.Target}");
            }
            if (districts != null)
            {
                // Atlas first clicks reveal one new district each. The same
                // kingdom hook advances all matching accepted contracts.
                foreach (CityDistrictEntry entry in districts.Districts.Where(d => !d.Revealed))
                {
                    if (!board.Offers.Any(c => c.Accepted && !c.Completed && c.Kind == "scout"))
                        break;
                    entry.Revealed = true;
                    CityContractService.NoteScout(cycle, city.KingdomId);
                    HeadlessCombat.Decision("scout", board.CityId, $"({entry.Dq}, {entry.Dr})");
                }
            }
            foreach (CityContract done in board.Offers.Where(c => c.Completed).ToList())
            {
                int before = save.Gold;
                CityContractService.TurnIn(cycle, board, done);
                if (board.Offers.Contains(done) || save.Gold - before != done.GoldReward)
                    throw new InvalidOperationException($"Contract settlement failed for {done.Id}.");
                HeadlessCombat.Decision("turn_in", done.Id, board.CityId, save.Gold - before);
            }
            SaveManager.Save();
        }
        if (HeadlessCombat.Recruiting)
            HeadlessCombat.Hire(save, city);
    }
}

public partial class NarrativeEncounterPanel
{
    // Read only buttons that passed the panel's flag, item, companion,
    // school and price gates. The button still owns the actual choice.
    internal bool ChooseTestAnswer(bool atHome)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        ExpeditionOptions options = HeadlessCombat.Case.Expedition;
        bool rescue = _encounter.Id.StartsWith("rescue_", StringComparison.Ordinal);
        if (!atHome && !rescue)
        {
            if (options.Quests == "off")
            {
                ContinueTest();
                return true;
            }
            HeadlessCombat.VisitedStory = true;
        }
        Button best = null;
        EncounterChoice answer = null;
        int highest = int.MinValue;
        foreach (Button button in _choiceContainer.GetChildren().OfType<Button>())
        {
            if (button.Disabled || button.IsQueuedForDeletion() || atHome && !button.HasMeta("playtest_choice"))
                continue;
            EncounterChoice choice = button.HasMeta("playtest_choice")
                ? _encounter.Choices[button.GetMeta("playtest_choice").AsInt32()] : _fallbackChoice;
            if (!string.IsNullOrEmpty(choice.LaunchGuardian) || !string.IsNullOrEmpty(choice.ResolutionKind) ||
                atHome && choice.GoldDelta < 0 && save.Gold + choice.GoldDelta < options.ReserveGold ||
                !string.IsNullOrEmpty(choice.CompanionUnlock) && !HeadlessCombat.Recruiting)
                continue;
            int score = ChoiceScore(choice, save, options.Quests);
            if (score <= highest)
                continue;
            highest = score;
            best = button;
            answer = choice;
        }
        if (best == null)
            return false;
        string recruit = answer.CompanionUnlock;
        bool already = save.Companions.Any(c => c.Id == recruit && c.IsRecruited);
        int before = save.Gold;
        best.EmitSignal(Button.SignalName.Pressed);
        if (_continueButton.Visible && Visible)
            OnContinuePressed();
        if (Visible)
            throw new InvalidOperationException($"Unresolved choice in {_encounter.Id}.");
        HeadlessCombat.Decision(atHome ? "mission" : "road", _encounter.Id, answer.Label, save.Gold - before);
        if (!already)
            HeadlessCombat.NoteRecruit(recruit, _encounter.Id);
        return true;
    }

    private static int ChoiceScore(EncounterChoice choice, GuildSaveData save, string policy)
    {
        if (!string.IsNullOrEmpty(choice.CompanionUnlock))
            return 100000;
        int progress = choice.SetFlags.Concat(choice.SetMetaFlags).Distinct().Count(f => !save.HasFlag(f));
        if (!string.IsNullOrEmpty(choice.LoreId) && !save.UnlockedLoreEntries.Contains(choice.LoreId))
            progress++;
        int reward = choice.GoldDelta + 2 * choice.HPDelta + 3 * choice.StepDelta + choice.ReputationAmount;
        if (!string.IsNullOrEmpty(choice.ItemReward) || !string.IsNullOrEmpty(choice.CardReward) ||
            !string.IsNullOrEmpty(choice.SpellReward))
            reward += 50;
        return policy == "reward" ? reward * 100 + progress : progress * 100 + reward;
    }
}
#endif
