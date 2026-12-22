#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// HeadlessCampaign.cs
//
// Purpose:        Keep one test guild across field deployments and returns.
// Layer:          Debug tools
// Collaborators:  StrategicView, ExpeditionManager, CardRewardScreen
// See:            docs/headless_combat_v1.md
// ============================================================

internal sealed class ExpeditionOptions
{
    public int Trips { get; set; } = 1;
    public int MaxSteps { get; set; } = 20;
    public int Fights { get; set; } = 1;
    public int Sites { get; set; } = 1;
    public string Travel { get; set; } = "nearest";
    public string Draft { get; set; } = "first";
    public string ReturnPolicy { get; set; } = "safe";
    public string Recovery { get; set; } = "wounded";
    public bool WaitForRecovery { get; set; } = true;
    public int WaitDays { get; set; }
    public string Equipment { get; set; } = "off";
    public string Recruitment { get; set; } = "off";
    public int MaxRecruits { get; set; } = 2;
    public string PartyPolicy { get; set; } = "fixed";
    public string Campus { get; set; } = "off";
    public int ReserveGold { get; set; }
    public string Quests { get; set; } = "off";
}

internal static partial class HeadlessCombat
{
    private static readonly List<object> _trips = new();
    private static readonly List<object> _events = new();
    private static readonly List<object> _battles = new();
    private static int _trip;
    private static int _fightsBefore;
    private static int _signalled;
    private static bool _limited;
    private static bool _heroDown;
    internal static bool OnCampaign => Case?.Expedition != null;
    internal static int FieldShuffle => Case.Shuffle + _battles.Count;
    internal static ulong RewardSeed => ((ulong)(uint)Case.Shuffle << 32) | (uint)_signalled;
    internal static int FieldSteps { get; private set; }
    internal static int FieldSites { get; private set; }
    internal static int FieldFights => _battles.Count - _fightsBefore;
    internal static bool HeroDown => _heroDown;
    internal static Companion Ally { get; private set; }

    internal static void FieldFightEnded(bool won)
    {
        Result = EncounterRouter.Instance.LastOutcome;
        Completions++;
        _signalled++;
    }

    internal static void RecordBattle(object battle, CombatOutcome result)
    {
        _battles.Add(new { trip = _trip, battle });
        _limited = result == null;
    }

    internal static void RecordFieldEvent(string type, string detail, string coord = "",
        int gold = 0, int splinters = 0, int rations = 0, int hp = 0, int remaining = 0)
    {
        if (type == "step")
            FieldSteps++;
        if (type is "stash" or "rest_site" or "outpost" or "shrine")
            FieldSites++;
        _events.Add(new
        {
            trip = _trip, day = SaveManager.ActiveSave.Cycle.Calendar.AbsoluteDay,
            type, detail, coord, gold, splinters, rations, hp, remaining,
            wizardHp = PlayerSession.WizardExpeditionHP, companionHp = Ally.ExpeditionHP
        });
    }

    private static object GuildSnapshot(GuildSaveData save) => new
    {
        day = save.Cycle.Calendar.AbsoluteDay, moon = save.Cycle.Calendar.CurrentLunation,
        gold = save.Gold, splinters = save.ArcaneSplinters, materials = save.BuildMaterials,
        supplies = save.Supplies, anchors = TimelineAnchors.Left(save),
        items = save.Armory.OwnedItems.Count, cards = save.PlayerDeck.Cards.Count,
        deck = save.PlayerDeck.ActiveDeckInstanceIds.Count, injury = Ally.InjuredLunationsRemaining,
        dead = Ally.IsPermadead, loyalty = Ally.Loyalty, companion = Ally.Id,
        roster = save.Companions.Where(c => c.IsRecruited).Select(c => c.Id).ToArray(),
        fallen = save.Companions.Count(c => c.IsPermadead),
        buildings = save.Buildings.Where(b => b.IsFunctional).ToDictionary(b => b.Id, b => b.Tier),
        loadouts = new[] { "wizard", Ally.Id }.ToDictionary(id => id, id => Loadout(save.Armory, id))
    };

    internal static async void PlayCampaign(Node host)
    {
        SceneTree tree = host.GetTree();
        try
        {
            ExpeditionOptions options = Case.Expedition;
            GuildSaveData save = SaveManager.ActiveSave;
            CycleState cycle = save.Cycle;
            PlayerSession.SelectedSchool = Enum.Parse<CardSchool>(Case.School);
            cycle.WorldSeed = Case.Seed;
            PrologueDirector.ForceComplete(save);
            CycleInitializer.EnsureSaveSeeded();
            CycleInitializer.EnsureCycleWorld();
            cycle.EnemyDifficultyMult = Case.Difficulty;
            Ally = save.Companions.Single(c => c.Id == Case.Companion);
            if (!Ally.IsRecruited)
                CompanionRoster.GrantFromEncounter(Case.Companion);
            ExpeditionAnchors.EnsureCastleSited(cycle);
            ExpeditionAnchors.EnsureFieldPartySited(cycle);
            FieldParty party = ExpeditionAnchors.EnsurePrimaryParty(cycle);
            Ally.Posting = CompanionPosting.Field;
            Ally.FieldPartyId = party.Id;
            ExpeditionAnchors.ReconcilePostings(cycle);
            if (!party.MemberCompanionIds.SequenceEqual(new[] { Case.Companion }) || Interval.Walking(cycle))
                throw new InvalidOperationException("Expected the selected field party after founding.");

            var strategy = new StrategicView { ProcessMode = Node.ProcessModeEnum.Disabled };
            host.AddChild(strategy);
            Engine.TimeScale = 7;
            CampusScreen campus = StartGuildDecisions(host, save, options);
            object initial = GuildSnapshot(save);
            string stop = null;
            for (_trip = 1; _trip <= options.Trips && stop == null; _trip++)
            {
                FieldSteps = FieldSites = 0;
                _fightsBefore = _battles.Count;
                _heroDown = false;
                Result = null;
                Completions = 0;
                RunResultData.Clear();
                int day = cycle.Calendar.AbsoluteDay;
                int runs = save.TotalRuns;
                int cards = save.PlayerDeck.Cards.Count;
                int items = save.Armory.OwnedItems.Count;
                int deck = save.PlayerDeck.ActiveDeckInstanceIds.Count;
                PrepareDeparture(campus, save, party, options);
                object departure = GuildSnapshot(save);
                strategy.DeployTestParty(cycle, party);
                ExpeditionManager field = null;
                int idle = 0;
                while (true)
                {
                    await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    // A defeat can spend the last Anchor inside the completion
                    // signal. Let the fight driver finish recording that turn.
                    if (cycle.TimelineLost && _battles.Count < _signalled)
                        continue;
                    if (_limited || cycle.TimelineLost)
                    {
                        stop = _limited ? "RoundLimit" : "TimelineLost";
                        break;
                    }
                    if (SceneTransition.IsTransitioning || tree.CurrentScene == null)
                        continue;
                    if (tree.CurrentScene is CardRewardScreen draft)
                    {
                        draft.ChooseTestCard(options.Draft);
                        continue;
                    }
                    if (tree.CurrentScene is not ExpeditionManager current)
                        continue;
                    field = current;
                    if (field.ExpeditionComplete)
                        break;
                    if (Result != null)
                    {
                        if (FieldFights == 0)
                            throw new InvalidOperationException("Missing field battle report.");
                        Result = null;
                        Completions = 0;
                    }
                    if (field.TakeTestOrder(options))
                        idle = 0;
                    else if (++idle > 900)
                        throw new TimeoutException("The field party stopped responding.");
                }
                if (stop != null)
                {
                    RecordFieldEvent("interrupted", stop);
                    break;
                }
                if (!RunResultData.HasResults || save.TotalRuns != runs + 1)
                    throw new InvalidOperationException("Expected one bank or loss per outing.");

                bool extracted = RunResultData.ReachedObjective;
                bool emergency = cycle.PendingStraggleLunations > 0;
                int injury = Ally.InjuredLunationsRemaining;
                object returned = GuildSnapshot(save);
                if (options.Draft == "slot")
                {
                    foreach (OwnedCard card in save.PlayerDeck.Cards.Skip(cards))
                    {
                        if (save.PlayerDeck.ActiveDeckInstanceIds.Count >= PlayerDeckSave.MaxDeckSize)
                            break;
                        if (!save.PlayerDeck.ActiveDeckInstanceIds.Contains(card.InstanceId) &&
                            PlayerDeckService.SlotCard(save, card.InstanceId))
                            RecordFieldEvent("deck_slot", card.BlueprintId);
                    }
                }
                stop = strategy.WaitForTestParty(cycle, party, options);
                TrackQuests(save);
                if (_trip < options.Trips && (stop is "Injured" or "CompanionLost") &&
                    ChooseReplacement(cycle, party, options) != null)
                    stop = null;
                _trips.Add(new
                {
                    trip = _trip, startDay = day, endDay = cycle.Calendar.AbsoluteDay,
                    steps = FieldSteps, sites = FieldSites, fights = FieldFights,
                    targetMet = FieldSites >= options.Sites && FieldFights >= options.Fights,
                    wins = field.EncountersWon, extracted, emergency, injury,
                    recovered = injury > 0 && !Ally.IsInjured, dead = Ally.IsPermadead,
                    carriedGold = field.GoldEarned, gold = extracted ? field.GoldEarned : 0,
                    splinters = extracted ? field.SplinterEarned : 0,
                    materials = extracted ? field.MaterialEarned : 0, supplies = extracted ? field.SuppliesEarned : 0,
                    cards = save.PlayerDeck.Cards.Count - cards, items = save.Armory.OwnedItems.Count - items,
                    deckGrowth = save.PlayerDeck.ActiveDeckInstanceIds.Count - deck,
                    companion = Ally.Id, departure, returned, ready = GuildSnapshot(save)
                });
                SaveManager.Save();
                if (_trip == options.Trips && stop == "Injured")
                    stop = null;
            }
            if (_signalled != _battles.Count - (_limited ? 1 : 0))
                throw new InvalidOperationException("The reported field battles do not match completion signals.");
            var report = new
            {
                outcome = _limited ? "Limit" : stop == null ? "Completed" : "Stopped",
                reason = stop ?? "ItineraryComplete", worldSeed = cycle.WorldSeed,
                initial, final = GuildSnapshot(save), trips = _trips, events = _events, battles = _battles,
                decisions = _decisions
            };
            // Let the scene tree release the field and its collision shapes
            // before shutting down the worker, including on very short trips.
            tree.CurrentScene?.QueueFree();
            campus?.QueueFree();
            strategy.QueueFree();
            await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Finish(tree, report);
        }
        catch (Exception error)
        {
            Fail(tree, error);
        }
    }

    internal static void NotePartyHealth(int wizardHp, int companionHp)
    {
        _heroDown = wizardHp <= 0 || companionHp <= 0;
    }
}

public partial class StrategicView
{
    internal void DeployTestParty(CycleState cycle, FieldParty party)
    {
        if (WorldClock.PartyBusy(cycle, party) || !cycle.World.InBounds(party.X, party.Y))
            throw new InvalidOperationException("Field party unavailable at deployment.");
        _world = cycle.World;
        _kingdoms = cycle.Kingdoms;
        _selectedPieceId = party.Id;
        _pendingStaging = new StagingPoint { X = party.X, Y = party.Y, Name = party.Name };
        _pendingRunKind = ExpeditionRunKind.Field;
        Deploy();
    }

    internal string WaitForTestParty(CycleState cycle, FieldParty party, ExpeditionOptions options)
    {
        PlayerSession.ExpeditionRunKind = ExpeditionRunKind.Castle;
        PlayerSession.ExpeditionFieldPartyId = "";
        CalendarState cal = cycle.Calendar;
        if (cal.CurrentLunation + cycle.PendingStraggleLunations >= cal.LunationsPerCycle)
            return "CalendarBoundary";
        ProcessPendingStraggle(cycle);
        int until = Math.Max(party.BusyUntilDay, cal.AbsoluteDay + options.WaitDays);
        var events = new List<string>();
        while (cal.AbsoluteDay < until || options.WaitForRecovery && HeadlessCombat.Ally.IsInjured)
        {
            if (cal.ConjunctionReached || cal.CurrentLunation >= cal.LunationsPerCycle - 1 && cal.DaysToNewMoon == 1)
                return "CalendarBoundary";
            bool newMoon = cal.AdvanceDay();
            WorldClock.StepDay(cycle, events);
            if (newMoon)
            {
                RunLunationTick(cycle);
                HeadlessCombat.RecordFieldEvent("moon", cal.CurrentMoonName);
            }
            if (cycle.TimelineLost || cycle.Convergence?.InProgress == true)
                return "CampaignBoundary";
        }
        foreach (string entry in events)
            HeadlessCombat.RecordFieldEvent("calendar", entry);
        if (HeadlessCombat.Ally.IsPermadead)
            return "CompanionLost";
        return HeadlessCombat.Ally.IsInjured ? "Injured" : null;
    }
}

public partial class CardRewardScreen
{
    internal void ChooseTestCard(string policy)
    {
        if (_chosen || _cardRow == null)
            return;
        if (policy == "skip" || _offered.Count == 0)
        {
            HeadlessCombat.RecordFieldEvent("draft_skip", string.Join(",", _offered.Select(c => c.Id)));
            OnSkip();
            return;
        }
        HeadlessCombat.RecordFieldEvent("draft", _offered[0].Id);
        OnCardPicked(_offered[0]);
    }
}
#endif
