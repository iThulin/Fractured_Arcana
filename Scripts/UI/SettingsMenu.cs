using Godot;

// ============================================================
// SettingsMenu.cs
//
// Purpose:        Settings overlay controller: resolution, window
//                 mode, vsync, UI scale, master volume. Reads
//                 current values from SettingsManager and pushes
//                 changes back to it. Uses FindChild() instead of
//                 hardcoded NodePath strings so scene-tree nesting
//                 changes don't break it.
// Layer:          UI
// Collaborators:  SettingsManager.cs (state + persistence),
//                 PauseMenu.cs (hosts this inline when opened
//                 from pause)
// See:            (none)
// ============================================================

/// <summary>Settings overlay controller. Two-way binds the visible widgets to <see cref="SettingsManager"/>. <see cref="ReturnScenePath"/> controls back-button behaviour: empty string or the inline sentinel means "QueueFree self", otherwise change scene.</summary>
public partial class SettingsMenu : Control
{
    /// <summary>Optional: scene to return to when Back is pressed. If empty, hides the menu.</summary>
    [Export] public string ReturnScenePath = "";

    private OptionButton _resDropdown;
    private OptionButton _modeDropdown;
    private CheckBox     _vsyncCheck;
    private HSlider      _uiScaleSlider;
    private Label        _uiScaleValue;
    private HSlider      _volumeSlider;
    private Label        _volumeValue;
    private HSlider      _effectsSlider;
    private Label        _effectsValue;
    private Button       _backButton;
    private CheckBox     _registerCommentaryCheck;
    private CheckBox     _registerExplainCheck;
    private OptionButton _graphicsDropdown;
    private CheckBox     _showFpsCheck;

    public override void _Ready()
    {
        // Find children by name (recursive). This is robust to scene-tree nesting
        // changes, much better than hardcoded NodePath strings.
        _resDropdown    = FindChild("ResolutionDropdown",  true) as OptionButton;
        _modeDropdown   = FindChild("WindowModeDropdown",  true) as OptionButton;
        _vsyncCheck     = FindChild("VSyncCheck",          true) as CheckBox;
        _uiScaleSlider  = FindChild("UIScaleSlider",       true) as HSlider;
        _uiScaleValue   = FindChild("UIScaleValue",        true) as Label;
        _volumeSlider   = FindChild("VolumeSlider",        true) as HSlider;
        _volumeValue    = FindChild("VolumeValue",         true) as Label;
        _backButton     = FindChild("BackButton",          true) as Button;

        if (_resDropdown   == null) GD.PrintErr("[SettingsMenu] ResolutionDropdown not found");
        if (_modeDropdown  == null) GD.PrintErr("[SettingsMenu] WindowModeDropdown not found");
        if (_vsyncCheck    == null) GD.PrintErr("[SettingsMenu] VSyncCheck not found");
        if (_uiScaleSlider == null) GD.PrintErr("[SettingsMenu] UIScaleSlider not found");
        if (_volumeSlider  == null) GD.PrintErr("[SettingsMenu] VolumeSlider not found");
        if (_backButton    == null) GD.PrintErr("[SettingsMenu] BackButton not found");

        BuildEffectsVolumeRow();
        BuildGraphicsRows();
        BuildRegisterRows();
        BuildDeveloperRow();   // 2026-11-05: the developer tools, in a debug build only
        PopulateResolutionDropdown();
        PopulateWindowModeDropdown();
        ReadCurrentValues();
        WireUpSignals();
    }

    // ════════════════════════════════════════════════════════════════════════
    //  Populate dropdowns
    // ════════════════════════════════════════════════════════════════════════

    // ════════════════════════════════════════════════════════════════════════
    //  The Register's toggles (built in code from the scene's own rows)
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Adds a "Register" section with the two toggles from the_register_v1 §4.
    /// Built by duplicating the scene's Audio header and VSync row, so the new rows
    /// inherit the scene's styling without a .tscn edit.</summary>
    private void BuildRegisterRows()
    {
        var vsyncRow = _vsyncCheck?.GetParent() as Control;
        var settings = vsyncRow?.GetParent() as Control;
        if (vsyncRow == null || settings == null)
        {
            GD.PrintErr("[SettingsMenu] VSync row not found, so the Register toggles are not shown.");
            return;
        }

        if (FindChild("AudioSpacer", true) is Control spacer)
            settings.AddChild(spacer.Duplicate());
        if (FindChild("AudioHeader", true) is Label headerTemplate)
        {
            var header = (Label)headerTemplate.Duplicate();
            header.Name = "RegisterHeader";
            header.Text = "Register";
            settings.AddChild(header);
        }

        _registerCommentaryCheck = AddCheckRow(settings, vsyncRow, "RegisterCommentary", "Commentary");
        _registerExplainCheck = AddCheckRow(settings, vsyncRow, "RegisterExplanations", "Explanations");
    }

    /// <summary>Adds "Effects Volume" under the master volume, as a copy of that row.</summary>
    private void BuildEffectsVolumeRow()
    {
        if (_volumeSlider?.GetParent() is not Control masterRow || masterRow.GetParent() is not Control settings)
        {
            GD.PrintErr("[SettingsMenu] Volume row not found, so the effects volume is not shown.");
            return;
        }

        var row = (Control)masterRow.Duplicate();
        row.Name = "EffectsVolumeRow";
        settings.AddChild(row);
        settings.MoveChild(row, masterRow.GetIndex() + 1);
        _effectsSlider = row.GetNode<HSlider>("VolumeSlider");
        _effectsValue = row.GetNode<Label>("VolumeValue");
        var label = row.GetNode<Label>("VolumeLabel");
        _effectsSlider.Name = "EffectsVolumeSlider";
        _effectsValue.Name = "EffectsVolumeValue";
        label.Name = "EffectsVolumeLabel";
        label.Text = "Effects Volume";
    }

    /// <summary>Adds a "Graphics" section: the quality dropdown and the frame-rate readout
    /// toggle. Built by duplicating the scene's window-mode and VSync rows, the same way
    /// the Register rows are, so there is no .tscn edit.</summary>
    private void BuildGraphicsRows()
    {
        var vsyncRow = _vsyncCheck?.GetParent() as Control;
        var modeRow = _modeDropdown?.GetParent() as Control;
        var settings = vsyncRow?.GetParent() as Control;
        if (vsyncRow == null || modeRow == null || settings == null)
        {
            GD.PrintErr("[SettingsMenu] Display rows not found, so the Graphics settings are not shown.");
            return;
        }

        if (FindChild("AudioSpacer", true) is Control spacer)
            settings.AddChild(spacer.Duplicate());
        if (FindChild("AudioHeader", true) is Label headerTemplate)
        {
            var header = (Label)headerTemplate.Duplicate();
            header.Name = "GraphicsHeader";
            header.Text = "Graphics";
            settings.AddChild(header);
        }

        var row = (Control)modeRow.Duplicate();
        row.Name = "GraphicsQualityRow";
        settings.AddChild(row);
        foreach (var child in row.GetChildren())
        {
            if (child is OptionButton dropdown)
            {
                dropdown.Name = "GraphicsQualityDropdown";
                dropdown.Clear();
                dropdown.AddItem("Performance (3D at 67% resolution)", (int)SettingsManager.GraphicsQualityLevel.Performance);
                dropdown.AddItem("Balanced (3D at 80% resolution)", (int)SettingsManager.GraphicsQualityLevel.Balanced);
                dropdown.AddItem("Quality (3D at full resolution)", (int)SettingsManager.GraphicsQualityLevel.Quality);
                _graphicsDropdown = dropdown;
            }
            else if (child is Label label)
            {
                label.Name = "GraphicsQualityLabel";
                label.Text = "Graphics quality";
            }
        }

        _showFpsCheck = AddCheckRow(settings, vsyncRow, "ShowFps", "Show frame rate (F3)");
    }

    private static CheckBox AddCheckRow(Control settings, Control template, string id, string text)
    {
        var row = (Control)template.Duplicate();
        row.Name = id + "Row";
        settings.AddChild(row);

        CheckBox check = null;
        foreach (var child in row.GetChildren())
        {
            if (child is CheckBox c)
            {
                check = c;
                c.Name = id + "Check";
            }
            else if (child is Label l)
            {
                l.Name = id + "Label";
                l.Text = text;
            }
        }
        return check;
    }

    private void PopulateResolutionDropdown()
    {
        if (_resDropdown == null) return;
        _resDropdown.Clear();
        for (int i = 0; i < SettingsManager.SupportedResolutions.Count; i++)
        {
            var r = SettingsManager.SupportedResolutions[i];
            _resDropdown.AddItem($"{r.X} × {r.Y}", i);
        }
    }

    private void PopulateWindowModeDropdown()
    {
        if (_modeDropdown == null) return;
        _modeDropdown.Clear();
        _modeDropdown.AddItem("Windowed", (int)DisplayServer.WindowMode.Windowed);
        _modeDropdown.AddItem("Borderless fullscreen", (int)DisplayServer.WindowMode.Fullscreen);
        _modeDropdown.AddItem("Exclusive fullscreen", (int)DisplayServer.WindowMode.ExclusiveFullscreen);
    }

    // ════════════════════════════════════════════════════════════════════════
    //  Sync UI to current settings
    // ════════════════════════════════════════════════════════════════════════

    private void ReadCurrentValues()
    {
        var sm = SettingsManager.Instance;
        if (sm == null)
        {
            GD.PrintErr("[SettingsMenu] SettingsManager.Instance is null. " +
                        "Did you add SettingsManager to Project Settings → Globals → Autoload?");
            return;
        }

        if (_resDropdown != null)
        {
            int resIdx = SettingsManager.SupportedResolutions.IndexOf(sm.Resolution);
            if (resIdx < 0) resIdx = 3;
            _resDropdown.Selected = resIdx;
        }

        if (_modeDropdown != null)
        {
            for (int i = 0; i < _modeDropdown.ItemCount; i++)
            {
                if (_modeDropdown.GetItemId(i) == (int)sm.WindowMode)
                {
                    _modeDropdown.Selected = i;
                    break;
                }
            }
        }

        if (_vsyncCheck    != null) _vsyncCheck.ButtonPressed = sm.VSync;
        if (_uiScaleSlider != null) _uiScaleSlider.Value      = sm.UIScale;
        if (_volumeSlider  != null) _volumeSlider.Value       = sm.MasterVolume;
        if (_effectsSlider != null) _effectsSlider.Value      = sm.EffectsVolume;
        if (_registerCommentaryCheck != null) _registerCommentaryCheck.ButtonPressed = sm.RegisterCommentary;
        if (_registerExplainCheck    != null) _registerExplainCheck.ButtonPressed    = sm.RegisterExplanations;
        if (_showFpsCheck != null) _showFpsCheck.ButtonPressed = sm.ShowFps;
        if (_graphicsDropdown != null)
        {
            for (int i = 0; i < _graphicsDropdown.ItemCount; i++)
            {
                if (_graphicsDropdown.GetItemId(i) == (int)sm.GraphicsQuality)
                {
                    _graphicsDropdown.Selected = i;
                    break;
                }
            }
        }

        RefreshResolutionRow();
        UpdateUIScaleLabel(sm.UIScale);
        ShowPercent(_volumeValue, sm.MasterVolume);
        ShowPercent(_effectsValue, sm.EffectsVolume);
    }

    // ════════════════════════════════════════════════════════════════════════
    //  Signal wiring
    // ════════════════════════════════════════════════════════════════════════

    private void WireUpSignals()
    {
        if (_resDropdown   != null) _resDropdown.ItemSelected   += OnResolutionSelected;
        if (_modeDropdown  != null) _modeDropdown.ItemSelected  += OnWindowModeSelected;
        if (_vsyncCheck    != null) _vsyncCheck.Toggled         += OnVSyncToggled;
        if (_uiScaleSlider != null) _uiScaleSlider.ValueChanged += OnUIScaleChanged;
        if (_volumeSlider  != null) _volumeSlider.ValueChanged  += OnVolumeChanged;
        if (_effectsSlider != null) _effectsSlider.ValueChanged += OnEffectsVolumeChanged;
        if (_backButton    != null) _backButton.Pressed         += OnBackPressed;
        if (_graphicsDropdown != null)
            _graphicsDropdown.ItemSelected += index => SettingsManager.Instance?.SetGraphicsQuality(
                (SettingsManager.GraphicsQualityLevel)_graphicsDropdown.GetItemId((int)index));
        if (_showFpsCheck != null)
            _showFpsCheck.Toggled += on => SettingsManager.Instance?.SetShowFps(on);
        if (_registerCommentaryCheck != null)
            _registerCommentaryCheck.Toggled += on => SettingsManager.Instance?.SetRegisterCommentary(on);
        if (_registerExplainCheck != null)
            _registerExplainCheck.Toggled += on => SettingsManager.Instance?.SetRegisterExplanations(on);
    }

    // ════════════════════════════════════════════════════════════════════════
    //  Signal handlers
    // ════════════════════════════════════════════════════════════════════════

    private void OnResolutionSelected(long index)
    {
        var res = SettingsManager.SupportedResolutions[(int)index];
        SettingsManager.Instance?.SetResolution(res);
    }

    private void OnWindowModeSelected(long index)
    {
        int id = _modeDropdown.GetItemId((int)index);
        SettingsManager.Instance?.SetWindowMode((DisplayServer.WindowMode)id);
        RefreshResolutionRow();
    }

    /// <summary>The resolution is the window's size, so it can be set only while windowed. The
    /// row's label says so when it cannot.</summary>
    private void RefreshResolutionRow()
    {
        if (_resDropdown == null)
            return;
        bool windowed = SettingsManager.Instance?.WindowMode == DisplayServer.WindowMode.Windowed;
        _resDropdown.Disabled = !windowed;
        if (_resDropdown.GetParent()?.GetNodeOrNull<Label>("ResolutionLabel") is Label label)
            label.Text = windowed ? "Resolution" : "Resolution (Windowed only)";
    }

    private void OnVSyncToggled(bool pressed)
    {
        SettingsManager.Instance?.SetVSync(pressed);
    }

    private void OnUIScaleChanged(double value)
    {
        SettingsManager.Instance?.SetUIScale((float)value);
        UpdateUIScaleLabel((float)value);
    }

    private void OnVolumeChanged(double value)
    {
        SettingsManager.Instance?.SetMasterVolume((float)value);
        ShowPercent(_volumeValue, (float)value);
        SoundManager.Play(VolumeSample);
    }

    /// <summary>Heard at the new volume each time a volume slider moves.</summary>
    private const SoundCue VolumeSample = SoundCue.Hit;

    private void OnEffectsVolumeChanged(double value)
    {
        SettingsManager.Instance?.SetEffectsVolume((float)value);
        ShowPercent(_effectsValue, (float)value);
        SoundManager.Play(VolumeSample);
    }

    private void OnBackPressed()
    {
        if (!string.IsNullOrEmpty(ReturnScenePath))
            GetTree().ChangeSceneToFile(ReturnScenePath);
        else
            QueueFree();
    }

    private void UpdateUIScaleLabel(float v)
    {
        if (_uiScaleValue != null) _uiScaleValue.Text = $"{v * 100f:0}%";
    }

    private static void ShowPercent(Label label, float v)
    {
        if (label != null) label.Text = $"{v * 100f:0}%";
    }
}
