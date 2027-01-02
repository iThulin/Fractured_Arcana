using Godot;
using System;

// ============================================================
// HomeBuildingPanelHost.cs
//
// Purpose:        Floats a SINGLE campus panel over the live
//                 strategic/city view, so clicking a building in
//                 city view opens its menu in place (the world
//                 stays visible behind) instead of swapping to the
//                 full-screen CampusScene overlay. Closing returns
//                 to the city view, not the world map.
// Layer:          UI (strategic view)
// Collaborators:  StrategicView.cs (constructs one, from
//                 OnHomeBuildingPicked), CampusPanel.cs + the
//                 Campus*Panel bodies it hosts, CampusContext.cs
//                 (the seam it builds for the panel), UITheme.cs
// See:            claude/HANDOFF_phase2_campus_and_next.md
//                 (Immediate next step: retire the overlay)
// ============================================================

/// <summary>A CanvasLayer that hosts one <see cref="CampusPanel"/> as a right-docked card
/// over the live strategic scene. The city stays rendered behind it; the panel closes back
/// to the city view rather than the world.
///
/// <para><b>Why only some panels.</b> A floated panel is handed a <see cref="CampusContext"/>
/// built here, NOT by <c>CampusScreen</c>, so it cannot reach the shell's cycle lifecycle. The
/// panels whose context surface is fully satisfiable without that lifecycle (Guild,
/// Training, Records, Quests and the rest listed in <see cref="CanFloat"/>) float here.
/// Expedition (BeginNextCycle, EnterStrategicMap) and Council genuinely need the shell, so
/// <see cref="CanFloat"/> rejects them and StrategicView keeps routing those to the full overlay
/// until that machinery is generalized (Phase 3). Reconstructing half of it here would be a
/// parallel system that looks correct and silently drops persistence.</para></summary>
public sealed partial class HomeBuildingPanelHost : CanvasLayer
{
    /// <summary>Width of the docked panel strip, in px. Matches the Campus-tab list dock so the
    /// floated panel reads as the same surface the tab bar used to show.</summary>
    private const int CardWidth = 680;   // 560 → 680 (2026-08-19): subscreen content (disciplines table, save slots) was clipping tight

    private CampusPanelId? _panelId;  // null = no system panel (upgrade strip only)
    private string _title = "";
    private string _buildingId = "";  // non-empty → the tier/upgrade strip renders
    private Node _panelHost;          // what the panel reaches through (scene changes, dialogs)
    private Action _onClosed;         // fired on close so StrategicView returns to city view
    private CampusPanel _panel;

    // Guild screen part B2 (2026-11-05): the building's doctrines under its tier strip (the
    // Grand Hall's: the charters it holds), and for a door building its door as Enter.
    private const string GrandHallId = "grand_hall";
    private VBoxContainer _doctrineBox;
    /// <summary>The campus project that raises the next tier, or in the Grand Hall the list of them.</summary>
    private VBoxContainer _projectBox;
    private VBoxContainer _projectListBox;   // the Grand Hall's list of every open project
    private ToastManager _toasts;
    private Action _enter;
    private Action<string> _onMove;   // arms the city for moving this hall (StrategicView.CampusMoves)

    // Upgrade strip widgets (relabeled after a purchase)
    private Label _tierLabel;
    private Button _upgradeBtn;
    private Label _tierEffectLabel;
    private Label _blightLabel;
    /// <summary>Cleanse Land (campus corruption, CampusBlight): shown beside the
    /// upgrade button only while the ground under the building is fouled.</summary>
    private Button _cleanseBtn;

    /// <summary>Ruins, fouled ground and their fights, and the restored academy's honors
    /// (docs/eternal_academy_v1.md section 14).</summary>
    private VBoxContainer _recoveryBox;
    private VBoxContainer _honorsBox;
    private VBoxContainer _showBox;   // the monuments and honors there (CampusHonorSection)
    private VBoxContainer _linkBox;   // the connections, in the Grand Hall (CampusLinkSection)

    /// <summary>True when <paramref name="id"/> is a panel this host can float today, i.e. one
    /// whose <see cref="CampusContext"/> needs no shell cycle/narrative lifecycle. Guard every
    /// call site with this; <see cref="CreatePanel"/> throws for anything else.</summary>
    public static bool CanFloat(CampusPanelId id) => id switch
    {
        CampusPanelId.Guild
            or CampusPanelId.Training
            or CampusPanelId.Records
            or CampusPanelId.Workshop
            or CampusPanelId.Scribe
            or CampusPanelId.Seats
            or CampusPanelId.Undercroft
            or CampusPanelId.Quests => true,   // session-one extraction (2026-08-13)
        _ => false,
    };

    /// <summary>Build a host for panel <paramref name="id"/>. The caller adds it to the tree;
    /// the overlay itself is built in <see cref="_Ready"/> (deferred, per Godot 4.6 compat
    /// rules; see README §8). <paramref name="panelHost"/> is passed to the panel as
    /// <see cref="CampusContext.Host"/>; <paramref name="onClosed"/> runs when the player
    /// closes the panel.</summary>
    public static HomeBuildingPanelHost Create(Node panelHost, CampusPanelId? id, string title,
        Action onClosed, string buildingId = "",
        Action<NarrativeEncounterData> showNarrative = null,
        Action onBuildingChanged = null,
        Action enter = null,
        Action<string> onMove = null)
    {
        if (id.HasValue && !CanFloat(id.Value))
            throw new ArgumentOutOfRangeException(nameof(id), id, "panel is not floatable; guard with CanFloat");
        return new HomeBuildingPanelHost
        {
            Name = "HomeBuildingPanelHost",
            Layer = 50,
            _panelId = id,
            _title = title,
            _buildingId = buildingId ?? "",
            _panelHost = panelHost,
            _onClosed = onClosed,
            _showNarrative = showNarrative,
            _onBuildingChanged = onBuildingChanged,
            _enter = enter,
            _onMove = onMove,
        };
    }

    private Action<NarrativeEncounterData> _showNarrative;

    /// <summary>Fired after a tier purchase so the host can re-stamp visuals
    /// (the 3D grounds' building meshes are tier-keyed).</summary>
    private Action _onBuildingChanged;

    /// <summary>Refresh the hosted panel from outside, e.g. after a floated
    /// narrative resolves (the host applied the outcome; the panel re-reads).</summary>
    public void RefreshHostedPanel() => _panel?.Refresh();

    public override void _Ready() => CallDeferred(nameof(BuildOverlay));

    private void BuildOverlay()
    {
        // (2026-08-13, Magos request) The catcher is the CARD, not the screen:
        // clicks beside the card reach the atlas, so picking another building
        // SWAPS the panel instead of requiring close-then-click. The card
        // itself still stops input (PanelContainer + explicit filter), so
        // nothing leaks through the panel body to the grid behind it.
        var card = new PanelContainer
        {
            Name = "PanelCard",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        card.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        card.OffsetLeft = -CardWidth;
        // Below the global top bar (2026-08-19): the HUD now stays visible in city
        // view and its CanvasLayer draws over this card, so a full-height card had
        // its header (name + ✕ Close) buried under the bar.
        card.OffsetTop = HudManager.BarHeight;
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = UITheme.BgBase });
        AddChild(card);

        var margins = new MarginContainer();
        margins.AddThemeConstantOverride("margin_left", 16);
        margins.AddThemeConstantOverride("margin_right", 16);
        margins.AddThemeConstantOverride("margin_top", 12);
        margins.AddThemeConstantOverride("margin_bottom", 12);
        card.AddChild(margins);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 8);
        margins.AddChild(vbox);

        // Header: diegetic building name + close.
        var header = new HBoxContainer { CustomMinimumSize = new Vector2(0, 40) };
        vbox.AddChild(header);

        var titleLbl = new Label
        {
            Text = _title,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };
        titleLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTitleFontSize);
        titleLbl.AddThemeColorOverride("font_color", UITheme.CampusTitleColor);
        header.AddChild(titleLbl);

        // A door building's card (a screen of its own, or the full campus overlay) carries its
        // door (B2): the card closes, then the door opens.
        if (_enter != null)
        {
            var enterBtn = new Button { Text = "Enter" };
            enterBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            UITheme.ApplyButtonStyle(enterBtn, isPrimary: true);
            enterBtn.Pressed += () =>
            {
                var go = _enter;
                Close();
                go?.Invoke();
            };
            header.AddChild(enterBtn);
        }

        var closeBtn = new Button { Text = "✕  Close" };
        closeBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        UITheme.ApplyButtonStyle(closeBtn, isPrimary: false);
        closeBtn.Pressed += Close;
        header.AddChild(closeBtn);

        // Upgrade strip (2026-08-13): tier + upgrade verb, right under the
        // header, for ANY building this host opens: the city view's missing
        // upgrade path. Purchase goes through the one CampusConstruction core.
        if (!string.IsNullOrEmpty(_buildingId))
        {
            var strip = new HBoxContainer();
            strip.AddThemeConstantOverride("separation", 10);
            vbox.AddChild(strip);

            _tierLabel = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _tierLabel.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            _tierLabel.AddThemeColorOverride("font_color", UITheme.TextDim);
            strip.AddChild(_tierLabel);

            _upgradeBtn = new Button();
            _upgradeBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            _upgradeBtn.Pressed += OnUpgradePressed;
            strip.AddChild(_upgradeBtn);

            _cleanseBtn = new Button { Visible = false };
            _cleanseBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            _cleanseBtn.Pressed += OnCleansePressed;
            strip.AddChild(_cleanseBtn);

            // What the building does at its tier, and what fouled ground changes.
            _tierEffectLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _tierEffectLabel.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            vbox.AddChild(_tierEffectLabel);
            _blightLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
            _blightLabel.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            _blightLabel.AddThemeColorOverride("font_color", UITheme.Warning);
            vbox.AddChild(_blightLabel);

            // B2: the doctrines, filled once the toasts exist (RefreshDoctrines).
            _doctrineBox = new VBoxContainer();
            _doctrineBox.AddThemeConstantOverride("separation", 4);
            vbox.AddChild(_doctrineBox);

            _recoveryBox = new VBoxContainer();
            _recoveryBox.AddThemeConstantOverride("separation", 4);
            _projectBox = new VBoxContainer();
            _projectBox.AddThemeConstantOverride("separation", 4);
            if (_buildingId == GrandHallId)
            {
                // The hall's own project and the list of all of them can outgrow the card.
                var projectScroll = new ScrollContainer
                {
                    SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                    SizeFlagsStretchRatio = 2,
                    HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                };
                vbox.AddChild(projectScroll);
                var both = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                both.AddThemeConstantOverride("separation", 12);
                projectScroll.AddChild(both);
                _projectListBox = new VBoxContainer();
                _projectListBox.AddThemeConstantOverride("separation", 4);
                _honorsBox = new VBoxContainer();
                _honorsBox.AddThemeConstantOverride("separation", 4);
                both.AddChild(_recoveryBox);   // damage first: it is what cannot wait
                both.AddChild(_projectBox);
                both.AddChild(_projectListBox);
                _linkBox = CampusUi.MakeVBox(4);
                both.AddChild(_linkBox);
                both.AddChild(_honorsBox);
                _showBox = CampusUi.MakeVBox(4);
                both.AddChild(_showBox);
            }
            else
            {
                vbox.AddChild(_recoveryBox);
                vbox.AddChild(_projectBox);
            }

            vbox.AddChild(new HSeparator());
            RefreshUpgradeStrip();
        }

        // Panel body host. CampusPanel.Build fills a ScrollContainer (its contract).
        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        vbox.AddChild(scroll);

        // A live toast host; the CampusContext ctor requires one. The floatable panels don't
        // push toasts, but keep it valid and layered on top rather than passing null.
        var toasts = new ToastManager { Name = "FloatingPanelToasts" };
        AddChild(toasts);
        _toasts = toasts;
        RefreshDoctrines();
        RefreshProject();

        // The seam. Host routes scene changes / confirm dialogs. For a single floated panel,
        // "refresh all" means "redraw me" (panels call it from button handlers after a mutation).
        // refreshGold MUST be a no-op here: some panels (Training) call Ctx.RefreshGold
        // from INSIDE their Refresh(), so wiring it to _panel.Refresh() recurses to a stack
        // overflow. The float has no separate gold readout, so there is nothing to repaint;
        // gold-dependent widgets redraw via requestRefreshAll after a purchase.
        var ctx = new CampusContext(
            host: _panelHost,
            toasts: toasts,
            showNarrative: enc => _showNarrative?.Invoke(enc),   // session one: real host
            requestRefreshAll: () => _panel?.Refresh(),
            refreshGold: () => { });

        _panel = _panelId.HasValue ? CreatePanel(_panelId.Value) : null;
        if (_panel == null) return;   // strip-only host (building with no system panel)
        _panel.Build(scroll, ctx);
        _panel.Refresh();
        FirstLunation.NotePanelShown(_panelId);   // S5: the ledger and the quest log are steps
    }

    /// <summary>Repaint the tier label + upgrade button from the save, at
    /// build and after each purchase.</summary>
    private void RefreshUpgradeStrip()
    {
        if (_tierLabel == null || _upgradeBtn == null) return;
        var save = SaveManager.ActiveSave;
        var template = BuildingDatabase.GetTemplate(_buildingId);
        var bs = CampusBuildings.Find(save, _buildingId);

        if (save == null || template == null || bs == null)
        {
            _tierLabel.Text = "";
            _tierEffectLabel.Visible = false;
            _blightLabel.Visible = false;
            _upgradeBtn.Visible = false;
            if (_cleanseBtn != null) _cleanseBtn.Visible = false;
            return;
        }

        var tierData = template.Tiers.Find(t => t.Tier == bs.Tier);
        _tierLabel.Text = $"Tier {bs.Tier}/{template.MaxTier}" +
                          (tierData != null && !string.IsNullOrEmpty(tierData.DisplayName)
                              ? $": {tierData.DisplayName}" : "") +
                          (bs.BlightLevel > 0 ? $"  ·  {CampusBlight.LevelName(bs.BlightLevel)} ground" : "");

        _tierEffectLabel.Text = tierData?.Description ?? "";
        _tierEffectLabel.Visible = _tierEffectLabel.Text.Length > 0;
        string blight = BlightedForms.Active(save, _buildingId) ? BlightedForms.Describe(_buildingId) : null;
        _blightLabel.Text = blight == null ? "" : $"While the ground is blighted. {blight}";
        _blightLabel.Visible = blight != null;

        if (_cleanseBtn != null)
        {
            bool fouled = bs.Tier > 0 && bs.IsPlaced && bs.BlightLevel > 0;
            _cleanseBtn.Visible = fouled;
            if (fouled)
            {
                var (mats, splinters) = CampusBlight.CleanseCost(bs);
                string why = CampusBlight.CannotCleanseReason(save, bs);
                _cleanseBtn.Text = why ?? $"Cleanse land ({mats} mats + {splinters} splinters)";
                _cleanseBtn.Disabled = why != null;
                UITheme.ApplyButtonStyle(_cleanseBtn, isPrimary: false);
            }
        }

        // A damaged building (portal strike) mends before it grows.
        int repair = CampusConstruction.RepairCost(bs);
        if (repair > 0)
        {
            string whyNot = CampusConstruction.CannotRepairReason(save, bs);
            _upgradeBtn.Visible = true;
            _upgradeBtn.Text = whyNot ?? $"Repair ({repair} mats)";
            _upgradeBtn.Disabled = whyNot != null;
            UITheme.ApplyButtonStyle(_upgradeBtn, isPrimary: whyNot == null);
            return;
        }

        // A project tier is paid and finished in its own block below.
        if (CampusProjects.NextFor(save, _buildingId) != null)
        {
            _upgradeBtn.Visible = false;
            return;
        }

        string reason = CampusConstruction.CannotBuildReason(save, _buildingId);
        var next = template.Tiers.Find(t => t.Tier == bs.Tier + 1);
        if (bs.Tier >= template.MaxTier || next == null)
        {
            _upgradeBtn.Visible = false;
            return;
        }
        _upgradeBtn.Visible = true;
        _upgradeBtn.Text = reason == null
            ? $"Upgrade ({next.GoldCost}g + {next.EffectiveMaterialsCost} mats)"
            : reason;
        _upgradeBtn.Disabled = reason != null;
        UITheme.ApplyButtonStyle(_upgradeBtn, isPrimary: reason == null);
    }

    private void OnUpgradePressed()
    {
        var save = SaveManager.ActiveSave;
        var bs = CampusBuildings.Find(save, _buildingId);
        if (CampusConstruction.RepairCost(bs) > 0)
        {
            if (CampusConstruction.TryRepair(save, _buildingId))
            {
                RefreshUpgradeStrip();
                RefreshDoctrines();
                RefreshProject();
                _panel?.Refresh();
            }
            return;
        }
        if (CampusConstruction.TryBuildOrUpgrade(SaveManager.ActiveSave, _buildingId))
        {
            RefreshUpgradeStrip();
            RefreshDoctrines();   // the third tier brings the doctrines
            RefreshProject();
            _panel?.Refresh();   // tier-gated panel content (e.g. Workshop verbs) updates live
            _onBuildingChanged?.Invoke();   // tier-keyed mesh re-stamps (2026-08-13)
        }
    }

    private void OnCleansePressed()
    {
        if (CampusBlight.TryCleanse(SaveManager.ActiveSave, _buildingId) != null)
        {
            RefreshUpgradeStrip();
            RefreshDoctrines();
            RefreshProject();
            _panel?.Refresh();              // a relit doctrine changes the panel's verbs
            _onBuildingChanged?.Invoke();   // the stain on the map lifts
        }
    }

    /// <summary>The block under the strip (B2): the Grand Hall shows the charters it holds,
    /// any other building its own doctrines with Charter and Unseat.</summary>
    private void RefreshDoctrines()
    {
        if (_doctrineBox == null)
            return;
        var save = SaveManager.ActiveSave;
        if (_buildingId == GrandHallId)
        {
            CharterSection.FillSummary(_doctrineBox, save);
            return;
        }
        CharterSection.FillFor(_doctrineBox, _buildingId, save, _toasts, () =>
        {
            RefreshDoctrines();
            _panel?.Refresh();   // a doctrine changes some panels' verbs
        });
    }

    /// <summary>The next tier's project under the doctrines. The Grand Hall lists every open one below its own.</summary>
    private void RefreshProject()
    {
        if (_projectBox == null)
            return;
        var save = SaveManager.ActiveSave;
        RefreshRecovery();
        RefreshHonors();
        if (_projectListBox != null)
            CampusProjectCard.FillList(_projectListBox, save, RefreshProject);
        CampusProjectCard.Fill(_projectBox, save, CampusProjects.NextFor(save, _buildingId),
            say: line => _toasts?.Push(line, QuestToastKind.Progress),
            onChanged: () =>
            {
                RefreshUpgradeStrip();
                RefreshDoctrines();
                RefreshProject();
                _panel?.Refresh();
                _onBuildingChanged?.Invoke();
            },
            onDrill: () => ReliefDrill.Launch(GetTree(), SaveManager.ActiveSave));
        CampusAppointmentSection.AddRemembered(_projectBox, save, _buildingId);
        CampusHonorSection.AddShown(_projectBox, save, _buildingId);
        AddMoveButton(save);
        if (_linkBox != null)
        {
            CampusLinkSection.Fill(_linkBox, save, line => _toasts?.Push(line, QuestToastKind.Progress), () =>
            {
                RefreshProject();
                _onBuildingChanged?.Invoke();
            });
        }
        RefreshShown(save);
    }

    private void RefreshShown(GuildSaveData save)
    {
        if (_showBox == null)
        {
            return;
        }
        CampusHonors.Sweep(save);
        CampusHonorSection.Fill(_showBox, save, line => _toasts?.Push(line, QuestToastKind.Progress), () =>
        {
            RefreshProject();
            _onBuildingChanged?.Invoke();
        });
    }

    /// <summary>"Move this hall", on every hall that may ever be moved.</summary>
    private void AddMoveButton(GuildSaveData save)
    {
        if (_onMove == null || BuildingDatabase.GetTemplate(_buildingId) is not { IsFoundational: false } || CampusBuildings.Find(save, _buildingId)?.IsPlaced != true)
        {
            return;
        }
        var button = CampusUi.MakeButton("Move this hall (free)", 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.Pressed += () => _onMove(_buildingId);
        _projectBox.AddChild(ButtonReason.Wrap(button, CampusGrounds.CannotMoveReason(save, _buildingId)));
    }

    /// <summary>Ruins and fouled ground: all of them in the Grand Hall, a hall's own fight on its own card.</summary>
    private void RefreshRecovery()
    {
        var save = SaveManager.ActiveSave;
        if (_buildingId != GrandHallId)
        {
            CampusRecoverySection.FillFor(_recoveryBox, save, _buildingId);
            return;
        }
        CampusRecoverySection.FillAll(_recoveryBox, save, line => _toasts?.Push(line, QuestToastKind.Progress), () =>
        {
            RefreshUpgradeStrip();
            RefreshDoctrines();
            RefreshProject();
            _onBuildingChanged?.Invoke();
        });
    }

    /// <summary>The Grand Hall's chairs and doctrine layouts, once all six landmarks are restored.</summary>
    private void RefreshHonors()
    {
        if (_honorsBox == null)
            return;
        AcademyWakesSection.Fill(_honorsBox, SaveManager.ActiveSave, line => _toasts?.Push(line, QuestToastKind.Progress),
            onDoctrines: () => { RefreshDoctrines(); RefreshHonors(); },
            onChairs: () => _onBuildingChanged?.Invoke());
    }

    /// <summary>Close the floated panel and hand control back to the city view via
    /// <see cref="_onClosed"/>. Idempotent: the callback fires at most once.</summary>
    public void Close()
    {
        var cb = _onClosed;
        _onClosed = null;
        cb?.Invoke();
        QueueFree();
    }

    /// <summary>Instantiate the panel body for a floatable id. Throws for non-floatable ids so
    /// a missed <see cref="CanFloat"/> guard fails loudly instead of opening the wrong room.</summary>
    private static CampusPanel CreatePanel(CampusPanelId id) => id switch
    {
        CampusPanelId.Guild      => new CampusGuildPanel(),
        CampusPanelId.Training   => new CampusTrainingPanel(),
        CampusPanelId.Records    => new CampusRecordsPanel(),
        CampusPanelId.Workshop   => new CampusWorkshopPanel(),
        CampusPanelId.Scribe     => new CampusScribePanel(),
        CampusPanelId.Seats      => new CampusSeatPanel(),
        CampusPanelId.Undercroft => new CampusUndercroftPanel(),
        CampusPanelId.Quests     => new CampusQuestsPanel(),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "not a floatable panel"),
    };
}
