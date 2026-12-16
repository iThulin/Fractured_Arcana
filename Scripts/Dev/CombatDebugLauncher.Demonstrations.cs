using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CombatDebugLauncher.Demonstrations.cs
// Phase 5 of docs/enemy_combat_integration_v1.md (2026-12-16):
// the six demonstration encounters, one button each.
//
// Each is a fixed roster on a fixed template and map seed, played
// with whatever party the form has selected. They are the plan's
// first production gate: play these before building more enemies.
//
// The plan named six battlefields that do not exist as such. Each
// encounter runs on the nearest place that does:
//   Broken Courtyard     the village square, the abbey cloister
//   Narrow Crossing      the mountain pass
//   Ruined Terrace       the quarry rim
//   Fortified Approach   the pass, held as a chokepoint
//   Open Field           the village market, for its straight streets
//
// Two rosters differ from the plan. The Quarry gains a Soldier, and no
// encounter uses the Siege Battery: every template asks for at least
// three enemies and that one for four.
//
// Layer:          Dev tools (debug launcher)
// Collaborators:  CombatDebugLauncher.Playtest.cs (AddPlaytestTools,
//                 LaunchTemplate), EncounterComplexity, UnitRegistry
// ============================================================
public partial class CombatDebugLauncher
{
    private static readonly (string name, string lesson, string template, int seed, (string unit, int count)[] roster)[] Demonstrations =
    {
        ("The Bombardment", "Cover has limits", "village_square", 9,
            new[] { ("caster_ember_adept", 1), ("generic_soldier", 2) }),
        ("The Household Guard", "Break protection", "mountain_pass", 2,
            new[] { ("generic_defender", 1), ("generic_ranger", 1), ("generic_soldier", 1) }),
        ("The Baron's Hunt", "Use the charge lanes", "village_capture", 9,
            new[] { ("downs_lancer", 2), ("generic_soldier", 1) }),
        ("The Quarry", "Respect displacement", "quarry_rim", 1,
            new[] { ("generic_brute", 1), ("generic_ranger", 1), ("generic_soldier", 1) }),
        ("The Burning Line", "Break a formation", "pass_capture", 2,
            new[] { ("generic_defender", 1), ("caster_ember_adept", 1), ("generic_brute", 1) }),
        ("The Royal Procession", "Manage overlapping threats", "abbey_procession", 1,
            new[] { ("generic_defender", 1), ("downs_lancer", 1), ("caster_ember_adept", 1), ("generic_soldier", 1) }),
    };

    /// <summary>From AddPlaytestTools: the six buttons, each with its roster's complexity.</summary>
    private void AddDemonstrationTools(VBoxContainer form)
    {
        AddSectionLabel(form, "Enemy demonstrations (phase 5 gate)");
        foreach (var demo in Demonstrations)
        {
            var ids = new List<string>();
            foreach (var (unit, count) in demo.roster)
            {
                for (int i = 0; i < count; i++)
                    ids.Add(unit);
            }
            string complexity = EncounterComplexity.Describe(EncounterComplexity.Total(ids), EncounterTier.Battle);

            var button = new Button
            {
                Text = $"{demo.name} · {demo.lesson}",
                TooltipText = $"{RosterText(demo.roster)}\n{complexity}\nTemplate {demo.template}, seed {demo.seed}.",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            UITheme.ApplyButtonStyle(button, isPrimary: false);
            button.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            var chosen = demo;
            button.Pressed += () => LaunchDemonstration(chosen.name, chosen.template, chosen.seed, chosen.roster);
            form.AddChild(button);

            var line = MakeLabel($"{RosterText(demo.roster)}   ·   {complexity}", 0);
            line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            form.AddChild(line);
        }
    }

    private static string RosterText((string unit, int count)[] roster)
    {
        var parts = new List<string>();
        foreach (var (unit, count) in roster)
        {
            string label = UnitRegistry.Get(unit)?.ThreatLabel ?? unit;
            parts.Add(count > 1 ? $"{count} × {label}" : label);
        }
        return string.Join(", ", parts);
    }

    private void LaunchDemonstration(string name, string template, int seed, (string unit, int count)[] roster)
    {
        foreach (var (unit, _) in roster)
        {
            if (!_enemySpins.ContainsKey(unit))
            {
                LaunchError($"{name}: the unit {unit} is not in the launcher's roster.");
                return;
            }
        }

        foreach (var spin in _enemySpins.Values)
            spin.Value = 0;
        foreach (var (unit, count) in roster)
            _enemySpins[unit].Value = count;

        _tierOpt.Selected = (int)EncounterTier.Battle;
        _forceRecipeOpt.Selected = _forceDeploymentOpt.Selected = _obstructionOpt.Selected = 0;
        _mapEventKindOpt.Selected = 0;
        _noHazardCapChk.ButtonPressed = false;
        _wavesChk.ButtonPressed = false;
        foreach (var spin in _mapObjectSpins.Values)
            spin.Value = 0;

        GD.Print($"[Demonstration] {name}: {RosterText(roster)} on {template}, seed {seed}.");
        LaunchTemplate(template, seed);
    }
}
