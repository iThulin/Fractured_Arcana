using System;
using System.Collections.Generic;

// ============================================================
// EncounterTemplate.cs
//
// Purpose:        One encounter template (procedural combat stage PC1):
//                 an objective, the ground it is fought on and the
//                 pressure that comes with it, named together so a
//                 fight is one problem and not three separate rolls.
// Layer:          Data
// Collaborators:  EncounterDirector.cs (loads, picks and applies),
//                 EncounterPoolLoader.cs (ObjectiveData shape),
//                 BattlefieldRoster.cs (PressureEntry shape)
// See:            docs/procedural_combat_pc1_templates_v1.md
// ============================================================

/// <summary>One entry of Data/Encounters/encounter_templates.json.</summary>
public sealed class EncounterTemplate
{
    public const string ObstructionRoll = "roll";
    public const string ObstructionNone = "none";
    public const string ObstructionBarrier = "barrier";

    public const string PressureRoll = "roll";
    public const string PressureNone = "none";
    public const string PressureInline = "inline";

    public string Id = "";
    public string DisplayName = "";

    /// <summary>Lower-case tier names this template may be used at.</summary>
    public HashSet<string> Tiers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The mission. Built through EncounterPoolLoader.BuildObjective when
    /// the fight has none of its own.</summary>
    public ObjectiveData Objective = new();

    /// <summary>The set piece this template opens (Data/SetPieces), or empty. Only the debug
    /// launcher and the headless player use such a template: a real pick never chooses it.</summary>
    public string SetPiece = "";

    /// <summary>Recipe ids this template may be fought on.</summary>
    public List<string> Recipes = new();

    /// <summary>A deployment id to force, when the picked recipe has it. Empty = roll.</summary>
    public string Deployment = "";

    /// <summary>Overworld terrain names this template may be fought on. When not
    /// empty, this list decides the fit and the recipes need not be in a terrain
    /// pool: a template with its own purpose-built ground names where it belongs.</summary>
    public HashSet<string> Terrains = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>"roll", "none" or "barrier".</summary>
    public string Obstruction = ObstructionRoll;

    /// <summary>The obstacle kind a forced barrier is built from. Empty = the
    /// grid's default (a palisade).</summary>
    public string BarrierWall = "";

    /// <summary>"roll" (the fight rolls pressure as it always did), "none", or
    /// "inline" (Pressure below is used).</summary>
    public string PressureMode = PressureRoll;

    public BattlefieldRoster.PressureEntry Pressure = null;

    /// <summary>The opening roster must have at least this many enemies.</summary>
    public int MinEnemies = 0;

    /// <summary>When not empty, at least one enemy in the roster must have one of
    /// these behaviour keys.</summary>
    public List<string> AnyBehavior = new();

    public float Weight = 1f;
}
