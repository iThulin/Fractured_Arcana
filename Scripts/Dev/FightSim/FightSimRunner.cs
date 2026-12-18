using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;

// ============================================================
// FightSimRunner.cs  (dev tooling)
//
// Purpose:        Headless fight simulator. Plays the authored
//                 region encounter pools (every composition, every
//                 tier, several seeds) on the real Battlefield
//                 scene with a heuristic player seat, then writes
//                 per-fight, per-card and per-enemy statistics.
//                 Run:
//                   godot --headless --log-file /dev/null --path . -- --sim-fights
//                 (--log-file keeps Godot from copying every printed line
//                 into user://logs, which fills a disk on a long run)
//                 Options (all optional, after the --):
//                   --sim-regions=amber_downs,the_crags  (default all)
//                   --sim-tiers=skirmish,battle          (default all four)
//                   --sim-seeds=2        seeds per composition
//                   --sim-seed-base=1    first seed
//                   --sim-school=Elementalist
//                   --sim-party=brannoc_helm   companion ids, or none
//                   --sim-difficulty=region    or a number such as 1.2
//                   --sim-max-rounds=20  a fight past this is a timeout
//                   --sim-limit=0        stop after this many fights
//                   --sim-timescale=40   Engine.TimeScale while running
//                   --sim-out=<folder>   default Claude outputs/fight_sim
// Layer:          Dev
// Collaborators:  CombatManager.Autopilot.cs (the player's seat),
//                 FightSimStats (records and reports),
//                 EncounterPoolLoader (the compositions),
//                 GameBootstrap (the --sim-fights entry point)
// See:            docs/fight_simulator_v1.md
// ============================================================

public partial class FightSimRunner : Node
{
    /// <summary>True for the whole process when the simulator is running. Read by
    /// CombatManager so a finished fight does not leave the battlefield.</summary>
    public static bool Active { get; private set; }

    private const string BattlefieldScene = "res://Scenes/Combat/Battlefield.tscn";
    private static readonly string[] AllTiers = { "skirmish", "battle", "siege", "ambush" };

    private sealed class Spec
    {
        public string Region, Terrain, Composition;
        public EncounterTier Tier;
        public CompositionData Comp;
        public int Seed;
        public float Difficulty;
    }

    private enum Stage { Idle, Loading, Running, Done }

    private readonly List<Spec> _specs = new();
    private int _next;
    private Stage _stage = Stage.Idle;
    private CombatManager _cm;
    private Spec _spec;
    private FightSimStats.FightRow _row;
    private bool _completed;
    private bool _won;
    private int _enemiesNotedRound;
    private int _wait;
    private int _loadFrames;
    private int _lastRound;
    private CombatManager.CombatPhase _lastPhase;
    private readonly Stopwatch _fightClock = new();
    private readonly Stopwatch _progressClock = new();
    private readonly Stopwatch _totalClock = new();

    private string _school = "Elementalist";
    private List<string> _party = new() { CompanionRoster.StartingDriverId };
    private string _difficulty = "region";
    private int _maxRounds = 20;
    private double _timeScale = 40;
    private string _outDir;

    private const double StallSeconds = 90;

    /// <summary>Called by GameBootstrap when --sim-fights is on the command line.</summary>
    public static void Start(Node bootstrap)
    {
        Active = true;
        var runner = new FightSimRunner { Name = "FightSimRunner" };
        bootstrap.GetTree().Root.CallDeferred(Node.MethodName.AddChild, runner);
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        CombatTelemetry.Enabled = false;   // never write the player's balance logs from a simulation
        _outDir = ProjectSettings.GlobalizePath("res://") + "Claude outputs/fight_sim";

        var regions = new List<string>();
        var tiers = new List<string>(AllTiers);
        int seeds = 2, seedBase = 1, limit = 0;
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            string Val() => arg.Substring(arg.IndexOf('=') + 1);
            if (arg.StartsWith("--sim-regions=")) regions = Split(Val());
            else if (arg.StartsWith("--sim-tiers=")) tiers = Split(Val());
            else if (arg.StartsWith("--sim-seeds=")) seeds = Math.Max(1, int.Parse(Val()));
            else if (arg.StartsWith("--sim-seed-base=")) seedBase = int.Parse(Val());
            else if (arg.StartsWith("--sim-school=")) _school = Val();
            else if (arg.StartsWith("--sim-party=")) _party = Val() == "none" ? new List<string>() : Split(Val());
            else if (arg.StartsWith("--sim-difficulty=")) _difficulty = Val();
            else if (arg.StartsWith("--sim-max-rounds=")) _maxRounds = int.Parse(Val());
            else if (arg.StartsWith("--sim-limit=")) limit = int.Parse(Val());
            else if (arg.StartsWith("--sim-timescale=")) _timeScale = double.Parse(Val(), System.Globalization.CultureInfo.InvariantCulture);
            else if (arg.StartsWith("--sim-out=")) _outDir = Val();
        }

        if (regions.Count == 0)
        {
            foreach (var f in DirAccess.GetFilesAt("res://Data/Regions"))
                if (f.EndsWith(".json"))
                    regions.Add(f.Substring(0, f.Length - 5));
            regions.Sort();
        }

        foreach (var region in regions)
        {
            var pool = EncounterPoolLoader.Load(region);
            if (pool == null)
                continue;
            ReadRegion(region, out string terrain, out float regionMult);
            float diff = _difficulty == "region"
                ? regionMult
                : float.Parse(_difficulty, System.Globalization.CultureInfo.InvariantCulture);
            foreach (var tierName in tiers)
            {
                if (!Enum.TryParse<EncounterTier>(tierName, true, out var tier))
                    continue;
                var comps = EncounterPoolLoader.GetTierList(pool, tier);
                if (comps == null)
                    continue;
                foreach (var comp in comps)
                    for (int s = 0; s < seeds; s++)
                        _specs.Add(new Spec
                        {
                            Region = region, Terrain = terrain, Tier = tier, Comp = comp,
                            Composition = comp.Name, Seed = seedBase + s, Difficulty = diff,
                        });
            }
        }
        if (limit > 0 && _specs.Count > limit)
            _specs.RemoveRange(limit, _specs.Count - limit);

        GD.Print($"[FightSim] {_specs.Count} fights queued. School {_school}, party " +
                 $"[{string.Join(", ", _party)}], difficulty {_difficulty}, max rounds {_maxRounds}. Output: {_outDir}");
        ItemDatabase.LoadAll();
        Engine.TimeScale = _timeScale;
        _totalClock.Start();
        LaunchNext();
    }

    private static List<string> Split(string s) =>
        s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    /// <summary>The region's base terrain (its palette's unconditioned entry) and its
    /// enemy difficulty multiplier.</summary>
    private static void ReadRegion(string region, out string terrain, out float mult)
    {
        terrain = "Grassland";
        mult = 1f;
        using var file = FileAccess.Open($"res://Data/Regions/{region}.json", FileAccess.ModeFlags.Read);
        if (file == null)
            return;
        using var doc = JsonDocument.Parse(file.GetAsText());
        var root = doc.RootElement;
        if (root.TryGetProperty("enemyDifficultyMult", out var m) && m.TryGetSingle(out float mv))
            mult = mv;
        if (root.TryGetProperty("baseTerrain", out var bt) && bt.TryGetProperty("palette", out var pal))
        {
            foreach (var entry in pal.EnumerateArray())
            {
                if (entry.EnumerateObject().Count() == 1 && entry.TryGetProperty("terrainName", out var tn))
                    terrain = tn.GetString();
            }
        }
    }

    private void LaunchNext()
    {
        if (_next >= _specs.Count)
        {
            Finish();
            return;
        }
        _spec = _specs[_next];
        var def = EncounterPoolLoader.BuildDefinition(_spec.Comp, _spec.Tier, _spec.Region, _spec.Terrain, _spec.Difficulty);

        if (!Enum.TryParse<CardSchool>(_school, true, out var school))
            school = CardSchool.Elementalist;
        PlayerSession.SelectedSchool = school;
        PlayerSession.DebugCombat = true;      // the launcher's path: no campaign save, no router
        PlayerSession.DebugMode = false;       // DebugMode gives 99 mana; never in a simulation
        PlayerSession.SkipDeployment = false;
        PlayerSession.DebugAllowWithdraw = false;
        PlayerSession.DebugStopOnTriggers = false;
        PlayerSession.DebugTemplateId = null;
        PlayerSession.DebugMapEventKind = null;
        PlayerSession.DebugDeploymentId = null;
        PlayerSession.DebugObstruction = null;
        PlayerSession.DebugMapObjects = null;
        PlayerSession.DebugDisableHazardCap = false;
        PlayerSession.DebugMapSeed = _spec.Seed;
        PlayerSession.DebugWeaponOverride.Clear();
        PlayerSession.DebugStanceOverride.Clear();
        PlayerDeckSave.UseDebugDeck = false;
        var all = CompanionLoader.LoadAll();
        CompanionRoster.DebugPartyOverride = all.Where(c => _party.Contains(c.Id)).ToList();

        EncounterContextCarrier.Set(def);
        EncounterContextCarrier.SetContext(_spec.Terrain, _spec.Tier);
        GD.Seed((ulong)(_spec.Seed * 7919 + _next));

        _row = new FightSimStats.FightRow
        {
            Index = _next,
            Region = _spec.Region,
            Tier = _spec.Tier.ToString().ToLowerInvariant(),
            Composition = _spec.Composition,
            Objective = def.Objective?.Kind ?? CombatObjectiveDef.KindAnnihilate,
            School = school.ToString(),
            Party = string.Join("+", _party),
            Seed = _spec.Seed,
            Difficulty = _spec.Difficulty,
        };
        _next++;
        _cm = null;
        _completed = false;
        _enemiesNotedRound = 0;
        _loadFrames = 0;
        _lastRound = 0;
        _stage = Stage.Loading;
        GD.Print($"[FightSim] fight {_row.Index + 1}/{_specs.Count}: {_row.Region} {_row.Tier} '{_row.Composition}' seed {_row.Seed}");
        GetTree().ChangeSceneToFile(BattlefieldScene);
    }

    public override void _Process(double delta)
    {
        if (_stage == Stage.Loading)
        {
            if (++_loadFrames > 600)
            {
                GD.PrintErr("[FightSim] the battlefield never loaded; skipping the fight.");
                EndFight("Stall", "LoadFailed");
                return;
            }
            var scene = GetTree().CurrentScene;
            if (scene == null || scene.SceneFilePath != BattlefieldScene || !scene.IsNodeReady())
                return;
            _cm = FindCombatManager(scene);
            if (_cm == null)
                return;
            _cm.CombatCompleted += OnCombatCompleted;
            FightSimStats.BeginFight(_row);
            _fightClock.Restart();
            _progressClock.Restart();
            _stage = Stage.Running;
            _wait = 3;
            return;
        }
        if (_stage != Stage.Running)
            return;

        if (_completed)
        {
            EndFight(_won ? "Victory" : "Defeat", null);
            return;
        }
        if (_cm == null || !IsInstanceValid(_cm))
        {
            EndFight("Stall", "ManagerGone");
            return;
        }

        if (_cm.SimRound != _lastRound || _cm.SimPhase != _lastPhase)
        {
            _lastRound = _cm.SimRound;
            _lastPhase = _cm.SimPhase;
            _progressClock.Restart();
        }
        if (_cm.SimRound > _maxRounds)
        {
            EndFight("Timeout", "RoundCap");
            return;
        }
        if (_progressClock.Elapsed.TotalSeconds > StallSeconds)
        {
            GD.PrintErr($"[FightSim] no progress for {StallSeconds}s in phase {_cm.SimPhase}, round {_cm.SimRound}.");
            EndFight("Stall", _cm.SimPhase.ToString());
            return;
        }

        if (_wait > 0)
        {
            _wait--;
            return;
        }

        if (_cm.SimServiceInterrupts())
        {
            _progressClock.Restart();
            _wait = 2;
            return;
        }

        if (_cm.SimInDeployment)
        {
            _cm.SimEndDeployment();
            _wait = 3;
            return;
        }

        if (_cm.SimPhase == CombatManager.CombatPhase.PlayerTurn && !_cm.SimEnemyPhaseRunning)
        {
            if (_cm.SimRound != _enemiesNotedRound)
            {
                // Once per round: reinforcement waves and mid-fight spawns count too.
                _enemiesNotedRound = _cm.SimRound;
                FightSimStats.NoteEnemies(_cm.SimEnemyUnits);
            }
            if (_cm.SimStep())
            {
                _progressClock.Restart();
                _wait = 2;
            }
            else
            {
                _cm.SimEndTurn();
                _wait = 3;
            }
        }
    }

    private void OnCombatCompleted(bool won)
    {
        _completed = true;
        _won = won;
    }

    private static CombatManager FindCombatManager(Node root)
    {
        if (root is CombatManager cm)
            return cm;
        foreach (var child in root.GetChildren())
        {
            var found = FindCombatManager(child);
            if (found != null)
                return found;
        }
        return null;
    }

    private void EndFight(string result, string endKind)
    {
        if (_cm != null && IsInstanceValid(_cm))
        {
            _cm.CombatCompleted -= OnCombatCompleted;
            FightSimStats.NoteEnemies(_cm.SimEnemyUnits);
            _row.Rounds = _cm.SimRound;
            _row.EnemiesKilled = _cm.SimEnemiesKilled;
            _row.PartyDowned = _cm.SimPartyDowned;
            _row.Objective = _cm.SimObjectiveKind;
            int left = _cm.SimEnemyUnits.Count(e => e != null && IsInstanceValid(e) && e.Stats.IsAlive
                                                    && !e.IsMapObject && !e.IsStructure);
            _row.EnemiesFielded = _row.EnemiesKilled + left;
            foreach (var u in _cm.SimPlayerUnits)
            {
                if (u == null || !IsInstanceValid(u) || string.IsNullOrEmpty(u.CompanionId))
                    continue;
                _row.PartyUnits++;
                _row.PartyHealthMax += u.Stats.MaxHealth;
                _row.PartyHealthEnd += Math.Max(0, u.Stats.Health);
            }
        }
        _row.Result = result;
        _row.EndKind = endKind ?? (result == "Victory" ? "Won" : "Lost");
        _row.WallSeconds = _fightClock.Elapsed.TotalSeconds;
        FightSimStats.EndFight(result == "Victory");
        GD.Print($"[FightSim] result {_row.Result} ({_row.EndKind}) in {_row.Rounds} rounds. " +
                 $"Dealt {_row.DamageDealt}, taken {_row.DamageTaken}, {_row.EnemiesKilled}/{_row.EnemiesFielded} enemies down, " +
                 $"{_row.PartyDowned} party down, {_row.WallSeconds:0.0}s.");
        _cm = null;
        _stage = Stage.Idle;

        if (FightSimStats.Fights.Count % 10 == 0)
            FightSimStats.Write(_outDir);   // partial results survive a crash
        LaunchNext();
    }

    private void Finish()
    {
        _stage = Stage.Done;
        Engine.TimeScale = 1;
        FightSimStats.Write(_outDir);
        GD.Print(FightSimStats.Summary());
        GD.Print($"[FightSim] done: {FightSimStats.Fights.Count} fights in {_totalClock.Elapsed.TotalMinutes:0.0} min. Wrote {_outDir}");
        GetTree().Quit(0);
    }
}
