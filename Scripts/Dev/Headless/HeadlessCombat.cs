#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// ============================================================
// HeadlessCombat.cs
//
// Purpose:        Run one isolated case through Battlefield Playtest.
// Layer:          Debug tools
// Collaborators:  GameBootstrap, CombatDebugLauncher, tools/combat_playtest
// See:            docs/headless_combat_v1.md,
//                 docs/headless_combat_addendum_v1_1_damage_and_pools.md
// ============================================================

internal sealed class CombatCase
{
    public string Map { get; set; }
    public int Seed { get; set; }
    public int Shuffle { get; set; }
    public string School { get; set; }
    public string Companion { get; set; }
    public string Roster { get; set; }
    public string Approach { get; set; }
    public float Difficulty { get; set; }
    public int RoundLimit { get; set; }
    public bool Attrition { get; set; }
    public ExpeditionOptions Expedition { get; set; }
    public int WizardStart { get; set; } = -1;
    public int CompanionStart { get; set; } = -1;
    public PoolCase Pool { get; set; }
    /// <summary>A staged check to run before the first turn: "necromancer", "elementalist", "druid", "tinker", "adept",
    /// "arcanist", "chronomancer", "seats", "set_piece" or empty.</summary>
    public string Drill { get; set; } = "";
}

// One composition from a region's encounter pools
// (docs/headless_combat_addendum_v1_1_damage_and_pools.md).
internal sealed class PoolCase
{
    public string Region { get; set; }
    public string Tier { get; set; }
    public int Entry { get; set; }
    public string Terrain { get; set; } = "Grassland";
}

internal static partial class HeadlessCombat
{
    internal static CombatCase Case { get; private set; }
    internal static bool Active => Case != null;
    internal static CombatOutcome Result { get; set; }
    internal static int Completions { get; set; }
    internal static string PoolEncounterId { get; private set; }
    private static string _directory;

    /// <summary>FA_MOMENTS: "record" saves the fight after every action, "reload" also closes and reopens it.</summary>
    internal static readonly string Moments = OS.GetEnvironment("FA_MOMENTS");

    internal static void Reopen(SceneTree tree)
    {
        SaveManager.Load(SaveManager.ActiveSlot);
        string scene = SceneMoments.Waiting ? SceneMoments.Route(tree) : null;
        if (scene == null)
            throw new InvalidOperationException("The saved scene was not found again.");
        tree.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, scene);
    }

    internal static string FirstDifference(string a, string b)
    {
        int at = 0;
        while (at < Math.Min(a.Length, b.Length) && a[at] == b[at])
            at++;
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "fa-moment-a.json"), a);
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "fa-moment-b.json"), b);
        string Around(string s) => s.Substring(Math.Max(0, at - 80), Math.Min(200, s.Length - Math.Max(0, at - 80)));
        return $"at {at}: ...{Around(a)}... became ...{Around(b)}...";
    }

    internal static void Initialize()
    {
        // Refuse a normal user profile even if the flag was passed by mistake.
        string home = OS.GetEnvironment("FA_PLAYTEST_HOME");
        if (DisplayServer.GetName() != "headless" || !Path.IsPathFullyQualified(home) ||
            !Path.GetFileName(home).StartsWith("fa-case-", StringComparison.Ordinal) ||
            !File.Exists(Path.Combine(home, "case.json")))
            throw new InvalidOperationException("Use the headless playtest runner with a fresh temporary profile.");

        string relative = Path.GetRelativePath(home, ProjectSettings.GlobalizePath("user://"));
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal) ||
            DirAccess.DirExistsAbsolute("user://saves"))
            throw new InvalidOperationException("Refusing to create a guild outside an empty test profile.");

        _directory = home;
        Case = JsonSerializer.Deserialize<CombatCase>(File.ReadAllText(Path.Combine(home, "case.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (Case == null || Case.Seed == 0 || Case.Shuffle <= 0 || Case.RoundLimit is < 1 or > 200 ||
            !(Case.Difficulty >= 0.5f && Case.Difficulty <= 3f) ||
            !Enum.GetNames<CardSchool>().Contains(Case.School) ||
            Case.Drill is not ("" or "necromancer" or "elementalist" or "druid" or "tinker" or "adept" or "arcanist" or "chronomancer" or "seats" or "set_piece") ||
            (Case.Drill is not ("" or "seats" or "set_piece") && !Case.School.Equals(Case.Drill, StringComparison.OrdinalIgnoreCase)) ||
            (Case.Approach == "close" && (Case.Map != "quarry_clear" || Case.Seed != 1)) ||
            (Case.Pool != null && (Case.Map != "pool" || Case.Approach == "close" || Case.Attrition ||
                Case.Expedition != null || !Enum.TryParse<EncounterTier>(Case.Pool.Tier, true, out _) ||
                !Enum.TryParse<OverworldHex.TerrainType>(Case.Pool.Terrain, false, out _))))
            throw new InvalidDataException("Invalid playtest configuration.");

        GD.Seed((ulong)Case.Shuffle);
        SaveManager.NewGame(1, "Playtest", Case.School);
        SaveManager.ActiveSave.Cycle.EnemyDifficultyMult = Case.Difficulty;
        if (Case.Attrition)
        {
            PlayerSession.IsOnExpedition = true;
            PlayerSession.WizardExpeditionHP = Case.WizardStart;
            CompanionRoster.EnsureRoster(SaveManager.ActiveSave);
            Companion saved = SaveManager.ActiveSave.Companions.Single(c => c.Id == Case.Companion);
            saved.ExpeditionHP = Case.CompanionStart;
        }
    }

    // Build the encounter the way the strategic map does: the region's pool
    // entry at the region's enemy multiplier, with its own recipe, objective and waves.
    internal static EncounterDefinition BuildPoolEncounter(PoolCase pool)
    {
        EncounterTier tier = Enum.Parse<EncounterTier>(pool.Tier, true);
        List<CompositionData> list = EncounterPoolLoader.GetTierList(EncounterPoolLoader.Load(pool.Region), tier);
        RegionDefinition region = RegionLoader.Load(pool.Region);
        if (list == null || region == null || pool.Entry < 0 || pool.Entry >= list.Count)
            throw new InvalidDataException($"No {pool.Tier} pool entry {pool.Entry} in region {pool.Region}.");
        EncounterDefinition def = EncounterPoolLoader.BuildDefinition(list[pool.Entry], tier, pool.Region,
            pool.Terrain, region.EnemyDifficultyMult);
        if (def.Enemies.Count != list[pool.Entry].Enemies.Count)
            throw new InvalidDataException($"Unresolved enemies in pool entry {def.Id}.");
        PoolEncounterId = def.Id;
        return def;
    }

    internal static void Finish(SceneTree tree, object report)
    {
        File.WriteAllText(Path.Combine(_directory, "report.json"), JsonSerializer.Serialize(report));
        tree.Quit();
    }

    internal static void Fail(SceneTree tree, Exception error)
    {
        GD.PrintErr("PLAYTEST FAILED ", error.ToString());
        tree.Quit(1);
    }
}

public partial class CombatDebugLauncher
{
    internal static void StartHeadless(Node host)
    {
        try
        {
            HeadlessCombat.Initialize();
            if (HeadlessCombat.OnCampaign)
            {
                HeadlessCombat.PlayCampaign(host);
                return;
            }
            Toggle(host);
            Callable.From(() =>
            {
                try
                {
                    _instance.LaunchHeadless(HeadlessCombat.Case);
                }
                catch (Exception error)
                {
                    HeadlessCombat.Fail(host.GetTree(), error);
                }
            }).CallDeferred();
        }
        catch (Exception error)
        {
            HeadlessCombat.Fail(host.GetTree(), error);
        }
    }

    private void LaunchHeadless(CombatCase test)
    {
        EncounterDefinition pool = test.Pool == null ? null : HeadlessCombat.BuildPoolEncounter(test.Pool);
        if ((pool == null && EncounterDirector.DebugTemplate(test.Map) == null) ||
            !_allyChecks.Any(entry => entry.comp.Id == test.Companion))
            throw new InvalidDataException("Unknown combat template or companion.");

        _shuffleSpin.Value = test.Shuffle;
        _schoolOpt.Select(_schoolOpt.GetItemIndex((int)Enum.Parse<CardSchool>(test.School)));
        foreach (var entry in _allyChecks)
            entry.chk.ButtonPressed = entry.comp.Id == test.Companion;
        _skipDeployChk.ButtonPressed = true;
        if (test.Attrition)
            _allyChecks.Single(entry => entry.comp.Id == test.Companion).comp.ExpeditionHP = test.CompanionStart;
        LaunchTemplate(pool == null ? test.Map : EncounterDirector.DebugNone, test.Seed);
        // The launcher has set the session and started the scene change. A pool case
        // swaps in the region's own encounter before the battlefield reads it.
        if (pool != null && _instance == null)
        {
            EncounterContextCarrier.Set(pool);
            EncounterContextCarrier.SetContext(test.Pool.Terrain, pool.Tier);
        }
        // NewGame seeded this isolated guild with the requested starter deck.
        // The debug editor infers a different school from an Adept's ally cards.
        PlayerDeckSave.UseDebugDeck = false;
        if (_instance != null)
            throw new InvalidDataException($"Launcher rejected this setup. {_status.Text}");
    }
}
#endif
