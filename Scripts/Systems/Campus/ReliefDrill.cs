using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

// ============================================================
// ReliefDrill.cs
//
// Purpose:        The Training Grounds' relief drill: two martials, two
//                 soldiers, two marked tiles and two rounds. One martial
//                 ends round 1 on a mark, and the other ends round 2 on
//                 the same one while the first still stands somewhere
//                 else. Passing it proves the Drilling Yard.
//
//                 It is practice. The martials are copies of the
//                 guild's own (loaned ones make up the number), so
//                 nothing that happens to them is kept, and the fight
//                 pays nothing, takes no time and can be run again.
// Layer:          System (static)
// Collaborators:  PrologueDirector.LaunchDrill (the scripted fight),
//                 CombatManager.ReliefDrill.cs (the marks and the two
//                 checks), PlayerSession.ScriptedParty,
//                 CampusProjects.cs (the proof),
//                 CampusProjectCard.cs (the button),
//                 StrategicView.CampusProjects.cs (the return)
// See:            docs/eternal_academy_v1.md section 7
// ============================================================

/// <summary>Launches the relief drill and settles its return (see the file header).</summary>
public static class ReliefDrill
{
    public const string FightId = "campus_relief_drill";
    public const string ProjectId = "training_grounds_2";
    public const int Rounds = 2;
    private const string CopyPrefix = "drill_";

    /// <summary>A drill was started and its return is still to come. Kept here because the city view
    /// clears the router's script before it looks for returns.</summary>
    private static bool _out;

    /// <summary>Drop a drill that will not come back (SessionReset).</summary>
    public static void Forget() => _out = false;

    /// <summary>True in the drill's own fight.</summary>
    public static bool Running => EncounterRouter.Instance?.ScriptedFightId == FightId;

    /// <summary>Two martials for the drill: the guild's own first, then loaned ones. Copies, under ids
    /// the save does not hold, at full health and with the stances they know.</summary>
    public static List<Companion> Pair(GuildSaveData save)
    {
        static bool Martial(Companion c) => c != null && c.UnitClass is "Fighter" or "Ranger";

        var chosen = new List<Companion>();
        chosen.AddRange((save?.Companions ?? new List<Companion>())
            .Where(c => Martial(c) && c.IsRecruited && !c.IsPermadead && !c.HasLeftGuild)
            .OrderBy(c => c.UnitClass, StringComparer.Ordinal).ThenBy(c => c.Id, StringComparer.Ordinal).Take(2));
        // A loaned martial is a melee one: the drill is about standing on a tile.
        foreach (var c in CompanionLoader.LoadAll().Where(c => Martial(c) && c.UnitClass == "Fighter")
                     .OrderByDescending(c => c.BaseHP).ThenBy(c => c.Id, StringComparer.Ordinal))
        {
            if (chosen.Count >= 2)
            {
                break;
            }
            if (!chosen.Exists(x => x.Id == c.Id))
            {
                chosen.Add(c);
            }
        }

        var pair = new List<Companion>();
        foreach (var c in chosen)
        {
            var copy = JsonSerializer.Deserialize<Companion>(
                JsonSerializer.Serialize(c, SaveManager.JsonOptions), SaveManager.JsonOptions);
            copy.Id = CopyPrefix + c.Id;
            copy.ExpeditionHP = -1;
            copy.InjuredLunationsRemaining = 0;
            copy.ContributedCardIds = new List<string>();
            pair.Add(copy);
        }
        return pair;
    }

    /// <summary>Start the drill from the city view, to come back to it. False when it cannot start.</summary>
    public static bool Launch(SceneTree tree, GuildSaveData save)
    {
        if (tree == null || save == null || PlayerSession.IsOnExpedition)
        {
            return false;
        }
        if (!PrologueDirector.LaunchDrill(tree, FightId, save, PrologueDirector.StrategicScenePath, Pair(save)))
        {
            GD.PushError("[ReliefDrill] The drill could not start.");
            return false;
        }
        _out = true;
        PlayerSession.StartInCityOnOpen = true;
        return true;
    }

    /// <summary>What the drill came back with.</summary>
    public readonly record struct Outcome(bool Passed, string Text);

    /// <summary>Consume the drill's return, and prove the project on a first pass. Null when no drill is
    /// waiting on the router.</summary>
    public static Outcome? ConsumeReturn()
    {
        if (!_out || !EncounterRouter.IsReturningTo(PrologueDirector.StrategicScenePath))
        {
            return null;
        }
        _out = false;
        bool passed = EncounterRouter.Instance.CombatWon;
        EncounterRouter.Instance.DropReturn();   // practice: its kills count nowhere
        PrologueDirector.ClearScriptedSession();
        if (!passed)
        {
            return new Outcome(false, "You did not pass the relief drill. Nothing is lost, and you can run it again now.");
        }
        string line = CampusProjects.SettleRoute(SaveManager.ActiveSave, ProjectId, "drill", "relief_drill");
        SaveManager.SaveIfDirty();
        return new Outcome(true, line ?? "You passed the relief drill again. It is already counted.");
    }

    // ── The two checks ───────────────────────────────────────────────────

    /// <summary>Who stands on a mark at the end of round 1. Empty means the drill has failed.</summary>
    public static Dictionary<Vector2I, string> FirstWatch(IEnumerable<Vector2I> marks, IReadOnlyDictionary<string, Vector2I> standing)
    {
        var watch = new Dictionary<Vector2I, string>();
        foreach (var mark in marks)
        {
            foreach (var (id, at) in standing)
            {
                if (at == mark)
                {
                    watch[mark] = id;
                }
            }
        }
        return watch;
    }

    /// <summary>True when, on some mark held at the end of round 1, a different martial stands at the end
    /// of round 2 and the one who held it is still conscious.</summary>
    public static bool Relieved(IReadOnlyDictionary<Vector2I, string> watch, IReadOnlyDictionary<string, Vector2I> standing)
    {
        foreach (var (mark, first) in watch)
        {
            if (!standing.ContainsKey(first))
            {
                continue;
            }
            foreach (var (id, at) in standing)
            {
                if (at == mark && id != first)
                {
                    return true;
                }
            }
        }
        return false;
    }
}
