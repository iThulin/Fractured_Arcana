using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// SceneMoment.cs
//
// Purpose:        Where the player stands inside a scene the pair of
//                 save files says nothing about: a fight, a negotiation,
//                 or a result that is not paid yet. SceneMoment is one
//                 such record, SceneMoments keeps the newest in the
//                 slot's own file and sends a load back into it.
//
//                 The record belongs to one save: it carries that
//                 save's serial, and a full save makes an older record
//                 stale by itself. A full save made while a scene is
//                 being kept stamps its record again.
// Layer:          Data
// Collaborators:  StateGraph.cs (what the two graphs are),
//                 SaveFiles.cs, SaveManager.cs (the pair),
//                 CombatManager.Moment.cs, NegotiationManager.Moment.cs
//                 (record and restore), StrategicView (routes a load)
// See:            docs/scene_moment_v1.md
// ============================================================

/// <summary>One recorded moment. The two graphs are kept as text: only the scene can read them.</summary>
public sealed class SceneMoment
{
    public const string Fight = "fight";
    public const string Table = "table";
    /// <summary>The scene is over and its result is not paid yet: Scene is where it is paid.</summary>
    public const string Return = "return";

    public int SaveVersion = SaveManager.CURRENT_VERSION;
    /// <summary>The save this belongs to (CycleState.SaveSerial).</summary>
    public long SaveSerial;
    public string Kind = "";
    public string Scene = "";
    /// <summary>The build that wrote it (StateGraph.Build).</summary>
    public string Build = "";
    /// <summary>The random stream while the scene opened, and from this moment on.</summary>
    public ulong LaunchDice;
    public ulong Dice;
    /// <summary>The fight's units in order: the scene each is made from, and its node's name.</summary>
    public List<string> UnitScenes = new();
    public List<string> UnitNames = new();
    /// <summary>Which of them are off the board: waiting to arrive, or fallen.</summary>
    public List<bool> UnitsHidden = new();
    /// <summary>The scene was opened by an EncounterRouter, which the graphs then hold.</summary>
    public bool Routed;

    /// <summary>The statics as they were when the scene opened (StateGraph).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Launch = "";
    /// <summary>The save, the statics and the scene now (StateGraph).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string State = "";
    /// <summary>A debug fight's record: it is never written to a slot.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool InMemory;

    private const string End = "end";

    /// <summary>Four lines: this, the two graphs, and a last word that shows the file is whole.</summary>
    public string ToText() =>
        string.Join('\n', JsonSerializer.Serialize(this, SaveManager.JsonOptions), Launch, State, End);

    /// <summary>Null when the text is cut short or is not one.</summary>
    public static SceneMoment FromText(string text)
    {
        string[] lines = (text ?? "").Split('\n');
        if (lines.Length != 4 || lines[3] != End)
        {
            return null;
        }
        try
        {
            var moment = JsonSerializer.Deserialize<SceneMoment>(lines[0], SaveManager.JsonOptions);
            if (moment != null)
            {
                moment.Launch = lines[1];
                moment.State = lines[2];
            }
            return moment;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>The newest moment of the guild in play: kept as the scene changes, found again by a load.</summary>
public static class SceneMoments
{
    /// <summary>Everything a scene is handed through statics, and everything it hands on. A launcher's new
    /// static belongs here, as it belongs in SessionReset.</summary>
    private static readonly StaticRoot[] Session =
    {
        new(typeof(PlayerSession)),
        new(typeof(EncounterContextCarrier)),
        new(typeof(NegotiationContext)),
        new(typeof(NegotiationDebug), "StandingOverride", "GoodwillOverride", "PatienceOverride",
            "ForceGrievance", "ExtraTokens", "RevealAll", "CourierTier", "EmbassyTier", "WarRoomTier"),
        new(typeof(ExpeditionManager), "_wardedSites", "_identifiedEncounters", "_pinnedNegotiations", "_lures", "_auspiceTiles"),
        new(typeof(RunResultData)),
        new(typeof(SiegeBlightReport), "Razed", "Fouled", "Active"),
        new(typeof(WeatherSystem), "_fronts", "_tiles", "_active", "_season", "_rng"),
        new(typeof(OverworldSpellEffects), "_effects", "CampwardArmed", "ElementalWard", "ClearSkiesArmed",
            "NextFightMult", "VeilStepsLeft", "ForebodingVision", "TrueNamesVision", "_patrolBlocks", "_traps"),
        new(typeof(VisionModifiers)),
        new(typeof(CastMasteryTracker), "_intervalCasts"),
        new(typeof(SchoolSeats), "_weatherCarry"),
        new(typeof(EquipmentLoadout)),
        new(typeof(EncounterDirector), "_history", "Active", "ActiveDeployment"),
        new(typeof(BattlefieldRoster), "_recipeHistory", "_lastDeploymentId"),
        new(typeof(CombatManager), "NextCombatIsCastleDefense"),
        new(typeof(MapRecipeRegistry), "_made"),
        new(typeof(ConvergenceState), "LastFightParty", "UsedThisFight"),
        new(typeof(ChronicleScheduler), "_combatBorrowed", "_combatWeather"),
        new(typeof(RegisterManager), "PrologueMode"),
        new(typeof(PlayerDeckSave), "UseDebugDeck"),
    };

    /// <summary>The moment being kept, or the one a load has just found.</summary>
    public static SceneMoment Current { get; private set; }

    /// <summary>A load found a moment and its scene has not taken it yet.</summary>
    public static bool Waiting { get; private set; }

    /// <summary>The set piece being fought, as it stood when its last gate opened
    /// (docs/archmage_set_pieces_v1.md section 2.3). Null in every other scene.</summary>
    public static SceneMoment Gate { get; private set; }

    /// <summary>False when the last record could not be written to disk.</summary>
    public static bool Written { get; private set; } = true;

    private static string _launch = "";
    private static ulong _launchDice;
    private static ulong _dice;
    private static CanvasLayer _notice;

    // ═══════════════════════════════════════════════════════════════════
    // Keeping one
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Whether the scene now opening belongs to a guild that is being saved.</summary>
    public static bool Keeping => SaveManager.ActiveSave != null && SaveManager.ActiveSlot >= 0
        && !SaveManager.Rehearsing && (Tested || !PlayerSession.DebugCombat && !PlayerSession.DebugNegotiation);

    /// <summary>A set piece from the debug launcher. It belongs to no guild's save, but it can still start
    /// again from its last gate, so it is recorded in memory.</summary>
    private static bool Rehearsing => !Keeping && !SaveManager.Rehearsing && PlayerSession.DebugCombat
        && EncounterDirector.DebugTemplate(PlayerSession.DebugTemplateId)?.SetPiece.Length > 0;

    /// <summary>The scene is recorded, to the slot or in memory.</summary>
    public static bool Keeps => Keeping || Rehearsing;

    /// <summary>The headless player saves its debug fights too when it tests this.</summary>
#if DEBUG
    private static bool Tested => HeadlessCombat.Active && HeadlessCombat.Moments.Length > 0;
#else
    private const bool Tested = false;
#endif

    /// <summary>First thing in a scene's _Ready, before it uses anything up: note what it was handed, and
    /// start the dice from a number that can be saved.</summary>
    public static void Opening()
    {
        if (Waiting)
        {
            _launchDice = Current.LaunchDice;
            _launch = Current.Launch;
        }
        else
        {
            Current = null;
            Gate = null;
            _launchDice = ((ulong)GD.Randi() << 32) | GD.Randi();
            _launch = "";
            if (Keeping || Rehearsing)
            {
                try
                {
                    _launch = StateGraph.Write(new SaveNames(), Roots(), Session).Json;
                }
                catch (StateGraphException e)
                {
                    GD.PushError($"SceneMoments: This scene cannot be saved where it stops: {e.Message}.");
                }
            }
        }
        _dice = _launchDice;
        GD.Seed(_launchDice);
    }

    /// <summary>Record the scene as it stands. False when nothing changed since the last record. The dice
    /// start afresh from the number in the record, here and after a load.</summary>
    public static bool Record(string kind, string scene, IStateNames names, IEnumerable<object> sceneRoots,
                              IEnumerable<StaticRoot> sceneStatics, Action<SceneMoment> describe = null)
    {
        if (_launch.Length == 0 || !Keeping && !Rehearsing)
        {
            return false;
        }
        var roots = new List<object>(Roots()) { SaveRoot() };
        roots.AddRange(sceneRoots);
        var statics = new List<StaticRoot>(Session);
        statics.AddRange(sceneStatics);
        StateGraph.Record record = StateGraph.Write(names, roots, statics);
        if (Current != null && Current.Kind == kind && Current.State == record.Json)
        {
            // The same scene has the same dice ahead of it, whatever was drawn while nothing changed.
            record.Reseed(_dice);
            GD.Seed(_dice);
            return false;
        }

        _dice = StateGraph.SeedFor(_dice, 0);
        var moment = new SceneMoment
        {
            Kind = kind,
            Scene = scene,
            Build = StateGraph.Build,
            LaunchDice = _launchDice,
            Dice = _dice,
            Routed = EncounterRouter.Instance != null,
            Launch = _launch,
            State = record.Json,
            InMemory = !Keeping,
        };
        describe?.Invoke(moment);
        Current = moment;
        record.Reseed(_dice);
        GD.Seed(_dice);
        WriteCurrent();
        return true;
    }

    /// <summary>The scene is over. Until the screen that pays the result has saved, a load goes there.</summary>
    public static void RecordReturn(string payingScene)
    {
        if (!Keeping)
        {
            return;
        }
        try
        {
            StateGraph.Record record = StateGraph.Write(new SaveNames(),
                new List<object>(Roots()) { SaveManager.ActiveSave }, Session);
            _dice = StateGraph.SeedFor(_dice, 0);
            Current = new SceneMoment
            {
                Kind = SceneMoment.Return, Scene = payingScene, Build = StateGraph.Build,
                LaunchDice = _dice, Dice = _dice, Routed = EncounterRouter.Instance != null, Launch = record.Json, State = record.Json,
            };
            GD.Seed(_dice);
            WriteCurrent();
        }
        catch (StateGraphException e)
        {
            GD.PushError($"SceneMoments: The result was not recorded: {e.Message}.");
            Forget();
        }
    }

    /// <summary>The scene is over and the pair says everything again: a full save from here on is not
    /// followed by a moment, so the old one goes stale.</summary>
    public static void Forget()
    {
        Current = null;
        Gate = null;
        Waiting = false;
        Written = true;
    }

    /// <summary>After every full save (SaveManager): the moment being kept belongs to the new one.</summary>
    public static void Restamp()
    {
        if (Current == null)
        {
            return;
        }
        if (!Waiting && Current.Kind == SceneMoment.Return && EncounterRouter.Instance?.HasPendingReturn != true
            && !NegotiationContext.HasResult)
        {
            Forget();   // the result has been paid, and this save has what it paid
            return;
        }
        WriteCurrent();
    }

    private static void WriteCurrent()
    {
        if (Current.InMemory)
        {
            return;
        }
        Current.SaveSerial = SaveManager.ActiveSave.Cycle.SaveSerial;
        string path = SaveManager.ActiveFiles.Moment;
        Written = SaveFiles.WriteMoment(path, Current.ToText());
        if (!Written)
        {
            GD.PushError($"SceneMoments: {path} could not be written. The last one stands.");
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // Starting again from a gate
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>The fight as last recorded is where a lost set piece starts again.</summary>
    public static void KeepGate()
    {
        if (Current?.Kind != SceneMoment.Fight)
        {
            return;
        }
        Gate = Current;
        if (!Gate.InMemory && !SaveFiles.WriteMoment(SaveManager.ActiveFiles.Gate, Gate.ToText()))
        {
            GD.PushError($"SceneMoments: {SaveManager.ActiveFiles.Gate} could not be written. The gate is kept until you quit.");
        }
    }

    /// <summary>Open the set piece again as it stood at its last gate. Everything since is undone, in the save
    /// too. False when there is no such record or it cannot be opened.</summary>
    public static bool RestartFromGate(SceneTree tree)
    {
        if (Gate == null)
        {
            return false;
        }
        _serialBeforeRestart = SaveManager.ActiveSave?.Cycle?.SaveSerial ?? 0;
        Current = Gate;
        Waiting = true;
        string scene = Route(tree);
        if (scene == null)
        {
            _serialBeforeRestart = -1;
            scene = SaveSlotsPanel.StrategicScenePath;   // Route has gone back to the last full save
        }
        SceneTransition.Go(tree, scene, "The last gate", "You start again as you were when it opened.");
        return true;
    }

    /// <summary>The save on disk is at least this new: a restarted fight must not carry an older number, or
    /// the next load would not find it. -1 when no restart is under way.</summary>
    private static long _serialBeforeRestart = -1;

    private static void AfterRestart()
    {
        if (_serialBeforeRestart < 0)
        {
            return;
        }
        GuildSaveData save = SaveManager.ActiveSave;
        if (save?.Cycle != null && save.Ledger != null)
        {
            save.Cycle.SaveSerial = save.Ledger.SaveSerial = Math.Max(_serialBeforeRestart, save.Cycle.SaveSerial);
            SaveManager.MarkDirty();   // what the pair on disk learned since the gate has not happened
        }
        _serialBeforeRestart = -1;
        WriteCurrent();
    }

    // ═══════════════════════════════════════════════════════════════════
    // Finding one again
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Called by SaveManager.Load once the pair is in memory.</summary>
    public static void Find()
    {
        Forget();
        long serial = SaveManager.ActiveSave.Cycle.SaveSerial;
        SceneMoment moment = SaveFiles.ReadMoment(SaveManager.ActiveFiles.Moment, serial);
        if (moment == null)
        {
            return;
        }
        string why = moment.SaveVersion != SaveManager.CURRENT_VERSION
            ? $"it is version {moment.SaveVersion}"
            : NonEmpty(StateGraph.WhyUnreadable(moment.Launch, moment.Build), StateGraph.WhyUnreadable(moment.State, moment.Build));
        if (why.Length > 0)
        {
            GD.Print($"SceneMoments: The saved {moment.Kind} is not used: {why}.");
            TellStartsAgain(moment.Kind);
            return;
        }
        Current = moment;
        Waiting = true;
        if (moment.Kind == SceneMoment.Fight)
        {
            Gate = SaveFiles.ReadMoment(SaveManager.ActiveFiles.Gate, m => m.LaunchDice == moment.LaunchDice
                && m.SaveVersion == SaveManager.CURRENT_VERSION
                && StateGraph.WhyUnreadable(m.State, m.Build).Length == 0);
        }
        GD.Print($"SceneMoments: Slot {SaveManager.ActiveSlot} was closed inside a {moment.Kind}.");
    }

    private static string NonEmpty(string a, string b) => a.Length > 0 ? a : b;

    /// <summary>Put the statics back as the waiting moment's scene was handed them, and give the scene to
    /// open. Null when that failed: the guild then goes on from its last full save.</summary>
    public static string Route(SceneTree tree)
    {
        SceneMoment moment = Current;
        if (moment.Routed && EncounterRouter.Instance == null)
        {
            tree.Root.AddChild(new EncounterRouter { Name = "EncounterRouter" });
        }
        bool over = moment.Kind == SceneMoment.Return;
        try
        {
            var roots = new List<object>(Roots(moment.Routed));
            if (over)
            {
                roots.Add(SaveManager.ActiveSave);
            }
            StateGraph.Read(over ? moment.State : moment.Launch, new SaveNames(), roots, moment.LaunchDice);
            if (over)
            {
                Waiting = false;
                _dice = moment.Dice;
                GD.Seed(_dice);
            }
            return moment.Scene;
        }
        catch (Exception e)
        {
            GD.PushError($"SceneMoments: The saved {moment.Kind} could not be opened: {e.Message}");
            StartAgain(tree, change: false);
            return null;
        }
    }

    /// <summary>The scene is built and stands where the record's scene did: put the save, the statics and the
    /// scene's own objects back.</summary>
    public static void Restore(IStateNames names, IEnumerable<object> sceneRoots)
    {
        var roots = new List<object>(Roots(Current.Routed)) { SaveRoot() };
        roots.AddRange(sceneRoots);
        StateGraph.Read(Current.State, names, roots, Current.Dice);
        Waiting = false;
        _dice = Current.Dice;
        GD.Seed(_dice);
        AfterRestart();
    }

    /// <summary>The record could not be put back: load the last full save, which is where the scene began.</summary>
    public static void StartAgain(SceneTree tree, bool change = true)
    {
        string kind = Current?.Kind ?? SceneMoment.Fight;
        int slot = SaveManager.ActiveSlot;
        bool inMemory = Current?.InMemory == true;   // then the slot's files belong to another fight
        foreach (string path in new[] { SaveManager.ActiveFiles.Moment, SaveManager.ActiveFiles.Gate })
        {
            foreach (string suffix in new[] { "", SaveFiles.NewSuffix, SaveFiles.BackupSuffix })
            {
                if (!inMemory)
                {
                    SaveFiles.Delete(path + suffix);
                }
            }
        }
        _serialBeforeRestart = -1;
        Forget();
        if (slot >= 0)
        {
            SaveManager.Load(slot);
        }
        if (change)
        {
            SceneTransition.Go(tree, SaveSlotsPanel.StrategicScenePath, "");
        }
        TellStartsAgain(kind);
    }

    private static void TellStartsAgain(string kind)
    {
        if (Engine.GetMainLoop() is not SceneTree tree || _notice != null && GodotObject.IsInstanceValid(_notice))
        {
            return;
        }
        string what = kind == SceneMoment.Table ? "negotiation" : "fight";
        _notice = new CanvasLayer { Layer = 130, ProcessMode = Node.ProcessModeEnum.Always };
        var dialog = new AcceptDialog
        {
            Title = $"The {what} starts again",
            DialogText = $"You closed the game during a {what}. This version of the game cannot open it where you stopped.\n\n"
                       + $"You go back to your last full save, from before the {what}.",
            OkButtonText = "Continue",
        };
        CanvasLayer layer = _notice;
        dialog.Confirmed += () => layer.QueueFree();
        dialog.Canceled += () => layer.QueueFree();
        DialogFit.Dress(dialog);
        layer.AddChild(dialog);
        tree.Root.CallDeferred(Node.MethodName.AddChild, layer);
        dialog.CallDeferred(Window.MethodName.PopupCentered);
    }

    private static object[] Roots(bool routed = true) =>
        new object[] { routed && EncounterRouter.Instance != null ? EncounterRouter.Instance : new NoRouter() };

    /// <summary>The save, or a stand-in for a debug fight launched with no guild loaded.</summary>
    private static object SaveRoot() => SaveManager.ActiveSave != null ? SaveManager.ActiveSave : new NoRouter();

    /// <summary>Stands in for the router in a guild that has not fought yet.</summary>
    private sealed class NoRouter { }
}

/// <summary>The names every graph of a guild shares: its world map, the card halves, and the definitions the
/// game reads from its data files.</summary>
public class SaveNames : IStateNames
{
    private readonly WorldData _world = SaveManager.ActiveSave?.Cycle?.World;
    private readonly Dictionary<object, string> _halfNames = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, int> _halfCopies = new();
    private readonly Dictionary<string, CardHalf> _halves = new();

    public virtual string NameOf(object value) => value switch
    {
        WorldData world when ReferenceEquals(world, _world) => "world",
        EncounterRouter => "router",
        CardHalf half when !string.IsNullOrEmpty(half.SourceCardId) => HalfName(half),
        StanceDefinition stance when Is(StanceRegistry.All.GetValueOrDefault(stance.Id), stance) => "stance:" + stance.Id,
        ManeuverDefinition maneuver when Is(ManeuverRegistry.Get(maneuver.Id), maneuver) => "maneuver:" + maneuver.Id,
        ItemDefinition item when Is(ItemDatabase.Get(item.Id), item) => "item:" + item.Id,
        UnitDefinition unit when UnitRegistry.TryResolveId(unit.Id, out _) && Is(UnitRegistry.Get(unit.Id), unit) => "def:" + unit.Id,
        _ => null,
    };

    private static bool Is(object known, object value) => ReferenceEquals(known, value);

    public virtual object Named(string name)
    {
        int at = name.IndexOf(':');
        string rest = name[(at + 1)..];
        object found = (at < 0 ? name : name[..at]) switch
        {
            "world" => _world,
            "router" => EncounterRouter.Instance,
            "half" => HalfNamed(rest),
            "stance" => StanceRegistry.Get(rest),
            "maneuver" => ManeuverRegistry.Get(rest),
            "item" => ItemDatabase.Get(rest),
            "def" => UnitRegistry.Get(rest),
            _ => null,
        };
        return found ?? throw new StateGraphException($"nothing is called {name}");
    }

    public virtual bool IsWired(Type type) => typeof(Node).IsAssignableFrom(type);

    /// <summary>A half is a recipe: card, side and upgrades say all of it. The plain ones are shared by every
    /// copy of a card. Upgraded copies each have their own, so those are numbered to stay apart.</summary>
    private string HalfName(CardHalf half)
    {
        if (_halfNames.TryGetValue(half, out string known))
        {
            return known;
        }
        int top = half.OwnerCard?.TopTier ?? 0, bottom = half.OwnerCard?.BottomTier ?? 0;
        string name = $"half:{half.SourceCardId}|{half.SourceHalf}|{top}|{bottom}";
        int copy = 0;
        if (top > 0 || bottom > 0)
        {
            _halfCopies.TryGetValue(name, out copy);
            _halfCopies[name] = copy + 1;
        }
        return _halfNames[half] = $"{name}|{copy}";
    }

    private CardHalf HalfNamed(string rest)
    {
        if (_halves.TryGetValue(rest, out CardHalf known))
        {
            return known;
        }
        string[] parts = rest.Split('|');
        Card card = CardUpgradeApplier.Apply(parts[0], int.Parse(parts[2]), int.Parse(parts[3]));
        return _halves[rest] = parts[1] == "top" ? card?.TopHalf : card?.BottomHalf;
    }
}
