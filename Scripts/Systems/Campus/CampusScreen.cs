using Godot;
using System;
using System.Collections.Generic;
using static CampusUi;   // AddSectionHeader / MakeVBox / MakeMargins / MakeButton /
                         // MakeStubLabel. See CampusUi.cs

// ============================================================
// CampusScreen.cs
//
// Purpose:        Hosts the campus panels that need a whole screen: opened
//                 over the map from a building in the city view, or as a
//                 scene of its own when no save is loaded. Shows one panel
//                 at a time (CampusPanelId) and runs campus encounters.
// Layer:          UI
// Collaborators:  SaveManager.cs, CompanionRoster.cs,
//                 BuildingDatabase.cs, ItemDatabase.cs,
//                 EquipmentLoadout.cs, PlayerSession.cs,
//                 UITheme.cs (extensive; every panel/button)
// See:            README §3; Campus is the persistence layer
//                 between runs; touches almost every save field
// ============================================================

/// <summary>The full-screen host for campus panels. Opened on one panel (<see cref="InitialPanel"/>) and closed back to the map.</summary>
public partial class CampusScreen : Control
{
    /// <summary>Set by StrategicView while the campus is open as an in-world overlay
    /// (Phase 2, Stage 3). When present, leaving the campus for the world frees the
    /// overlay and swoops the atlas back out instead of swapping scenes. Null in the
    /// standalone campus scene, where leaving is a normal ChangeSceneToFile.</summary>
    public static System.Action OverlayLeaveHandler;

    /// <summary>If set, the campus opens on this panel instead of the default Guild one.
    /// Consumed once by BuildUI.</summary>
    public static CampusPanelId? InitialPanel;

    /// <summary>Every panel and the scroll container it was built into.</summary>
    private readonly Dictionary<CampusPanelId, (CampusPanel Panel, Control Root)> _panels = new();

    // Guild tab
    private Label _goldLabel;
    private readonly CampusGuildPanel _guildPanel = new();

    // Companions tab
    private readonly CampusCompanionsPanel _companionsPanel = new();

    /// <summary>Y offset where a panel begins, below the title bar.</summary>
    private const int PanelTop = 104;

    // Council tab + campus narrative host (Step 9)
    private const string CampusScenePath = "res://Scenes/Campus/CampusScene.tscn";
    private readonly CampusCouncilPanel _councilTab = new();
    private NarrativeEncounterPanel _campusNarrativePanel;
    private ToastManager _campusToasts;

    /// <summary>The one seam handed to extracted campus panels. Built in <see cref="BuildUI"/>
    /// before the tab bodies run. Nothing consumes it yet, since the tab bodies are still
    /// methods on this class; each one that moves out takes this as its build argument.
    /// See docs/archive/campus_tab_extraction_v1.md.</summary>
    private CampusContext _ctx;

    // Armory tab
    private readonly CampusArmoryPanel _armoryPanel = new();

    // Training tab
    private readonly CampusTrainingPanel _trainingPanel = new();

    // Workshop tab (Q5)
    private readonly CampusWorkshopPanel _workshopPanel = new();

    // Scribe's Tower tab (spec D7; campus_building_upgrades_design_v1 §4)
    private readonly CampusScribePanel _scribePanel = new();

    // School Seats tab (design §8)
    private readonly CampusSeatPanel _seatPanel = new();

    // Undercroft tab (espionage, design §14)
    private readonly CampusUndercroftPanel _undercroftPanel = new();

    public override void _Ready()
    {
#if DEBUG
        if (HeadlessCombat.OnCampaign)
        {
            _campusNarrativePanel = new NarrativeEncounterPanel { Visible = false };
            AddChild(_campusNarrativePanel);
            return;
        }
#endif
        // C4: the campus never runs in the prologue's mode, and a prologue fight abandoned
        // part way leaves no scripted settings behind for an ordinary one.
        PrologueDirector.ClearScriptedSession();
        RegisterManager.Fire("campus.visit");
        PlayerDeckSave.UseDebugDeck = false; // campus is the real-deck home; debug routing off
        // Cards BEFORE the save: SaveManager.Load runs ProgressionSweep, which
        // needs a populated CardDatabase to resolve Regalia. The autoload normally
        // primes it first, but this ordering makes that a convenience rather than
        // a load-bearing assumption. (The sweep also refuses to run on an empty
        // database, so this is belt-and-braces.)
        CardLoaderV2.LoadCardsFromJson("res://Data/Cards");
        if (SaveManager.ActiveSave == null) SaveManager.AutoLoadLast(); // boot/dev: fall back to last save
        CallDeferred(nameof(BuildUI));
    }

    private void BuildUI()
    {
        // Background
        var bg = new ColorRect { Color = UITheme.CampusBg };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        // Title bar
        var titleBar = new Panel();
        titleBar.SetAnchorsPreset(LayoutPreset.TopWide);
        titleBar.OffsetBottom = 60;
        var titleStyle = new StyleBoxFlat
        {
            BgColor = UITheme.CampusTitleBarBg,
            BorderColor = UITheme.CampusTitleBarBorder,
            BorderWidthBottom = 2,
        };
        titleBar.AddThemeStyleboxOverride("panel", titleStyle);
        AddChild(titleBar);

        var titleLbl = new Label
        {
            Text = "Guild Campus",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        titleLbl.SetAnchorsPreset(LayoutPreset.FullRect);
        titleLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTitleFontSize);
        titleLbl.AddThemeColorOverride("font_color", UITheme.CampusTitleColor);
        titleBar.AddChild(titleLbl);

        // Gold label
        _goldLabel = new Label();
        _goldLabel.Name = "GoldLabel";
        _goldLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _goldLabel.VerticalAlignment = VerticalAlignment.Center;
        _goldLabel.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        _goldLabel.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.3f)); // gold color
        _goldLabel.SetAnchorsPreset(LayoutPreset.FullRect);
        _goldLabel.OffsetRight = -16; // right margin
        titleBar.AddChild(_goldLabel);

        var quitBtn = new Button
        {
            Text = "Quit",
            AnchorLeft = 1f,
            AnchorTop = 0.5f,
            AnchorRight = 1f,
            AnchorBottom = 0.5f,
            GrowHorizontal = Control.GrowDirection.Begin,
            GrowVertical = Control.GrowDirection.Both,
            OffsetLeft = -80,
            OffsetRight = -8,
            OffsetTop = -16,
            OffsetBottom = 16,
        };
        quitBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        UITheme.ApplyButtonStyle(quitBtn, isPrimary: false);
        quitBtn.Pressed += () => GameExit.Quit(GetTree());
        titleBar.AddChild(quitBtn);

        // Standing Orders O1a fix (2026-11-02): the standalone campus (then the title screen's
        // Guild Hall door, retired 2026-11-05) offered only Quit, which closes the game, so the
        // way back into the reading is here. Standalone means this screen is the scene itself,
        // not the campus opened over the map (which has its own leave button).
        if (GetParent() == GetTree().Root && SaveManager.ActiveSave?.Cycle != null)
        {
            var worldBtn = new Button
            {
                Text = "To the World Map",
                TooltipText = "Leave the campus for the world map.",
                AnchorLeft = 0f,
                AnchorTop = 0.5f,
                AnchorRight = 0f,
                AnchorBottom = 0.5f,
                GrowHorizontal = Control.GrowDirection.End,
                GrowVertical = Control.GrowDirection.Both,
                OffsetLeft = 8,
                OffsetRight = 208,
                OffsetTop = -16,
                OffsetBottom = 16,
            };
            worldBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            UITheme.ApplyButtonStyle(worldBtn, isPrimary: true);
            worldBtn.Pressed += EnterStrategicMap;
            titleBar.AddChild(worldBtn);
        }

        // Step 9: campus-hosted narrative panel + quest toasts (the campus half of the
        // vignette host and the audience UI).
        //
        // CONSTRUCTED here, before the panels, so CampusContext can hand panels a
        // valid NarrativeHost/Toasts at build time, but ADDED to the tree further down,
        // after the panels, because Godot draws later siblings on top and both of
        // these must layer over the panels. Do not collapse the two halves back together.
        _campusNarrativePanel = new NarrativeEncounterPanel { Visible = false };
        _campusToasts = new ToastManager { Name = "CampusQuestToasts" };
        _ctx = new CampusContext(this, _campusToasts, ShowCampusNarrative, RefreshAll,
                                 RefreshGoldLabel,
                                 ShowCampusNarrativeThen);

        BuildPanel(CampusPanelId.Guild, _guildPanel);
        BuildPanel(CampusPanelId.Companions, _companionsPanel);
        BuildPanel(CampusPanelId.Armory, _armoryPanel);
        BuildPanel(CampusPanelId.Training, _trainingPanel);
        BuildPanel(CampusPanelId.Records, _recordsPanel);
        BuildPanel(CampusPanelId.Quests, _questsPanel);
        BuildPanel(CampusPanelId.Council, _councilTab);
        BuildPanel(CampusPanelId.Workshop, _workshopPanel);
        BuildPanel(CampusPanelId.Scribe, _scribePanel);
        BuildPanel(CampusPanelId.Seats, _seatPanel);
        BuildPanel(CampusPanelId.Undercroft, _undercroftPanel);

        // Layered last. See the construction note above.
        AddChild(_campusNarrativePanel);
        AddChild(_campusToasts);

        GD.Print($"CampusScreen: ActiveSave={SaveManager.ActiveSave?.GuildName ?? "NULL"}, " +
                 $"Gold={SaveManager.ActiveSave?.Gold ?? -1}, " +
                 $"Runs={SaveManager.ActiveSave?.TotalRuns ?? -1}");

        if (SaveManager.ActiveSave != null && SaveManager.ActiveSlot >= 0)
        {
            EnsureSaveSeeded();
            if (Enum.TryParse<CardSchool>(SaveManager.ActiveSave.SelectedSchool, out var school))
                PlayerSession.SelectedSchool = school;
        }

        // Step 9: consume a pending campus-combat return (landmark trial or
        // archmage overthrow) BEFORE the first refresh, so every tab renders
        // the post-fight state.
        ConsumeCampusCombatReturn();

        RefreshAll();
        // Open on the requested panel (the overlay host always sets InitialPanel).
        // Standalone default: the Guild panel. One-shot.
        ShowPanel(InitialPanel ?? CampusPanelId.Guild);
        InitialPanel = null;
    }

    /// <summary>Give a panel its own full-width scroll container under the title bar.</summary>
    private void BuildPanel(CampusPanelId id, CampusPanel panel)
    {
        var scroll = new ScrollContainer
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.OffsetTop = PanelTop;
        scroll.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = UITheme.BgBase });
        AddChild(scroll);
        _panels[id] = (panel, scroll);
        panel.Build(scroll, _ctx);
    }

    // ── The chronicle (C1, docs/story_wiring_v1.md): quiet moments ────────
    private double _chronicleWait = 1.0;

    /// <summary>When the campus is hosted over the world (the overlay) and nothing modal is up,
    /// show the next chronicle panel through the campus narrative host. Polled about once a
    /// second. The standalone campus (the slot picker, the new-reading ritual) never drains.</summary>
    public override void _Process(double delta)
    {
        _chronicleWait -= delta;
        if (_chronicleWait > 0)
            return;
        _chronicleWait = 1.0;
        if (OverlayLeaveHandler == null || _campusNarrativePanel == null || _campusNarrativePanel.Visible)
            return;
        if (GetTree().Paused || CouncilScreen.IsOpen || QuestLogScreen.IsOpen)
            return;
        foreach (var child in GetChildren())
            if (child is Window w && w.Visible)
                return;   // a dialog is up
        // S4: the founding waits in the Grand Hall once the Anchorhold has been seen (as in the city).
        if (FoundingStage.Due(SaveManager.ActiveSave))
        {
            FoundingStage.Enter(GetTree());
            return;
        }
        var enc = ChronicleScheduler.DrainIfQuiet("campus");
        if (enc != null)
            ShowCampusNarrative(enc);
    }

    /// <summary>Diegetic hub: Escape leaves the overlay-hosted campus back to the world.
    /// It is the keyboard twin of the overlay's "↑ To the World Map" button. Overlay-only:
    /// standalone (slot picker / cycle ritual) has nowhere to Escape to, and the
    /// narrative panel owns its own dismissal. Escape on the standalone screen falls
    /// through to PauseManager as before.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
            return;
        if (OverlayLeaveHandler == null)
            return;
        if (_campusNarrativePanel != null && _campusNarrativePanel.Visible)
            return;
        OverlayLeaveHandler.Invoke();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Show one panel, refreshed, and hide the rest.</summary>
    private void ShowPanel(CampusPanelId id)
    {
        FirstLunation.NotePanelShown(id);   // S5: the ledger and the quest log are steps
        foreach (var (key, entry) in _panels)
            entry.Root.Visible = key == id;
        if (_panels.TryGetValue(id, out var shown))
            shown.Panel.Refresh();
    }

    /// <summary>Leave the campus for the strategic map, making the timeline's world first if it has none.</summary>
    private void EnterStrategicMap()
    {
        EnsureCycleWorld();
        // Stage 3 (Phase 2): if the campus is hosted as an in-world overlay, leaving for
        // the world just frees the overlay and swoops the atlas back out, with no scene swap.
        if (OverlayLeaveHandler != null)
        {
            OverlayLeaveHandler.Invoke();
            return;
        }
        // Standalone campus scene: the classic scene change, with the Stage 2 ascend
        // zoom on arrival.
        PlayerSession.ZoomFromHomeOnOpen = true;
        GetTree().ChangeSceneToFile("res://Scenes/Overworld/StrategicScene.tscn");
    }

    /// <summary>Generate the cycle's world on first entry if it doesn't exist yet.
    /// Body extracted to <see cref="CycleInitializer.EnsureCycleWorld"/> (2026-08-19)
    /// so the strategic scene, the hub now, can boot without this screen.</summary>
    private void EnsureCycleWorld() => CycleInitializer.EnsureCycleWorld();


    // ═══════════════════════════════════════════════════════════════════════
    // Armory Tab
    // ═══════════════════════════════════════════════════════════════════════

    // ═══════════════════════════════════════════════════════════════════════
    // Training Tab
    // ═══════════════════════════════════════════════════════════════════════
    // ── Helpers ──────────────────────────────────────────────────────────

    // ═══════════════════════════════════════════════════════════════════════
    // Debug panel
    // ═══════════════════════════════════════════════════════════════════════

    private void RefreshAll()
    {
        if (SaveManager.ActiveSave != null)
        {
            QuestTracker.SyncCompletions(SaveManager.ActiveSave);
            // Companion unlock rules (2026-07-22): evaluate on every campus
            // refresh; toast anyone the guild's record just earned.
            foreach (var name in CompanionUnlocks.Sync(SaveManager.ActiveSave))
                _campusToasts?.Push($"{name} can now be recruited.", QuestToastKind.Unlock);
        }
        PlayerSession.ClearRunState();
        BuildingEffectApplier.CalculateRunBonuses(SaveManager.ActiveSave);
        BuildingEffectApplier.ApplyCampusEffects(SaveManager.ActiveSave);
#if DEBUG
        if (HeadlessCombat.OnCampaign)
            return;
#endif

        // Refresh(), not RefreshSlots(): until 2026-08-04 this called RefreshSlots
        // directly, which left Refresh() with ZERO call sites, so the guild identity
        // panel and the entire Disciplines section had never rendered once.
        // "Always blank" in playtest was this line, not the section's layout.
        _guildPanel.Refresh();
        _companionsPanel.Refresh();
        _trainingPanel.Refresh();
        _armoryPanel.Refresh();
        RefreshGoldLabel();
    }

    private void RefreshGoldLabel()
    {
        if (_goldLabel == null)
            return;
        var save = SaveManager.ActiveSave;
        if (save == null)
        {
            _goldLabel.Text = "";
            return;
        }
        _goldLabel.Text = $"Gold: {save.Gold}    Materials: {save.BuildMaterials}    ✦ {save.ArcaneSplinters} Splinters";
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Actions
    // ═══════════════════════════════════════════════════════════════════════

    // ═══════════════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Seed everything a loaded save is expected to already contain: the companion
    /// roster, the building list, and the starter armory.
    ///
    /// EnsureStarterItems used to sit outside this, called only from OnSlotSelected, so a
    /// guild reached by any OTHER route got a roster and buildings but an EMPTY ARMORY. Two
    /// routes do exactly that: founding a new guild (the empty-slot branch of OnSlotSelected
    /// early-returns to NewGameScreen and never comes back through it) and SaveManager
    /// .AutoLoadLast on boot. Both land in BuildUI, which called only this method.
    ///
    /// Folded in rather than adding a second call to BuildUI: the failure mode was two
    /// seeding steps that had to be kept in sync and weren't, and a second call site would
    /// have left that shape intact. EnsureStarterItems is idempotent: it skips demo items
    /// that already exist and gates starter seeding on an empty armory, so callers may
    /// invoke this freely.</summary>
    private void EnsureSaveSeeded() => CycleInitializer.EnsureSaveSeeded();

    // ═══════════════════════════════════════════════════════════════════════
    // Records Tab: the Hall of Records (negotiation doc §7b)
    // ═══════════════════════════════════════════════════════════════════════

    // Extracted 2026-08-03; bodies now live in CampusRecordsPanel / CampusQuestsPanel.
    // The five container fields these tabs used moved with them.
    private readonly CampusRecordsPanel _recordsPanel = new();
    private readonly CampusQuestsPanel _questsPanel = new();

    // RefreshLoreSection / PrettifyLoreId removed 2026-08-03. They were a second
    // renderer for the same codex QuestLogView.BuildLoreInto already draws, flagged as
    // a parked follow-up in session log 2026-07-18. The Quests tab now calls
    // BuildLoreInto directly, so the campus tab and the global QuestLogScreen overlay
    // render the lore codex through one code path and cannot drift.

    // ═══════════════════════════════════════════════════════════════════════
    // Quests Tab: story log + lore codex (drives the fragment/Convergence spine
    // and the expansion arcs; status computed live by QuestTracker).
    // ═══════════════════════════════════════════════════════════════════════

    // ═══════════════════════════════════════════════════════════════════════
    // Council Tab (Step 9): the archmage sentiment overview, the resolution
    // audiences, and the mentor's counsel. The campus is where the campaign's
    // central question is asked and answered.
    // ═══════════════════════════════════════════════════════════════════════

    // ═══════════════════════════════════════════════════════════════════════
    // Campus vignette host + campus → combat round trip (Steps 2 + 9)
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Backs <see cref="CampusContext.ShowNarrative"/>: open an encounter on the
    /// campus overlay AND wire its completion to <see cref="OnCampusNarrativeCompleted"/>,
    /// the Snapshot-Mutate-Diff-Toast pass that persists flags, gold and meta-progression.
    ///
    /// The two halves were previously copy-pasted at three call sites. Showing without
    /// wiring fails silently: the encounter renders, the player chooses, nothing is saved.
    /// So they are one method now, and panels are handed the verb rather than the panel.</summary>
    private void ShowCampusNarrative(NarrativeEncounterData enc)
    {
        var save = SaveManager.ActiveSave;
        if (enc == null || save == null || _campusNarrativePanel == null) return;

        _campusNarrativePanel.ShowEncounter(enc, save.HasFlag,
            save.Cycle?.SelectedSchool, save.Gold, save.Cycle?.Campaign,
            hasItem: id => save.Armory.OwnedItems.Exists(i => i.DefinitionId == id),
            hasCompanion: id => CompanionRoster.GetActiveParty().Exists(c => c.Id == id));
        _campusNarrativePanel.OnCompleted = choice => OnCampusNarrativeCompleted(enc, choice);
    }

    /// <summary>Backs <see cref="CampusContext.ShowNarrativeThen"/> (C5): show the encounter, apply
    /// its outcome through <see cref="OnCampusNarrativeCompleted"/>, then run
    /// <paramref name="then"/>. When nothing can be shown, the continuation runs at once.</summary>
    private void ShowCampusNarrativeThen(NarrativeEncounterData enc, Action then)
    {
        if (enc == null || SaveManager.ActiveSave == null || _campusNarrativePanel == null)
        {
            then?.Invoke();
            return;
        }
        ShowCampusNarrative(enc);
        _campusNarrativePanel.OnCompleted = choice =>
        {
            OnCampusNarrativeCompleted(enc, choice);
            then?.Invoke();
        };
    }

    /// <summary>Campus-side choice resolution: the Snapshot-Mutate-Diff-Toast
    /// pattern over campus state (save.Gold, flags, rewards). HPDelta and
    /// StepDelta are expedition currencies and do not apply at the campus;
    /// campus beats are authored with gold/flag costs instead.</summary>
    private void OnCampusNarrativeCompleted(NarrativeEncounterData encounter, EncounterChoice choice)
    {
        if (choice == null) return;
        var save = SaveManager.ActiveSave;
        if (save == null) return;

        // Resolution verbs (audience encounters).
        if (!string.IsNullOrEmpty(choice.ResolutionKind) &&
            !string.IsNullOrEmpty(encounter.ArchmageId) &&
            HandleCampusResolutionChoice(encounter.ArchmageId, choice.ResolutionKind))
            return;

        var before = QuestNotifier.Snapshot(save);

        if (choice.GoldDelta != 0)
            save.Gold = Mathf.Max(0, save.Gold + choice.GoldDelta);

        if (!string.IsNullOrEmpty(encounter.Id) && !choice.KeepsOpen &&
            !save.CompletedEvents.Contains(encounter.Id))
            save.CompletedEvents.Add(encounter.Id);

        if (choice.SetFlags != null)
            foreach (var flag in choice.SetFlags)
                save.SetFlag(flag);

        if (choice.SetMetaFlags != null && save.Ledger != null)
            foreach (var flag in choice.SetMetaFlags)
                if (!string.IsNullOrEmpty(flag) && !save.Ledger.MetaNarrativeFlags.Contains(flag))
                    save.Ledger.MetaNarrativeFlags.Add(flag);

        if (!string.IsNullOrEmpty(choice.ItemReward))
        {
            var idef = ItemDatabase.Get(choice.ItemReward);
            if (idef != null) save.Armory.AddItem(idef);
        }

        if (!string.IsNullOrEmpty(choice.CompanionUnlock))
            CompanionRoster.GrantFromEncounter(choice.CompanionUnlock);

        if (!string.IsNullOrEmpty(choice.ReputationFactionId) && choice.ReputationAmount != 0)
        {
            FactionStanding.Add(save, choice.ReputationFactionId, choice.ReputationAmount);
        }

        if (!string.IsNullOrEmpty(choice.LoreId) &&
            !save.UnlockedLoreEntries.Contains(choice.LoreId))
            save.UnlockedLoreEntries.Add(choice.LoreId);

        // Companion arc delivery (Step 9 follow-up): campus-located arc stages
        // resolve here. Advance the arc and toast it.
        var arcStatus = CompanionArcTracker.TryCompleteByEncounter(encounter.Id, save);
        if (arcStatus != null)
            _campusToasts?.Push(arcStatus.IsComplete
                ? $"{arcStatus.CompanionName}: \"{arcStatus.ArcName}\" complete."
                : $"{arcStatus.CompanionName}: \"{arcStatus.ArcName}\" advances ({arcStatus.CurrentStage}/{arcStatus.TotalStages}).",
                QuestToastKind.Progress);

        // C5: the choice's sway, after its other effects.
        ChronicleScheduler.ApplySway(choice);

        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();

        foreach (var qt in QuestNotifier.NotifyNew(before, save))
            _campusToasts?.Push(qt.Text, qt.Kind);

        // Landmark states may have advanced (ruined → active → restored), and
        // RefreshAll → BuildUI → LoadCampusGrid → LoadLandmarks restamps them from
        // current flags.
        RefreshAll();
    }

    /// <summary>Campus twin of ExpeditionManager.HandleResolutionChoice.</summary>
    private bool HandleCampusResolutionChoice(string archmageId, string kind)
    {
        var save = SaveManager.ActiveSave;
        var campaign = save?.Cycle?.Campaign;
        if (campaign == null) return false;
        var def = ArchmageRegistry.Get(archmageId);
        string region = campaign.GetRegionForArchmage(archmageId);

        switch (kind.ToLowerInvariant())
        {
            case "unite":
                campaign.SetDisposition(archmageId, ArchmageDisposition.Allied);
                foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageUnited, region, archmageId))
                    _campusToasts?.Push(qt.Text, qt.Kind);
                _campusToasts?.Push($"{def?.DisplayName ?? "The archmage"} stands with the guild.",
                                    QuestToastKind.Progress);
                // K5 (§5a): the united school seconds one adept.
                string unitedAdept = RecruitmentSources.OnArchmageUnited(archmageId);
                if (unitedAdept != null) _campusToasts?.Push(unitedAdept, QuestToastKind.Progress);
                SaveManager.MarkDirty();
                SaveManager.SaveIfDirty();
                _councilTab.Refresh();
                return true;

            case "coerce":
                campaign.SetDisposition(archmageId, ArchmageDisposition.Coerced);
                foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageCoerced, region, archmageId))
                    _campusToasts?.Push(qt.Text, qt.Kind);
                _campusToasts?.Push($"{def?.DisplayName ?? "The archmage"} yields to the accord, for now.",
                                    QuestToastKind.Progress);
                SaveManager.MarkDirty();
                SaveManager.SaveIfDirty();
                _councilTab.Refresh();
                return true;

            case "overthrow":
                var combat = ResolutionEncounterBuilder.BuildOverthrowCombat(
                    campaign, archmageId, save.Cycle?.SelectedSchool);
                if (combat == null)
                {
                    campaign.SetDisposition(archmageId, ArchmageDisposition.Overthrown);
                    GrantOverthrowRelic(archmageId);
                    foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageOverthrown, region, archmageId))
                        _campusToasts?.Push(qt.Text, qt.Kind);
                    SaveManager.MarkDirty();
                    SaveManager.SaveIfDirty();
                    _councilTab.Refresh();
                    return true;
                }
                LaunchCampusCombat(combat, resolutionArchmageId: archmageId);
                return true;
        }
        return false;
    }

    /// <summary>The overthrown archmage's relic, for a seat that fell without a fight. A fought
    /// overthrow is settled in CampusFightReturn.</summary>
    private void GrantOverthrowRelic(string archmageId)
    {
        string relic = ArchmageRelics.TryGrant(archmageId, "torn from the fallen seat");
        if (relic != null)
            _campusToasts?.Push(relic, QuestToastKind.Unlock);
    }

    /// <summary>Step 9: launch a combat FROM the campus. Sets the router's
    /// return-scene override so the fight (and any card draft after it) routes
    /// back to the campus, then swaps to the battlefield. Attribution fields
    /// follow the expedition's reset-then-mark pattern.</summary>
    private void LaunchCampusCombat(EncounterDefinition def,
                                    string guardianKey = "",
                                    string resolutionArchmageId = "")
    {
        // The router is created lazily by ExpeditionManager; a fresh session
        // that goes campus → audience → overthrow has never deployed, so
        // ensure it here too (same pattern as EnsureEncounterRouter).
        if (EncounterRouter.Instance == null)
            GetTree().Root.AddChild(new EncounterRouter { Name = "EncounterRouter" });

        var router = EncounterRouter.Instance;
        var save = SaveManager.ActiveSave;
        if (router == null || def == null || def.Enemies.Count == 0)
        {
            // Never dead-end: resolve the launch's intent directly.
            if (!string.IsNullOrEmpty(guardianKey) && save?.Ledger != null &&
                !save.Ledger.MetaNarrativeFlags.Contains($"{guardianKey}_trial_passed"))
            {
                save.Ledger.MetaNarrativeFlags.Add($"{guardianKey}_trial_passed");
                SaveManager.MarkDirty();
            }
            if (!string.IsNullOrEmpty(resolutionArchmageId))
            {
                GrantOverthrowRelic(resolutionArchmageId);
                var fbCampaign = save?.Cycle?.Campaign;
                fbCampaign?.SetDisposition(resolutionArchmageId,
                    ArchmageDisposition.Overthrown);
                if (fbCampaign != null)
                    foreach (var qt in QuestEvents.Raise(QuestEvents.ArchmageOverthrown,
                             fbCampaign.GetRegionForArchmage(resolutionArchmageId), resolutionArchmageId))
                        _campusToasts?.Push(qt.Text, qt.Kind);
                SaveManager.MarkDirty();
            }
            SaveManager.SaveIfDirty();
            RefreshAll();
            return;
        }

        router.HasPendingReturn = false;
        router.SavedCombatWasPatrolAmbush = false;
        router.SavedCombatPatrolArchmageId = "";
        router.SavedCombatGuardianKey = guardianKey;
        router.SavedCombatArchmageId = "";
        router.SavedResolutionArchmageId = resolutionArchmageId;
        // The overlay lives inside the strategic scene, so its fights go back to the home city
        // there. Only the standalone campus scene comes back to itself.
        bool overlay = OverlayLeaveHandler != null;
        router.ReturnSceneOverride = overlay ? PrologueDirector.StrategicScenePath : CampusScenePath;
        if (overlay)
            PlayerSession.StartInCityOnOpen = true;
        router.SetCurrentTier(def.Tier);

        SaveManager.SaveIfDirty();
        EncounterContextCarrier.Set(def);
        EncounterContextCarrier.SetContext(def.TerrainType, def.Tier);
        SceneTransition.Go(GetTree(), router.CombatScenePath, "To Arms",
            string.IsNullOrEmpty(def.DisplayName) ? "The campus answers the call." : def.DisplayName);
    }

    /// <summary>Step 9: consume a pending campus-combat return. Banks rewards
    /// into the save (gold/splinters are campus currencies here), applies
    /// guardian-trial and overthrow outcomes, clears the router's override so
    /// a later expedition doesn't misread the pending state, and toasts.</summary>
    private void ConsumeCampusCombatReturn()
    {
        var router = EncounterRouter.Instance;
        if (router == null || !router.HasPendingReturn ||
            router.ReturnSceneOverride != CampusScenePath)
            return;

        // The declaration exam (DisciplineExam, R7e) consumes its own return: a pass declares
        // the discipline and shows the conferral, a miss shows the teacher's note.
        var exam = DisciplineExam.ConsumeReturn(CampusScenePath);
        if (exam != null)
        {
            if (exam.Panel != null)
                ShowCampusNarrative(exam.Panel);
            if (!string.IsNullOrEmpty(exam.Toast))
                _campusToasts?.Push(exam.Toast, exam.ToastKind);
            return;
        }

        var lines = CampusFightReturn.Consume(CampusScenePath);
        if (lines == null)
            return;
        foreach (var line in lines)
            _campusToasts?.Push(line.Text, line.Kind);
        // Landmark restamping happens in the RefreshAll that follows (BuildUI).
    }

    // AddSectionHeader / MakeVBox / MakeMargins / MakeButton / MakeStubLabel moved to
    // CampusUi 2026-08-03, unchanged. Reached through the file-scoped `using static
    // CampusUi;` at the top, so every call site here is byte-identical. Panels extracted
    // out of this class get the same helpers the same way. Do NOT re-add private copies.
}
