using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusRecovery.cs
//
// Purpose:        The way back for an academy that cannot pay for one.
//                 A recovery fight takes 40 materials off a ruin's price.
//                 A cleansing fight lifts an overrun hall's ground one
//                 step. Each can be fought once a moon, at home, and
//                 only while the ordinary way costs more than the guild
//                 has. Both keep one person alive for four rounds.
//
//                 Nothing is paid out and no project is proved. The
//                 fight is marked in the save while it runs, so one that
//                 never came back is simply offered again.
// Layer:          Systems (campus)
// Collaborators:  CampusConstruction.cs (the ruin's price),
//                 CampusBlight.cs (LiftOneStep), CycleState.CampusFight,
//                 EncounterRouter, StrategicView.CampusServices.cs (the
//                 return), CampusRecoverySection.cs (the buttons)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>Recovery and cleansing fights (see the file header).</summary>
public static class CampusRecovery
{
    public const string Recover = "recover";
    public const string Cleanse = "cleanse";
    public const int MaterialsPerFight = 40;
    public const int Rounds = 4;
    public const string MasonId = "campus_mason";
    public const string CleanserId = "campus_cleanser";

    private static int Moon(GuildSaveData save) => save.Cycle.Calendar?.CurrentLunation ?? 1;

    /// <summary>Is the fight something to offer for this building at all: its ruin or its overrun ground,
    /// with the ordinary way out of reach.</summary>
    public static bool Offered(GuildSaveData save, string kind, string buildingId)
    {
        var b = CampusBuildings.Find(save, buildingId);
        if (save?.Cycle == null || b == null)
        {
            return false;
        }
        if (kind == Recover)
        {
            return b.RuinedAtTier > 0 && save.BuildMaterials < CampusConstruction.RebuildCost(b);
        }
        return Overrun(b) && !save.Buildings.Any(x => Overrun(x) && CampusBlight.CannotCleanseReason(save, x) == null);
    }

    private static bool Overrun(BuildingSaveData b)
        => b != null && b.Tier > 0 && b.IsPlaced && b.BlightLevel >= CampusBlight.MaxLevel;

    /// <summary>Why an offered fight cannot be fought now, or null when it can.</summary>
    public static string CannotFightReason(GuildSaveData save, string kind, string buildingId)
    {
        if (!Offered(save, kind, buildingId))
        {
            return "Not needed.";
        }
        int used = kind == Recover ? save.Cycle.RecoveryMoon : save.Cycle.CleansingMoon;
        return used == Moon(save) ? "You have already fought one this moon. Come back after the next new moon." : null;
    }

    /// <summary>What the button says, and what the fight is for.</summary>
    public static (string button, string text) Words(GuildSaveData save, string kind, string buildingId)
    {
        var b = CampusBuildings.Find(save, buildingId);
        string goal = $"Keep one person alive for {Rounds} rounds, or beat every enemy sooner. You get no other reward, and losing spends no Anchor. Win or lose, it is your one such fight this moon.";
        if (kind == Recover)
        {
            int off = System.Math.Min(MaterialsPerFight, CampusConstruction.RebuildCost(b));
            return ($"Fight to recover {off} materials",
                    $"You cannot afford to rebuild {b.Name}. Win a fight at home to take {off} materials off its price. {goal}");
        }
        return ("Fight to cleanse one step",
                $"{b.Name} is overrun and does not work, and you cannot afford to cleanse it. Win a fight at home to cleanse its ground by one step, which reopens it. {goal}");
    }

    /// <summary>The fight itself: the home ground's ordinary enemies, and one person to keep alive.</summary>
    public static EncounterDefinition Fight(GuildSaveData save, string kind)
    {
        string kingdom = save.Cycle.World?.Settlements?.Find(s => s?.IsGuildHome == true)?.KingdomId ?? "";
        string region = save.Cycle.Kingdoms?.GetValueOrDefault(kingdom)?.TemplateRegionId ?? "";
        var def = EncounterPoolLoader.Pick(region, EncounterTier.Skirmish, kind == Recover ? "Ruins" : "Grassland",
                                           CampaignEscalation.CombatDifficultyMult(save.Cycle));
        def.Objective = new CombatObjectiveDef
        {
            Kind = CombatObjectiveDef.KindProtect,
            WardUnitId = kind == Recover ? MasonId : CleanserId,
            Rounds = Rounds,
            Description = kind == Recover ? "Keep the mason alive" : "Keep the cleanser alive",
        };
        def.Waves.Clear();
        return def;
    }

    /// <summary>Start the fight from the city view, to come back to it. False when it cannot start.</summary>
    public static bool Launch(SceneTree tree, GuildSaveData save, string kind, string buildingId)
    {
        if (tree == null || PlayerSession.IsOnExpedition || CannotFightReason(save, kind, buildingId) != null)
        {
            return false;
        }
        var router = EncounterRouter.Ensure(tree);
        var def = Fight(save, kind);
        if (router == null || def.Enemies.Count == 0)
        {
            GD.PushError($"[CampusRecovery] The {kind} fight could not start.");
            return false;
        }
        save.Cycle.CampusFight = $"{kind}|{buildingId}";
        SaveManager.MarkDirty();
        PlayerSession.ExpeditionRunKind = ExpeditionRunKind.Castle;   // the party that is at home
        PlayerSession.ExpeditionFieldPartyId = "";
        PlayerSession.StartInCityOnOpen = true;
        router.BeginFight(def, PrologueDirector.StrategicScenePath);
        router.ForTheCampus = true;   // no spoils, no card and no Anchor: the win is the pay
        string name = CampusBuildings.Find(save, buildingId).Name;
        router.EnterFight(tree, name, kind == Recover ? "Scavengers are at the ruin. Keep the mason alive." : "The corruption fights back. Keep the cleanser alive.");
        return true;
    }

    /// <summary>What the last fight came back with, as a line to show. Null when none is waiting. A mark
    /// with nothing coming back is a fight that was closed: it is dropped, and the moon is not used.</summary>
    public static string ConsumeReturn(GuildSaveData save)
    {
        if (save?.Cycle?.CampusFight is not { Length: > 0 } mark)
        {
            return null;
        }
        save.Cycle.CampusFight = "";
        SaveManager.MarkDirty();
        if (!EncounterRouter.TakeReturn(PrologueDirector.StrategicScenePath, out var router))
        {
            return null;
        }
        string line = Settle(save, mark, router.CombatWon);
        SaveManager.SaveIfDirty();
        return line;
    }

    /// <summary>Apply one finished fight and use up the moon.</summary>
    public static string Settle(GuildSaveData save, string mark, bool won)
    {
        string[] f = mark.Split('|');
        var b = f.Length == 2 ? CampusBuildings.Find(save, f[1]) : null;
        if (b == null)
        {
            return "";
        }
        if (f[0] == Recover)
        {
            save.Cycle.RecoveryMoon = Moon(save);
        }
        else
        {
            save.Cycle.CleansingMoon = Moon(save);
        }
        SaveManager.MarkDirty();
        if (!won)
        {
            return $"You lost the fight for {b.Name}. Nothing changes. You can try again after the next new moon.";
        }
        if (f[0] == Cleanse)
        {
            return CampusBlight.LiftOneStep(save, b) + $" {b.Name} works again.";
        }
        int off = b.RuinedAtTier > 0 ? System.Math.Min(MaterialsPerFight, CampusConstruction.RebuildCost(b)) : 0;
        b.RecoveryPaid += off;
        return $"You recovered {off} materials' worth of {b.Name}. Rebuilding it now costs {CampusConstruction.RebuildCost(b)} materials.";
    }
}
