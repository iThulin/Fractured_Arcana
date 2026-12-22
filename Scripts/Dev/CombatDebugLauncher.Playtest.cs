using Godot;
using System;
using System.Collections.Generic;

// Battlefield Playtest Alpha. Settings live only for this process.
// The existing form snapshot includes party, loadouts and injected waves.
public partial class CombatDebugLauncher
{
    private static readonly (string template, int seed)[] Circuit =
    {
        ("quarry_clear", 1), ("village_square", 9), ("mountain_pass", 2),
        ("siege_battery", 1), ("oldgrowth_capture", 2), ("marsh_ferry", 1),
        ("abbey_relic", 1), ("harbour_raid", 1), ("observatory_ritual", 1),
        ("observatory_crossing", 1), ("abbey_ritual", 1), ("village_push", 12),
    };

    // These share the same cut of ground, including the order of layout variants.
    internal static readonly (string a, string b)[] Comparisons =
    {
        ("village_square", "village_capture"), ("mountain_pass", "pass_capture"),
        ("oldgrowth_shrine", "oldgrowth_capture"), ("abbey_stores", "abbey_ritual"),
        ("observatory_ring", "observatory_ritual"), ("quarry_rim", "quarry_clear"),
    };

    private static List<(char kind, double value)> _launchSnapshot;
    private static string _lastTemplate = "";
    private static string _lastReport = "";
    private static int _lastSeed;
    private static int _nextTest;
    private Label _playtestStatus;
    private SpinBox _shuffleSpin;
    internal static int WizardShuffle { get; private set; }

    internal static void RecordOpening(string template, int seed, string layout, string opening)
    {
        _lastTemplate = template;
        _lastSeed = seed;
        _lastReport = $"{template}   ·   {layout}   ·   Seed {seed}   ·   Shuffle {WizardShuffle}\n{opening}";
        int index = Array.FindIndex(Circuit, item => item.template == template && item.seed == seed);
        if (index >= 0)
            _nextTest = (index + 1) % Circuit.Length;
    }

    internal static void RecordResult(CombatOutcome outcome, int played, int moves, string progress)
    {
#if DEBUG
        if (HeadlessCombat.Active)
            HeadlessCombat.Result = outcome;
#endif
        if (_lastReport.Length == 0)
            return;
        string reason = outcome.EndKind switch
        {
            CombatEndKind.Objective => "Objective met",
            CombatEndKind.ObjectiveLost => "Objective failed",
            CombatEndKind.Annihilated => "All enemies down",
            CombatEndKind.PartyDown => "Party down",
            _ => "Withdrew",
        };
        if (outcome.CargoGold > 0)
            reason += $" · +{outcome.CargoGold} gold in campaign";
        _lastReport += $"\n{outcome.Result} · {reason} · Round {played} · {moves} {(moves == 1 ? "move" : "moves")}" +
            $"\n{outcome.EnemiesKilled}/{outcome.EnemiesFielded} enemies down · {outcome.PartyDowned} companions down" +
            $"\n{progress}";
    }

    private void LaunchError(string message)
    {
        _playtestStatus.Text = _status.Text = message;
        _playtestStatus.AddThemeColorOverride("font_color", UITheme.Danger);
        _status.AddThemeColorOverride("font_color", UITheme.Danger);
    }

    private void AddPlaytestTools(VBoxContainer form)
    {
        AddSectionLabel(form, "Battlefield Playtest Alpha");
        _playtestStatus = MakeLabel(_lastReport.Length > 0 ? _lastReport :
            "Maps use fixed seeds. Keep the same deck and shuffle to repeat your hand. Siege adds a runner to the default roster.", 0);
        _playtestStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        form.AddChild(_playtestStatus);

        void ActionButton(Container row, string caption, Action action)
        {
            var button = new Button { Text = caption, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            UITheme.ApplyButtonStyle(button, isPrimary: false);
            button.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            button.Pressed += action;
            row.AddChild(button);
        }

        if (_launchSnapshot != null && !string.IsNullOrEmpty(_lastTemplate))
        {
            var row = new HBoxContainer();
            form.AddChild(row);
            ActionButton(row, "Replay setup", () => Replay(_lastTemplate, _lastSeed));
            ActionButton(row, "New seed", () => Replay(_lastTemplate, 0));
            foreach (var (a, b) in Comparisons)
            {
                if (a != _lastTemplate && b != _lastTemplate)
                    continue;
                string other = a == _lastTemplate ? b : a;
                ActionButton(form, $"Same ground · {EncounterDirector.DebugTemplate(other)?.DisplayName ?? other}",
                    () => Replay(other, _lastSeed));
                break;
            }
        }

        _shuffleSpin = AddSpin(form, "Wizard shuffle (0 rolls)", 0, int.MaxValue, 1, 11);
        var test = Circuit[_nextTest];
        string name = EncounterDirector.DebugTemplate(test.template)?.DisplayName ?? test.template;
        ActionButton(form, $"Play {_nextTest + 1}/{Circuit.Length} · {name}", () =>
        {
            _forceRecipeOpt.Selected = _forceDeploymentOpt.Selected = _obstructionOpt.Selected = 0;
            _mapEventKindOpt.Selected = 0;
            _noHazardCapChk.ButtonPressed = false;
            _wavesChk.ButtonPressed = false;
            foreach (var spin in _mapObjectSpins.Values)
                spin.Value = 0;
            LaunchTemplate(test.template, test.seed);
        });
        var hint = MakeLabel("O cycles objectives. F returns to your unit. Toggle F4 for paths, F5 for height, F6 for sight or F7 for enemies.", 0);
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        form.AddChild(hint);
        form.AddChild(new HSeparator());
        AddDemonstrationTools(form);   // phase 5: the six enemy demonstrations (CombatDebugLauncher.Demonstrations.cs)
        form.AddChild(new HSeparator());
    }

    private void Replay(string template, int seed)
    {
        _savedForm = _launchSnapshot;
        RestoreForm();
        LaunchTemplate(template, seed, _lastCircuitLaunch);
    }

    private bool _circuitLaunch;
    private static bool _lastCircuitLaunch;

    private void LaunchTemplate(string template, int seed, bool circuit = true)
    {
        for (int i = 0; i < _templateOpt.ItemCount; i++)
        {
            if (_templateOpt.GetItemText(i) != template)
                continue;
            _templateOpt.Selected = i;
            _mapSeedSpin.Value = seed;
            foreach (var box in new[] { _surviveChk, _protectChk, _slayChk, _reachChk, _destroyChk, _seizeChk })
                box.ButtonPressed = false;
            _circuitLaunch = circuit;
            try
            {
                OnLaunch();
            }
            finally
            {
                _circuitLaunch = false;
            }
            return;
        }
        LaunchError($"Template {template} is unavailable.");
    }
}
