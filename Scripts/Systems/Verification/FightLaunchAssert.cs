using Godot;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

// ============================================================
// FightLaunchAssert.cs
//
// Purpose:        Checks EncounterRouter's shared launch and return. Every
//                 field on the router is filled with something an earlier
//                 fight could have left, and BeginFight has to clear it. A
//                 new field therefore fails here until BeginFight clears it
//                 or it is listed in KeptAcrossFights with the reason.
//                 Writes nothing to disk.
// Layer:          Verification
// Collaborators:  EncounterRouter.cs, SaveFileAssert.cs (runs it, for
//                 --verify-saves and "Assert Round-Trips")
// ============================================================

public static class FightLaunchAssert
{
    private const string Scene = "res://assert_scene.tscn";

    /// <summary>Fields BeginFight leaves alone on purpose.</summary>
    private static readonly HashSet<string> KeptAcrossFights = new()
    {
        // Where the scenes are.
        "CombatScenePath", "OverworldScenePath",
        // The expedition's own numbers and patrols, written by LeaveForEncounter just before.
        "SavedStepsRemaining", "SavedCurrentHP", "SavedGoldEarned", "SavedEncountersWon",
        "SavedSplinterEarned", "SavedMaterialEarned", "SavedSuppliesEarned", "SavedPartyCoord",
        "SavedCombatHexCoord", "SavedPatrolPositions", "SavedPatrolCooldowns", "SavedRunSeed", "HasSavedSeed",
        // The last fight's result: the next fight writes over it, and nobody reads it before then.
        "CombatWon", "GoldReward", "DamageTaken", "SplinterReward", "MaterialReward", "WizardFieldedThisFight",
        "LastOutcome", "LastWizardHealth", "LastWizardMaxHealth", "FallenEnemyUnitIds",
    };

    public static bool AssertAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== FIGHT LAUNCH ASSERTIONS ===");
        bool ok = true;
        void Check(string what, bool pass)
        {
            ok &= pass;
            sb.AppendLine($"  {(pass ? "PASS" : "FAIL")}  {what}");
        }

        var heldEncounter = EncounterContextCarrier.Current;
        string heldTerrain = EncounterContextCarrier.SourceTerrain;
        var heldTier = EncounterContextCarrier.Tier;
        var heldNeighbors = EncounterContextCarrier.NeighborTerrains;

        var def = new EncounterDefinition { Tier = EncounterTier.Siege, TerrainType = "Plains" };
        var clean = new EncounterRouter();
        var used = new EncounterRouter();
        clean.BeginFight(def, Scene);
        Dirty(used);
        used.BeginFight(def, Scene);
        foreach (var (name, left, right) in Compare(clean, used))
        {
            Check($"BeginFight clears {name} (left {right}, expected {left})", false);
        }
        Check("BeginFight sets the return scene, the tier and the encounter",
              used.ReturnSceneOverride == Scene && used.CurrentTier == EncounterTier.Siege
              && EncounterContextCarrier.Current == def && EncounterContextCarrier.SourceTerrain == "Plains");

        used.GoldReward = 5;
        used.SplinterReward = 6;
        used.MaterialReward = 7;
        var save = new GuildSaveData { Gold = 1, ArcaneSplinters = 1, BuildMaterials = 1 };
        used.PayInto(save);
        Check("PayInto pays gold, splinters and materials",
              save.Gold == 6 && save.ArcaneSplinters == 7 && save.BuildMaterials == 8);

        clean.Free();
        used.Free();
        EncounterContextCarrier.Set(heldEncounter);
        EncounterContextCarrier.SetContext(heldTerrain, heldTier, heldNeighbors);
        sb.AppendLine(ok ? "RESULT: ALL PASSED." : "RESULT: FAILED.");
        GD.Print(sb.ToString());
        return ok;
    }

    private static IEnumerable<MemberInfo> OwnMembers()
    {
        const BindingFlags Own = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var f in typeof(EncounterRouter).GetFields(Own))
        {
            if (!KeptAcrossFights.Contains(f.Name))
            {
                yield return f;
            }
        }
        foreach (var p in typeof(EncounterRouter).GetProperties(Own))
        {
            if (p.SetMethod != null && p.SetMethod.IsPublic && !KeptAcrossFights.Contains(p.Name))
            {
                yield return p;
            }
        }
    }

    private static void Dirty(EncounterRouter router)
    {
        foreach (var m in OwnMembers())
        {
            object now = Read(m, router);
            object left = m is FieldInfo field ? Leftover(field.FieldType, now) : Leftover(((PropertyInfo)m).PropertyType, now);
            if (m is FieldInfo f)
            {
                f.SetValue(router, left);
            }
            else
            {
                ((PropertyInfo)m).SetValue(router, left);
            }
        }
    }

    private static object Leftover(System.Type type, object now)
    {
        if (type == typeof(bool)) { return !(bool)now; }
        if (type == typeof(string)) { return "left_over"; }
        if (type == typeof(int)) { return 99; }
        if (type == typeof(float)) { return 99f; }
        if (type.IsEnum) { return System.Enum.GetValues(type).GetValue(System.Enum.GetValues(type).Length - 1); }
        if (type == typeof(Dictionary<string, int>)) { return new Dictionary<string, int> { ["left_over"] = 1 }; }
        return System.Activator.CreateInstance(type);
    }

    private static object Read(MemberInfo m, EncounterRouter router) =>
        m is FieldInfo f ? f.GetValue(router) : ((PropertyInfo)m).GetValue(router);

    private static IEnumerable<(string Name, string Left, string Right)> Compare(EncounterRouter a, EncounterRouter b)
    {
        foreach (var m in OwnMembers())
        {
            object left = Read(m, a);
            object right = Read(m, b);
            bool same = left is Dictionary<string, int> x && right is Dictionary<string, int> y
                ? x.Count == y.Count
                : Equals(left, right);
            if (!same)
            {
                yield return (m.Name, left?.ToString() ?? "null", right?.ToString() ?? "null");
            }
        }
    }
}
