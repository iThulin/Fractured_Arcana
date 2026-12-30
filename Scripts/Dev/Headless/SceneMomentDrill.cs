#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// ============================================================
// SceneMomentDrill.cs
//
// Purpose:        Close the game inside a real outing and open it again,
//                 through the scenes a player goes through. Each
//                 negotiation is played twice from the same save: once
//                 straight through, once closed and reopened after
//                 every play. Both must pass through the same states and
//                 pay the same. Then a field fight, its card reward, and
//                 a fight launched from the strategic map are closed at
//                 every point where a result could be lost or paid twice.
//
//                 `godot --headless -- --verify-moments`, with a user
//                 folder that holds no saves (set XDG_DATA_HOME to an
//                 empty folder). Exit 0 when everything passed. The
//                 fights themselves are tools/combat_playtest/run.py
//                 moments --moments reload.
// Layer:          Debug tools
// Collaborators:  SceneMoment.cs, GameBootstrap.cs (the argument),
//                 HeadlessCampaign.cs (DeployTestParty)
// See:            docs/scene_moment_v1.md section 9
// ============================================================

public partial class SceneMomentDrill : Node
{
    private const int Slot = 1;
    private const int MaxPlays = 40;

    private static readonly Regex SaveTime = new(@"\d{4}-\d\d-\d\d[ T]\d\d:\d\d:\d\d(\.\d+Z)?");

    private int _failures;
    private string _copy;

    internal static void Start(Node host, bool campus = false)
    {
        if (Directory.Exists(ProjectSettings.GlobalizePath("user://saves")))
        {
            GD.PrintErr("[MomentDrill] Refused: this user folder holds saves. Use an empty one.");
            host.GetTree().Quit(1);
            return;
        }
        host.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new SceneMomentDrill { Name = "SceneMomentDrill", Campus = campus });
    }

    public override async void _Ready()
    {
        try
        {
            await (Campus ? RunCampusProjects() : Run());
        }
        catch (Exception e)
        {
            GD.PrintErr($"[MomentDrill] {e}");
            _failures++;
        }
        GD.Print(_failures == 0 ? "[MomentDrill] ALL PASSED." : $"[MomentDrill] {_failures} FAILED.");
        GetTree().Quit(_failures == 0 ? 0 : 1);
    }

    private void Check(string what, bool pass, string detail = "")
    {
        GD.Print($"[MomentDrill] [{(pass ? "PASS" : "FAIL")}] {what}{(pass || string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
        if (!pass)
        {
            _failures++;
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // Getting about
    // ═══════════════════════════════════════════════════════════════════

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    /// <summary>Wait for a scene of this kind to be up, with the curtain gone.</summary>
    private async Task<T> Arrive<T>() where T : Node
    {
        for (int i = 0; i < 3000; i++)
        {
            await Frames(1);
            Node scene = GetTree().CurrentScene;
            if ((scene as T ?? scene?.GetNodeOrNull("GameRunner") as T) is T here && here.IsInsideTree()
                && !SceneTransition.IsTransitioning && !SceneMoments.Waiting)
            {
                await Frames(8);
                return here;
            }
        }
        throw new InvalidOperationException($"No {typeof(T).Name} came up. The scene is {GetTree().CurrentScene?.SceneFilePath}.");
    }

    /// <summary>The game is closed without another save, and the guild is loaded from the title.</summary>
    private async Task<T> CloseAndLoad<T>() where T : Node
    {
        if (!SaveManager.Load(Slot))
        {
            throw new InvalidOperationException("The guild did not load.");
        }
        MapRecipeRegistry.Restart();   // a restart forgets the maps built in memory
        GetTree().ChangeSceneToFile(SaveSlotsPanel.StrategicScenePath);
        await Frames(2);
        return await Arrive<T>();
    }

    private static string Folder => ProjectSettings.GlobalizePath("user://saves");

    private static void CopyFolder(string from, string to)
    {
        if (Directory.Exists(to))
        {
            Directory.Delete(to, true);
        }
        Directory.CreateDirectory(to);
        foreach (string file in Directory.GetFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // The drill
    // ═══════════════════════════════════════════════════════════════════

    private async Task Run()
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
        FieldParty party = ExpeditionAnchors.EnsurePrimaryParty(cycle);
        ExpeditionAnchors.ReconcilePostings(cycle);
        SaveManager.Save();

        StrategicView map = await CloseAndLoad<StrategicView>();
        await StrategicFight();
        await SpecialFight("a castle defence", () =>
        {
            EncounterDefinition def = EncounterPoolLoader.Pick("amber_downs", EncounterTier.Battle, "Grassland", 1f);
            CastleDefenseCompiler.Arm(def, "Grassland", 7);
            EncounterRouter.Ensure(GetTree()).BeginFight(def, SaveSlotsPanel.StrategicScenePath);
            EncounterRouter.Instance.EnterFight(GetTree(), "Drill", "");
        });
        await SpecialFight("an exam", () => PrologueDirector.LaunchExam(GetTree(), "Druid", SaveManager.ActiveSave,
            SaveSlotsPanel.StrategicScenePath, null));
        await SetPieceGate();
        await SpecialFight("the Convergence", () =>
            ((StrategicView)GetTree().CurrentScene).LaunchTestConvergence(), async fight =>
        {
            while (!fight.FinaleWalkReady())
            {
                await Frames(1);
            }
            foreach (string power in new[] { "aurel", "hess", Pinnacles.Athenaeum, Pinnacles.StilledHour })
            {
                await fight.FinaleWalkUse(power);
            }
        });
        map = await CloseAndLoad<StrategicView>();
        cycle = SaveManager.ActiveSave.Cycle;
        map.DeployTestParty(cycle, ExpeditionAnchors.EnsurePrimaryParty(cycle));
        await Arrive<ExpeditionManager>();

        int seed = 0;
        foreach (string id in new[] { "generic_merchant", "the_crags_commander", "generic_scholar", "tidewrack_coast_opportunist" })
        {
            await Table(id, ++seed);
        }
        await FieldStep();
        await SitePay();
        await FieldFight();
    }

    /// <summary>Each kind of site finished without a fight pays its building materials once, and a deal
    /// that uses up no site pays none.</summary>
    private async Task SitePay()
    {
        ExpeditionManager field = await CloseAndLoad<ExpeditionManager>();
        foreach (var (what, first, again) in field.TestSitePay())
        {
            int due = what.StartsWith("no site") ? 0 : ExpeditionManager.SiteMaterials;
            Check($"{what}: {due} materials, and none the second time", first == due && again == 0, $"{first}, then {again}");
        }
        string purse = field.TestPurse();
        SaveManager.Save();
        field = await CloseAndLoad<ExpeditionManager>();
        Check("the sites' materials are kept", field.TestPurse() == purse, $"{purse} became {field.TestPurse()}");
    }

    /// <summary>One order on the field map, then the power goes: nothing but the save that follows a click
    /// can have kept it.</summary>
    private async Task FieldStep()
    {
        ExpeditionManager field = await CloseAndLoad<ExpeditionManager>();
        string before = field.TestPlace();
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F15, Pressed = true });
        field.StepTest();
        for (int i = 0; i < 600 && !(field.StandsStill && !SaveManager.IsDirty); i++)
        {
            await Frames(1);
        }
        string after = field.TestPlace();
        field = await CloseAndLoad<ExpeditionManager>();
        Check($"a step on the field map outlives a power cut ({before} to {after})",
            before != after && field.TestPlace() == after, field.TestPlace());
    }

    // ── A negotiation ────────────────────────────────────────────────────

    private async Task Table(string id, int seed)
    {
        ExpeditionManager field = await CloseAndLoad<ExpeditionManager>();
        SaveManager.Save();
        CopyFolder(Folder, _copy);
        field = await CloseAndLoad<ExpeditionManager>();   // both runs start from a load, so their saves count alike

        var (straight, paidA) = await PlayTable(field, id, seed, closing: false);
        CopyFolder(_copy, Folder);
        field = await CloseAndLoad<ExpeditionManager>();
        var (closed, paidB) = await PlayTable(field, id, seed, closing: true);

        int at = 0;
        while (at < Math.Min(straight.Count, closed.Count) && straight[at] == closed[at])
        {
            at++;
        }
        Check($"{id}: {straight.Count} plays go the same way closed after every one",
            at == straight.Count && at == closed.Count,
            at < Math.Min(straight.Count, closed.Count)
                ? $"play {at} " + HeadlessCombat.FirstDifference(straight[at], closed[at])
                : $"{straight.Count} plays against {closed.Count}");
        Check($"{id}: the field map pays the same ({paidA})", paidA == paidB, paidB);

        field = await CloseAndLoad<ExpeditionManager>();
        Check($"{id}: a load after it stays on the field map", !NegotiationContext.HasResult && field.TestPurse() == paidB,
            field.TestPurse());
    }

    private async Task<(List<string> States, string Paid)> PlayTable(ExpeditionManager field, string id, int seed, bool closing)
    {
        GD.Seed((ulong)seed);
        field.OpenTestTable(id);
        NegotiationManager table = await Arrive<NegotiationManager>();
        var states = new List<string>();
        for (int play = 0; ; play++)
        {
            table.RecordMoment();
            SceneMoment kept = SceneMoments.Current;
            if (kept == null)
            {
                throw new InvalidOperationException($"{id} was not recorded at play {play}.");
            }
            states.Add(SaveTime.Replace(kept.State, "then"));
            if (closing)
            {
                table = await CloseAndLoad<NegotiationManager>();
                kept = SceneMoments.Current;
                table.RecordMoment();
                if (SceneMoments.Current != kept)
                {
                    throw new InvalidOperationException($"{id} differs when reopened at play {play}: "
                        + HeadlessCombat.FirstDifference(kept.State, SceneMoments.Current.State));
                }
            }
            if (!table.PlayTest(play + seed, play >= MaxPlays))
            {
                break;
            }
            await Frames(2);
        }
        await Frames(2);
        table.LeaveTest();
        field = await Arrive<ExpeditionManager>();
        return (states, field.TestPurse());
    }

    // ── Fights: only the ways in and out ─────────────────────────────────

    private async Task FieldFight()
    {
        ExpeditionManager field = await CloseAndLoad<ExpeditionManager>();
        field.OpenTestFight();
        CombatManager fight = await Arrive<CombatManager>();
        fight.RecordMoment();
        Check("a field fight is recorded in deployment", SceneMoments.Current?.Kind == SceneMoment.Fight);
        fight = await CloseAndLoad<CombatManager>();
        fight = await CloseAndLoad<CombatManager>();
        Check("a field fight closed twice comes back", SceneMoments.Current?.Kind == SceneMoment.Fight);

        EncounterRouter.Instance.OnCombatFinished(playerWon: true);
        string reward = Reward();
        string offer = (await Arrive<CardRewardScreen>()).TestOffer();
        CardRewardScreen screen = await CloseAndLoad<CardRewardScreen>();
        Check("a won field fight keeps its reward", Reward() == reward, $"{reward} became {Reward()}");
        Check("the same cards are offered again", screen.TestOffer() == offer, $"{offer} became {screen.TestOffer()}");
        field = await CloseAndLoadAfter(screen);
        string purse = field.TestPurse();
        field = await CloseAndLoad<ExpeditionManager>();
        Check("the reward is paid once", field.TestPurse() == purse, $"{purse} became {field.TestPurse()}");
    }

    private async Task<ExpeditionManager> CloseAndLoadAfter(CardRewardScreen screen)
    {
        screen.SkipTest();
        return await CloseAndLoad<ExpeditionManager>();
    }

    private async Task StrategicFight()
    {
        EncounterDefinition def = EncounterPoolLoader.Pick("amber_downs", EncounterTier.Skirmish, "Grassland", 1f);
        EncounterRouter router = EncounterRouter.Ensure(GetTree());
        router.BeginFight(def, SaveSlotsPanel.StrategicScenePath);
        router.EnterFight(GetTree(), "Drill", "");
        CombatManager fight = await Arrive<CombatManager>();
        fight.RecordMoment();
        fight = await CloseAndLoad<CombatManager>();
        Check("a fight from the strategic map comes back", SceneMoments.Current?.Kind == SceneMoment.Fight);

        EncounterRouter.Instance.OnCombatFinished(playerWon: true);
        string reward = Reward();
        CardRewardScreen screen = await CloseAndLoad<CardRewardScreen>();
        Check("its reward waits on the card screen", Reward() == reward && EncounterRouter.Instance.HasPendingReturn,
            $"{reward} became {Reward()}");
        string offer = screen.TestOffer();
        screen = await CloseAndLoad<CardRewardScreen>();
        Check("the same cards are offered again", screen.TestOffer() == offer, $"{offer} became {screen.TestOffer()}");
        int cards = SaveManager.ActiveSave.PlayerDeck.Cards.Count;
        screen.PickTest();
        await CloseAndLoad<StrategicView>();
        Check("the card is kept and not offered twice", SaveManager.ActiveSave.PlayerDeck.Cards.Count == cards + 1,
            $"{cards} became {SaveManager.ActiveSave.PlayerDeck.Cards.Count}");
        Check("the map has the result", EncounterRouter.Instance?.HasPendingReturn == true && Reward() == reward);

        router = EncounterRouter.Instance;
        EncounterRouter.TakeReturn(SaveSlotsPanel.StrategicScenePath, out _);
        router.PayInto(SaveManager.ActiveSave);
        SaveManager.Save();
        int gold = SaveManager.ActiveSave.Gold;
        await CloseAndLoad<StrategicView>();
        Check("the result is paid once", SaveManager.ActiveSave.Gold == gold && EncounterRouter.Instance?.HasPendingReturn != true);
    }

    /// <summary>docs/archmage_set_pieces_v1.md section 2.3: the gate outlives a closed game, starting again undoes
    /// what the save learned since, and a loss spends no Anchor.</summary>
    private async Task SetPieceGate()
    {
        await CloseAndLoad<StrategicView>();
        string before = Path.Combine(_copy, "..", "saves_special");
        CopyFolder(Folder, before);
        GuildSaveData save = SaveManager.ActiveSave;
        EncounterDefinition def = ResolutionEncounterBuilder.BuildOverthrowCombat(save.Cycle.Campaign, "conductor", save.Cycle.SelectedSchool);
        Check("overthrowing Ondria is her set piece", def.SetPieceId == "conductor" && def.Enemies.Count == 4 && def.DifficultyMult == 1f);
        EncounterRouter.Ensure(GetTree()).BeginFight(def, SaveSlotsPanel.StrategicScenePath);
        EncounterRouter.Instance.EnterFight(GetTree(), "Drill", "");
        await Arrive<CombatManager>();
        for (int i = 0; i < 1200 && SceneMoments.Gate == null; i++)
        {
            await Frames(1);
        }
        Check("a set piece is kept where it opens", SceneMoments.Gate != null);
        string gate = SceneMoments.Gate?.State;
        await CloseAndLoad<CombatManager>();
        Check("its gate comes back after a restart", gate != null && SceneMoments.Gate?.State == gate);

        save = SaveManager.ActiveSave;
        int gold = save.Gold;
        save.Gold += 5;
        SaveManager.Save();
        long serial = SaveManager.ActiveSave.Cycle.SaveSerial;
        SceneMoments.RestartFromGate(GetTree());
        await Arrive<CombatManager>();
        save = SaveManager.ActiveSave;
        Check("starting again undoes what was saved since", save.Gold == gold, $"{gold} gold became {save.Gold}");
        Check("and the save is never older than the one on disk", save.Cycle.SaveSerial >= serial, $"{serial} became {save.Cycle.SaveSerial}");
        await CloseAndLoad<CombatManager>();
        Check("closing the game after starting again comes back to the fight", SceneMoments.Current?.Kind == SceneMoment.Fight
            && SceneMoments.Gate?.State == gate && SaveManager.ActiveSave.Gold == gold, $"{SaveManager.ActiveSave.Gold} gold");

        int anchors = TimelineAnchors.Left(SaveManager.ActiveSave);
        EncounterRouter.Instance.OnCombatFinished(playerWon: false);
        Check("losing it spends no Anchor", TimelineAnchors.Left(SaveManager.ActiveSave) == anchors,
            $"{anchors} became {TimelineAnchors.Left(SaveManager.ActiveSave)}");
        await Frames(5);
        CopyFolder(before, Folder);
    }

    /// <summary>A fight with a launcher and rules of its own: it must come back the same after a restart.</summary>
    private async Task SpecialFight(string name, Action launch, Func<CombatManager, Task> play = null)
    {
        await CloseAndLoad<StrategicView>();
        string before = Path.Combine(_copy, "..", "saves_special");
        CopyFolder(Folder, before);
        launch();
        CombatManager fight = await Arrive<CombatManager>();
        SceneMoment opening = null;
        if (play != null)
        {
            await play(fight);
            opening = SceneMoments.Current;
        }
        for (int i = 0; i < 1200 && ReferenceEquals(SceneMoments.Current, opening); i++)
        {
            await Frames(1);
            fight.RecordMoment();
        }
        SceneMoment kept = SceneMoments.Current;
        if (ReferenceEquals(kept, opening))
        {
            Check($"{name} is recorded", false, fight.TestStanding());
        }
        else
        {
            fight = await CloseAndLoad<CombatManager>();
            kept = SceneMoments.Current;
            fight.RecordMoment();
            Check($"{name} comes back the same after a restart", ReferenceEquals(SceneMoments.Current, kept),
                HeadlessCombat.FirstDifference(kept.State, SceneMoments.Current.State));
        }
        CopyFolder(before, Folder);
    }

    private static string Reward()
    {
        EncounterRouter r = EncounterRouter.Instance;
        return $"{r.CombatWon} {r.GoldReward} {r.SplinterReward} {r.MaterialReward}";
    }
}

public partial class ExpeditionManager
{
    internal void OpenTestTable(string id) =>
        LaunchNegotiationAt(NegotiationEncounterLoader.Load(id), _party.CurrentCoord, "");

    /// <summary>Works one site of each kind under the party's feet, twice, and says what each visit paid.</summary>
    internal List<(string What, int First, int Again)> TestSitePay()
    {
        Vector2I here = _party.CurrentCoord;
        _window.TryLocalToWorld(here, out int col, out int row);
        var paid = new List<(string, int, int)>();
        int Take(Action visit)
        {
            int before = MaterialEarned;
            visit();
            return MaterialEarned - before;
        }
        void Visit()
        {
            OnPartyArrived(here);
            if (_narrativePanel.Visible)
            {
                _narrativePanel.Hide();
                _narrativePanel.OnCompleted(new EncounterChoice());
            }
        }

        TileOverlay was = _overlay.OverlayAt(here);
        foreach (var kind in new[] { OverworldHex.POIType.Stash, OverworldHex.POIType.Shrine, OverworldHex.POIType.Rest,
            OverworldHex.POIType.Outpost, OverworldHex.POIType.Narrative })
        {
            SetOverlay(here, new TileOverlay { Poi = kind });
            paid.Add((kind.ToString(), Take(Visit), Take(Visit)));
        }
        SetOverlay(here, was);

        void Deal(bool compelled)
        {
            NegotiationContext.Clear();
            NegotiationContext.HasResult = NegotiationContext.DealAccepted = true;
            NegotiationContext.FromCompulsion = compelled;
            OnNegotiationReturned(here);
        }
        paid.Add(("no site, an audience", Take(() => Deal(false)), 0));
        _world.TryIndex(col, row, out int tile);
        int placeWas = _world.Tiles[tile].PoiIndex;
        WorldPoi parley = new() { X = col, Y = row, Kind = PoiKind.Negotiation, Consumed = true };
        _world.Pois.Add(parley);
        _world.Tiles[tile].PoiIndex = _world.Pois.Count - 1;
        paid.Add(("no site, a patrol talked down", Take(() => Deal(true)), 0));
        paid.Add(("Parley", Take(() => Deal(false)), Take(Visit)));
        _world.Tiles[tile].PoiIndex = placeWas;
        _world.Pois.Remove(parley);
        return paid;
    }

    internal void OpenTestFight() => LaunchNegotiationEscalation(_party.CurrentCoord, "generic_merchant");

    internal void StepTest()
    {
        foreach (Vector2I next in _grid.GetNeighbors(_party.CurrentCoord))
        {
            if (StrideOrderable(next) && _overlay.OverlayAt(next).Poi == OverworldHex.POIType.None && !GuardBlocks(next, next))
            {
                HandleTileOrder(next);
                return;
            }
        }
        throw new InvalidOperationException("The party has no free tile beside it.");
    }

    internal string TestPlace()
    {
        _window.TryLocalToWorld(_party.CurrentCoord, out int col, out int row);
        return $"tile {col},{row} with {StepsRemaining} fuel";
    }

    internal string TestPurse() =>
        $"gold {GoldEarned}+{SaveManager.ActiveSave.Gold}, supplies {SuppliesEarned}, hull {CurrentHP}, fuel {StepsRemaining}, "
        + $"splinters {SplinterEarned}, materials {MaterialEarned}, tables {SaveManager.ActiveSave.Ledger.DealRecords.Count}";
}

public partial class StrategicView
{
    /// <summary>Kassian's fight with three archmages posted, two overthrown and every shard held.</summary>
    internal void LaunchTestConvergence()
    {
        var finale = new ConvergenceState { Phase = 1, Path = "Synthesis", Step = FightReckoning };
        finale.ArchmagePostings[ConvergenceState.HallPosting] = new() { "conductor", "engineer", "namer" };
        foreach (string id in finale.ArchmagePostings[ConvergenceState.HallPosting])
        {
            SaveManager.ActiveSave.Cycle.Campaign.SetDisposition(id, ArchmageDisposition.Allied);
        }
        foreach (string id in new[] { "aurel", "hess" })
        {
            SaveManager.ActiveSave.Cycle.Campaign.SetDisposition(id, ArchmageDisposition.Overthrown);
        }
        FinaleDebug.HoldAllShards();
        SaveManager.ActiveSave.Cycle.Convergence = finale;
        SaveManager.MarkDirty();
        ConvergenceLaunch(FightReckoning);
    }
}

public partial class CombatManager
{
    /// <summary>What keeps the fight from being recorded.</summary>
    internal string TestStanding() =>
        $"phase {currentPhase}, may act {PlayerMayAct}, triggers {TriggersOutstanding}/{_triggerDrainRunning}, "
        + $"window {_priorityWindowOpen}, choice {_activeChoice != null}/{_choiceQueue.Count}, two step {TwoStepPending}, "
        + $"armed {AnyCardArmed}/{_armedAction}, drag {_isDraggingUnit}/{_isCardBeingDragged}, "
        + $"gone {State.UnitsInPlay.Count(HasFallen)}, stage {_placeStageBusy}, failed {_momentFailed}";
}

public partial class NegotiationManager
{
    /// <summary>Make one play through the table's own buttons. False once the table is closed.</summary>
    internal bool PlayTest(int choice, bool leave)
    {
        if (_state.IsResolved)
        {
            return false;
        }
        static void Press(Button button) => button.EmitSignal(BaseButton.SignalName.Pressed);
        if (_state.PendingCounter != null)
        {
            Press(choice % 2 == 0 ? _counterAcceptBtn : _counterDeclineBtn);
            return true;
        }
        if (_pendingSqueeze != null)
        {
            Press(choice % 3 == 0 ? _squeezeConcedeBtn : _squeezeHoldBtn);
            return true;
        }
        List<ParleyCard> cards = _state.Hand.Concat(_state.FixedCards.Where(c => c.Effect == ParleyEffect.SchoolMove))
            .Where(_state.CanPlay).ToList();
        if (cards.Count == 0 || leave || choice % 9 == 8)
        {
            ParleyCard end = _state.FixedCards.First(c => c.Effect == (_state.CanShake ? ParleyEffect.Shake : ParleyEffect.Walk));
            OnCardClicked(end);
            if (end.Effect == ParleyEffect.Shake)
            {
                Press(_settleSignBtn);
            }
            return true;
        }
        OnCardClicked(cards[choice * 7 % cards.Count]);
        return true;
    }

    internal void LeaveTest() => _continueButton.EmitSignal(BaseButton.SignalName.Pressed);
}

public partial class CardRewardScreen
{
    internal string TestOffer() => string.Join(", ", _offered.Select(b => b.Id));

    internal void PickTest() => OnCardPicked(_offered[0]);

    internal void SkipTest() => OnSkip();
}
#endif
