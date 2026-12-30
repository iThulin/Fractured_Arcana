using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// SetPieceDefinition.cs
//
// Purpose:        What an archmage's set piece fight is made of: its
//                 ground, its three stages, who holds each, and the
//                 words the player reads. Authored data only. What
//                 happens in the fight is in CombatManager.SetPieces.cs.
// Layer:          System (data lookup)
// Collaborators:  ResolutionEncounterBuilder.cs (the overthrow),
//                 EncounterDirector.cs (the debug launcher's template),
//                 CombatManager.SetPieces.cs (runs it),
//                 Data/SetPieces/*.json
// See:            docs/archmage_set_pieces_v1.md
// ============================================================

public sealed class SetPieceStageDef
{
    public string Title = "";
    /// <summary>What the archmage says as the stage opens. Story: it never holds the only copy of a rule.</summary>
    public string Line = "";
    /// <summary>The same, when the player left nothing undone in the stage before.</summary>
    public string LineDone = "";
    /// <summary>The stage's rule in plain words.</summary>
    public string Rule = "";
    public string RuleDone = "";
    /// <summary>The short form for the objective line.</summary>
    public string Goal = "";
    /// <summary>The gate ahead opens after this many round ends whatever is done. 0 = never by itself.</summary>
    public int Rounds;
    /// <summary>Who arrives with the stage. The archmage, when present, is first.</summary>
    public List<string> Units = new();
}

/// <summary>One of stage two's three tasks: a thing to destroy, a paper to pass, or a stone to quiet.</summary>
public sealed class SetPieceTaskDef
{
    /// <summary>The unit that stands on the task's site. Empty for a paper or a stone.</summary>
    public string Unit = "";
    public string Name = "";
    /// <summary>What it does for the archmage while it is not done, in plain words. For a paper, how to pass it.</summary>
    public string Rule = "";
    /// <summary>The log's line when it is done.</summary>
    public string Broken = "";
}

public sealed class SetPieceDef
{
    /// <summary>The archmage's id.</summary>
    public string Id = "";
    public string DisplayName = "";
    public string Recipe = "";
    public string Terrain = "";
    public string ArchmageUnit = "";
    public string ArchmageName = "";
    /// <summary>The unit a named guest is (Ondria).</summary>
    public string GuestUnit = "";
    /// <summary>Names for the archmage's people, used in order once the player's own dead run out.</summary>
    public List<string> Names = new();
    /// <summary>What to do in stage two (Bram's parts, Cael's wards, Wenna's papers, Joren's stones). Where each
    /// has a place of its own, in the order of the stage's sites.
    /// Empty when the stage asks for something else (Ondria).</summary>
    public List<SetPieceTaskDef> Tasks = new();
    /// <summary>The word for a finished task: "settled", "destroyed".</summary>
    public string TaskDone = "";
    public List<SetPieceStageDef> Stages = new();
}

public static class SetPieceRegistry
{
    private const string Folder = "res://Data/SetPieces";

    /// <summary>AF-4: no more enemies than this stand at once.</summary>
    public const int MostEnemies = 8;

    /// <summary>AF-5: the strength of the archmage who leads the player's own school.</summary>
    public const float OwnSchoolStrength = 1.3f;

    private static Dictionary<string, SetPieceDef> _all;

    /// <summary>The set piece of this archmage, or null while that seat still has the old fight.</summary>
    public static SetPieceDef Get(string id)
    {
        if (_all == null)
        {
            _all = new Dictionary<string, SetPieceDef>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in JsonData.Files(Folder, "SetPiece", sorted: true))
            {
                var def = JsonData.Read<SetPieceDef>($"{Folder}/{file}", "SetPiece");
                if (def == null)
                {
                    continue;
                }
                if (def.Id.Length == 0 || def.Stages.Count != 3 || def.Stages.Exists(s => s.Units.Count == 0)
                    || !def.Stages[2].Units.Contains(def.ArchmageUnit)
                    || def.GuestUnit.Length == 0 && def.Tasks.Count != 3)
                {
                    GD.PushError($"[SetPiece] {file} needs an id, three stages with units, its archmage in the last one, and three tasks.");
                    continue;
                }
                _all[def.Id] = def;
            }
        }
        return string.IsNullOrEmpty(id) ? null : _all.GetValueOrDefault(id);
    }

    /// <summary>Turns an encounter into this set piece: its ground, and the first stage's troops.</summary>
    public static void Apply(EncounterDefinition encounter, SetPieceDef def, float strength)
    {
        encounter.SetPieceId = def.Id;
        encounter.DisplayName = def.DisplayName;
        encounter.MapRecipe = def.Recipe;
        encounter.TerrainType = def.Terrain;
        encounter.DifficultyMult = strength;
        encounter.Objective = null;
        encounter.Waves.Clear();
        encounter.Enemies.Clear();
        foreach (string unit in def.Stages[0].Units)
        {
            encounter.Enemies.Add(new EnemySlot(unit, strength));
        }
    }
}
