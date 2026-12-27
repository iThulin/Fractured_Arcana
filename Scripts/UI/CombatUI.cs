using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CombatUI.cs
//
// Purpose:        CanvasLayer hosting all in-combat HUD panels.
//                 Fully procedural: no .tscn layout dependencies.
//                 All children built via CallDeferred(nameof(BuildUI))
//                 to satisfy Mac + Metal Compatibility mode rules.
//
// Layout (2026-10-26):
//   Top-left      the selected unit: name, HP, MP, stats, stance and
//                 action rows, status icons, attunement (280 px).
//   Top-right     one column (300 px): the enemy roster, and under it
//                 the turn panel (phase, objective or checklist, hint, and
//                 the key that shows element tiles while there are any).
//                 It moved off the top center, where it covered the
//                 board, and it grows downward with the roster.
//   Top-center    the party strip: a chip per unit with a portrait, name,
//                 AP pips and HP; click to select. Not an initiative bar:
//                 the player phase has no order.
//   Bottom-left   a 3-line log ticker.
//   Bottom-center the hand, flanked by Deck and Grave.
//   Bottom-right  End Turn, Satchel, the stack stops.
//
// Layer:          UI
// Collaborators:  CombatManager.cs, Unit.cs, UITheme.cs
// See:            README §8 (Godot 4.6 compat, CallDeferred rules)
// ============================================================

public partial class CombatUI : CanvasLayer
{
	// ── Signals ──────────────────────────────────────────────────────────
	[Signal] public delegate void ConfirmDeploymentPressedEventHandler();
	[Signal] public delegate void EndTurnPressedEventHandler();
	[Signal] public delegate void WithdrawPressedEventHandler();   // C1
	[Signal] public delegate void PowerPressedEventHandler(string powerId);   // the finale's one-use powers
	// Consumables (2026-08-13): the Scrolls button + a pick from its popup.
	[Signal] public delegate void ScrollsPressedEventHandler();
	[Signal] public delegate void UseConsumablePressedEventHandler(string instanceId);
	[Signal] public delegate void UnitButtonPressedEventHandler(int unitIndex);
	[Signal] public delegate void EnemyButtonPressedEventHandler(int unitIndex);
	/// <summary>U3: the player surrenders priority during an enemy-trigger window.</summary>
	[Signal] public delegate void PriorityPassPressedEventHandler();
	/// <summary>§7c: explicit Respond affordance. Pulls the responder's hand up.</summary>
	[Signal] public delegate void PriorityRespondPressedEventHandler();
	/// <summary>Action bar (2026-09-08): a button for a non-card action was pressed;
	/// the int is a UnitAction. CombatManager arms it for the next target click.</summary>
	[Signal] public delegate void UnitActionRequestedEventHandler(int action);
	/// <summary>Set by CombatManager: the bar's contents for a unit.</summary>
	public System.Func<Unit, System.Collections.Generic.List<UnitActionDef>> ActionProvider;

	// ── Layout constants (design-space px, V1 resolution ruling) ─────────
	private const int LeftPanelWidth = 280;
	private const int GlassEdgeMargin = 10;   // glass panels float clear of the screen edge and the top bar
	private const int RightColumnWidth = 300;  // the enemy roster and the turn panel under it

	/// <summary>Where the top-anchored panels start: under the global top bar while it shows,
	/// at the very top while it is hidden (the prologue's fights hide it).</summary>
	private static int TopInset =>
		(HudManager.Instance?.BarShownForCurrentScene() ?? false) ? HudManager.BarHeight : 0;
	private const int PanelPadding = 10;
	private const int BarHeight = 10;
	private const int ManaBarHeight = 8;
	private const int LogLineCount = 3;          // V1: 3-line ticker (was 6-line panel section)
	private const int LogHistoryCap = 200;       // full-history popup buffer
	private const int EnemyBarWidth = 90;
	private const int BottomLeftWidth = 360;     // the log ticker block
	private const int PartyChipWidth = 150;      // top-center party strip, one chip per unit
	private const int PartyPortraitSize = 40;
	private const int EndTurnWidth = 180;
	private const int FlankButtonWidth = 96;     // deck/grave beside the fan

	// ── Left panel nodes ─────────────────────────────────────────────────
	private PanelContainer _leftPanel;
	private Label _phaseLabel;
	/// <summary>O-track: the mission line ("Survive - round 3 / 8"). Hidden
	/// entirely on an ordinary kill-fight, which is every fight authored
	/// before the objectives substrate.</summary>
	private Label _objectiveLabel;
	private Label _unitNameLabel;
	private ProgressBar _hpBar;
	private Label _hpText;
	private ProgressBar _mpBar;
	private Label _mpText;
	private Label _statLine;
	private Label _stanceLine;
	private HBoxContainer _actionRow;   // 2026-09-08: strike / shove / fire station
	private HFlowContainer _statusIconRow;
	private VBoxContainer _logBox;
	private Label[] _logLines;
	private Label _hintLabel;
	private Label _elementHintLabel;
	private HBoxContainer _playerUnitBar;
	private Button _deckButton;
	private Button _graveButton;
	private Button _endTurnButton;
	private Button _scrollsButton;           // consumables (2026-08-13)
	private PanelContainer _consumablePopup; // built on demand, freed on close

	// Pending selected unit state for when ShowSelectedUnit arrives before BuildUI
	private Unit _pendingUnit = null;
	private int _pendingMana = 0;
	private bool _unitPending = false;

	private VBoxContainer _attunementSection;
	private VBoxContainer _inspectBlock;   // V2: enemy behavior/ability/faction blocks

	// ── Right panel nodes ────────────────────────────────────────────────
	private VBoxContainer _rightColumn;      // top-right: the roster, then the turn panel
	private PanelContainer _rightPanel;
	private VBoxContainer _enemyRosterBox;

	// ── Popups ───────────────────────────────────────────────────────────

	// ── Log ring buffer ──────────────────────────────────────────────────
	private readonly Queue<string> _logQueue = new Queue<string>();
	// V1: full history behind the ticker (click to open), capped.
	private readonly List<string> _logHistory = new List<string>();
	private PopupPanel _logPopup;
	private ItemList _logHistoryList;

	// ── Pending state for calls that arrive before BuildUI fires ─────────
	private List<EnemyIntelEntry> _pendingIntel = null;

	// ── Build / pending state ─────────────────────────────────────────────
	private bool _built = false;
	private bool _pendingDeploymentMode = false;
	private bool _deploymentModePending = false;

	/// <summary>True once BuildUI has run. CombatManager's skip-deploy handoff
	/// waits on this before pushing selection/roster state (2026-07-09). Calls
	/// that land before the build either drop silently or hit empty panels.</summary>
	public bool IsBuilt => _built;

	// ════════════════════════════════════════════════════════════════════
	// Lifecycle
	// ════════════════════════════════════════════════════════════════════

	public override void _Ready()
	{
		CallDeferred(nameof(BuildUI));
	}

	/// <summary>V1: Enter / keypad-Enter ends the turn (or confirms deployment;
	/// same morph as the button). The bottom-right corner is a long mouse trip
	/// every turn; the key is the fix. Suppressed while any popup or the U3
	/// priority prompt is open so Enter can never blind-pass a stack window.</summary>
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;
		if (key.Keycode != Key.Enter && key.Keycode != Key.KpEnter)
			return;
		if (_endTurnButton == null || !_endTurnButton.Visible || _endTurnButton.Disabled)
			return;
		if (StackWindowInteractive)
			return;
		if (PileViewer.IsOpen || (_logPopup?.Visible ?? false))
			return;

		if (_endTurnButton.Text == "Confirm Deployment")
			EmitSignal(SignalName.ConfirmDeploymentPressed);
		else
			EmitSignal(SignalName.EndTurnPressed);
		GetViewport().SetInputAsHandled();
	}

	private void BuildUI()
	{
		if (_built)
			return;
		_built = true;

		// V1 layout (combat_ui_v2 §5), with the turn panel moved under the enemy
		// roster on 2026-10-26: End Turn bottom-right,
		// log ticker + party chips bottom-left, hint + deck/grave flanking the
		// bottom-center hand, left panel slimmed to unit card + attunement.
		BuildRightColumn();
		BuildRightPanel();
		BuildTurnPanel();
		BuildPartyStrip();
		BuildLeftPanel();
		BuildBottomLeft();
		BuildBottomRight();
		BuildBottomCenter();
		BuildPopups();

		RedrawLog();

		if (_unitPending)
			ApplySelectedUnit(_pendingUnit, _pendingMana);

		if (_pendingIntel != null)
			BuildEnemyIntelRows(_pendingIntel);

		if (_deploymentModePending)
			ApplyDeploymentMode();

		// Roster replay (2026-07-09): RefreshEnemyRoster calls that arrived
		// before the build used to drop silently. The skip-deploy handoff's
		// roster load was lost until the next damage event re-refreshed it.
		if (_lastRosterEnemies != null)
			RefreshEnemyRoster(_lastRosterEnemies);

		// Phase banner / hint replay (2026-07-09): same pre-build drop.
		if (_lastPhaseText != null)
			SetPhaseText(_lastPhaseText);
		if (_lastHintText != null)
			SetHintText(_lastHintText);
		if (_lastObjectiveText != null)
			SetObjectiveText(_lastObjectiveText);
		if (_lastObjectiveTooltip != null)
			SetObjectiveTooltip(_lastObjectiveTooltip);
	}
	// ════════════════════════════════════════════════════════════════════
	// Left panel
	// ════════════════════════════════════════════════════════════════════

	private void BuildLeftPanel()
	{
		_leftPanel = new GlassPanel
		{
			Name = "LeftPanel",
			AnchorLeft = 0f,
			AnchorTop = 0f,
			AnchorRight = 0f,
			AnchorBottom = 0f,
			OffsetTop = TopInset + GlassEdgeMargin, // clear the global top bar when it shows
			OffsetLeft = GlassEdgeMargin,
			OffsetRight = LeftPanelWidth + GlassEdgeMargin,
			GrowHorizontal = Control.GrowDirection.End,
			GrowVertical = Control.GrowDirection.End,
		};
		_leftPanel.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		AddChild(_leftPanel);

		var margin = new MarginContainer { Name = "Margin" };
		margin.AddThemeConstantOverride("margin_left", PanelPadding);
		margin.AddThemeConstantOverride("margin_right", PanelPadding);
		margin.AddThemeConstantOverride("margin_top", PanelPadding);
		margin.AddThemeConstantOverride("margin_bottom", PanelPadding);
		margin.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
		_leftPanel.AddChild(margin);

		var vbox = new VBoxContainer { Name = "VBox" };
		vbox.AddThemeConstantOverride("separation", 6);
		margin.AddChild(vbox);

		// (The phase line lives in the turn panel; see BuildTurnPanel.)

		// ── Unit name ────────────────────────────────────────────────
		_unitNameLabel = MakeLabel("-", UITheme.FontSizeLarge, UITheme.TextPrimary);
		_unitNameLabel.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
		_unitNameLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_unitNameLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vbox.AddChild(_unitNameLabel);

		// ── HP bar ───────────────────────────────────────────────────
		vbox.AddChild(MakeBarRow("HP", BarHeight,
			out _hpBar, out _hpText,
			UITheme.StatBarHealth, UITheme.BgDeep));

		// ── MP bar ───────────────────────────────────────────────────
		vbox.AddChild(MakeBarRow("MP", ManaBarHeight,
			out _mpBar, out _mpText,
			UITheme.StatBarMana, UITheme.BgDeep));

		// ── Stat line ────────────────────────────────────────────────
		_statLine = MakeLabel("", UITheme.FontSizeSmall, UITheme.TextSecondary);
		_statLine.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(_statLine);

		// ── Stance (martial only) ────────────────────────────────────
		_stanceLine = MakeLabel("", UITheme.FontSizeSmall, UITheme.Gold);
		_stanceLine.HorizontalAlignment = HorizontalAlignment.Center;
		_stanceLine.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_stanceLine.Visible = false;
		vbox.AddChild(_stanceLine);

		// Action bar: the unit's non-card verbs with their AP cost. A pressed button
		// arms the action; the next click on a target performs it.
		_actionRow = new HBoxContainer { Name = "ActionRow", Visible = false };
		_actionRow.AddThemeConstantOverride("separation", 6);
		_actionRow.Alignment = BoxContainer.AlignmentMode.Center;
		vbox.AddChild(_actionRow);

		// ── Status icons ─────────────────────────────────────────────
		_statusIconRow = new HFlowContainer { Name = "StatusIcons" };
		_statusIconRow.AddThemeConstantOverride("h_separation", 4);
		_statusIconRow.AddThemeConstantOverride("v_separation", 3);
		_statusIconRow.Alignment = FlowContainer.AlignmentMode.Center;
		vbox.AddChild(_statusIconRow);

		// ── V2 inspect block (enemies only): behavior line, ability blocks,
		// role/faction line (combat_ui_v2 §7b) ───────────────────────
		_inspectBlock = new VBoxContainer { Name = "InspectBlock", Visible = false };
		_inspectBlock.AddThemeConstantOverride("separation", 4);
		vbox.AddChild(_inspectBlock);

		// Attunement slot, populated by SchoolAttunementUI.UseExternalContainer()
		vbox.AddChild(MakeDivider(UITheme.GlassLineDim));
		_attunementSection = new VBoxContainer { Name = "AttunementSection" };
		_attunementSection.AddThemeConstantOverride("separation", 4);
		_attunementSection.Visible = false;   // hidden until a school with an attunement is selected
		GD.Print($"[CombatUI] AttunementSection built: {_attunementSection != null}");
		vbox.AddChild(_attunementSection);

		// Almanac (class_identity_chronomancer_v1 §2c): the spells waiting to land.
		// Built once; SetAlmanac only retexts and shows or hides it.
		_almanacSection = new VBoxContainer { Name = "AlmanacSection", Visible = false };
		_almanacSection.AddThemeConstantOverride("separation", 2);
		_almanacSection.AddChild(MakeLabel("ALMANAC", UITheme.FontSizeSmall, ElementColors.Get("temporal")));
		_almanacText = MakeLabel("", UITheme.FontSizeSmall, UITheme.TextPrimary);
		_almanacText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_almanacSection.AddChild(_almanacText);
		vbox.AddChild(_almanacSection);

		// (V1: log, party chips, deck/grave, and End Turn all moved out; the
		// left column stops being a junk drawer. §5: log+party → bottom left,
		// deck/grave → flanking the hand, End Turn → bottom right.)
	}

	// ════════════════════════════════════════════════════════════════════
	// The turn panel: phase line, objective (or checklist), hint. It sat at the
	// top center until 2026-10-26, where a checklist covered the board; it now
	// rides the right column under the enemy roster.
	// ════════════════════════════════════════════════════════════════════

	private void BuildTurnPanel()
	{
		var banner = new GlassPanel { Name = "TurnPanel" };
		banner.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		_rightColumn.AddChild(banner);

		var margin = new MarginContainer { Name = "Margin" };
		margin.AddThemeConstantOverride("margin_left", PanelPadding);
		margin.AddThemeConstantOverride("margin_right", PanelPadding);
		margin.AddThemeConstantOverride("margin_top", 4);
		margin.AddThemeConstantOverride("margin_bottom", 4);
		banner.AddChild(margin);

		var vbox = new VBoxContainer { Name = "VBox" };
		vbox.AddThemeConstantOverride("separation", 2);
		margin.AddChild(vbox);

		_phaseLabel = MakeLabel("", UITheme.FontSizeNormal, UITheme.GlassTitle);
		_phaseLabel.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
		_phaseLabel.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(_phaseLabel);

		// O-track objective line. Sits ABOVE the hint deliberately: the hint is
		// chrome ("select a unit, move, cast"), the objective is what the fight
		// is for. Gold, because the only other gold thing on screen is the
		// expedition objective marker and they mean the same kind of thing.
		_objectiveLabel = MakeLabel("", UITheme.FontSizeSmall, UITheme.Gold);
		_objectiveLabel.Name = "ObjectiveLabel";
		_objectiveLabel.HorizontalAlignment = HorizontalAlignment.Left;   // a list reads from the left
		_objectiveLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_objectiveLabel.Visible = false;
		vbox.AddChild(_objectiveLabel);

		// Hint line rides the banner (V1 fix: its first home above the fan sat
		// exactly on the card tops, unreadable and mid-hand). V4's context
		// strip takes this slot later; the hint then moves or dies.
		_hintLabel = MakeLabel("", UITheme.FontSizeSmall, UITheme.GlassTextDim);
		_hintLabel.Name = "HintLabel";
		_hintLabel.HorizontalAlignment = HorizontalAlignment.Left;
		_hintLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vbox.AddChild(_hintLabel);

		// A line of its own, because every action rewrites the hint above.
		_elementHintLabel = MakeLabel($"Hold {UIContent.AltKey} to show element tiles.",
			UITheme.FontSizeSmall, UITheme.GlassTextDim);
		_elementHintLabel.Name = "ElementHintLabel";
		_elementHintLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_elementHintLabel.Visible = false;
		vbox.AddChild(_elementHintLabel);
	}

	// ════════════════════════════════════════════════════════════════════
	// V1: bottom-left holds party chips above a 3-line log ticker (click = full
	// history popup)
	// ════════════════════════════════════════════════════════════════════

	// Provinces 7f (PR42): the bottom-left block (the log ticker) is the Register's floor in a
	// fight: its slips and margin notes open above the block and grow up, clear of the left
	// panel and the hand.
	private Control _registerFloor;

	/// <summary>Tell the Register where it may speak: from under the top inset down to just
	/// above the bottom-left block, from the block's left edge. Again whenever the block
	/// moves or grows. The claim ends with this UI: the Register drops an owner that has
	/// left the tree.</summary>
	private void ClaimRegisterRegion()
	{
		if (_registerFloor == null || !IsInstanceValid(_registerFloor))
			return;
		Rect2 block = _registerFloor.GetGlobalRect();
		float top = TopInset + 8f;
		float bottom = block.Position.Y - 8f;
		RegisterManager.ClaimRegion(this,
			new Rect2(block.Position.X, top, 420f, Mathf.Max(0f, bottom - top)), growUp: true);
	}

	private void BuildBottomLeft()
	{
		var block = new VBoxContainer
		{
			Name = "BottomLeft",
			AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 1f, AnchorBottom = 1f,
			OffsetLeft = 12, OffsetRight = 12 + BottomLeftWidth,
			OffsetTop = -12, OffsetBottom = -12,
			GrowHorizontal = Control.GrowDirection.End,
			GrowVertical = Control.GrowDirection.Begin,
		};
		block.AddThemeConstantOverride("separation", 6);
		AddChild(block);
		// Provinces 7f (PR42): the Register speaks above this block (ClaimRegisterRegion).
		_registerFloor = block;
		block.ItemRectChanged += ClaimRegisterRegion;

		// (The party chips moved to the top-center strip on 2026-10-26; see BuildPartyStrip.)

		// Log ticker: 3 lines, panel-backed, clickable for full history.
		var logPanel = new PanelContainer { Name = "LogTicker" };
		logPanel.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle(quiet: true));
		block.AddChild(logPanel);

		var logMargin = new MarginContainer { Name = "Margin" };
		logMargin.AddThemeConstantOverride("margin_left", 8);
		logMargin.AddThemeConstantOverride("margin_right", 8);
		logMargin.AddThemeConstantOverride("margin_top", 4);
		logMargin.AddThemeConstantOverride("margin_bottom", 4);
		logPanel.AddChild(logMargin);

		_logBox = new VBoxContainer { Name = "LogBox" };
		_logBox.AddThemeConstantOverride("separation", 2);
		logMargin.AddChild(_logBox);

		_logLines = new Label[LogLineCount];
		for (int i = 0; i < LogLineCount; i++)
		{
			var lbl = MakeLabel("", UITheme.FontSizeSmall,
				i == LogLineCount - 1 ? UITheme.TextPrimary : UITheme.TextDim);
			lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			lbl.CustomMinimumSize = new Vector2(BottomLeftWidth - 20, 0);
			_logLines[i] = lbl;
			_logBox.AddChild(lbl);
		}

		// Click catcher: the whole ticker opens the scrollable history.
		var clickCatcher = new Button
		{
			Name = "LogClickCatcher",
			Flat = true,
			Text = "",
			TooltipText = "Click for full combat log",
			MouseFilter = Control.MouseFilterEnum.Stop,
		};
		clickCatcher.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		clickCatcher.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
		clickCatcher.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
		clickCatcher.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
		clickCatcher.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		clickCatcher.Pressed += OnLogTickerPressed;
		logPanel.AddChild(clickCatcher);
	}

	// ════════════════════════════════════════════════════════════════════
	// V1: bottom-right holds End Turn / Confirm Deployment, standard tactics
	// corner position
	// ════════════════════════════════════════════════════════════════════

	private void BuildBottomRight()
	{
		var block = new VBoxContainer
		{
			Name = "BottomRight",
			AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
			OffsetLeft = -12 - EndTurnWidth, OffsetRight = -12,
			OffsetTop = -12, OffsetBottom = -12,
			GrowHorizontal = Control.GrowDirection.Begin,
			GrowVertical = Control.GrowDirection.Begin,
		};
		block.AddThemeConstantOverride("separation", 6);
		AddChild(block);

		// Consumables (2026-08-13): the scroll satchel, beside End Turn.
		// Combat is the only place actives fire (v1: "actives are scrolls").
		_scrollsButton = new Button
		{
			Name = "ScrollsButton",
			Text = "Satchel",
			TooltipText = "Use a consumable on the selected unit (one per unit per turn)",
			CustomMinimumSize = new Vector2(110, 48),
		};
		_scrollsButton.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
		UITheme.ApplyGlassButtonStyle(_scrollsButton);
		_scrollsButton.Pressed += () => EmitSignal(SignalName.ScrollsPressed);
		block.AddChild(_scrollsButton);

		_endTurnButton = new Button
		{
			Name = "EndTurnButton",
			Text = "End Turn",
			TooltipText = "Enter",
			CustomMinimumSize = new Vector2(EndTurnWidth, 48),
		};
		StyleEndTurnButton(_endTurnButton);
		_endTurnButton.Pressed += () =>
		{
			if (_endTurnButton.Text == "Confirm Deployment")
				EmitSignal(SignalName.ConfirmDeploymentPressed);
			else
				EmitSignal(SignalName.EndTurnPressed);
		};
		block.AddChild(_endTurnButton);

		// §7c: always-reachable stop toggles. Without these, a stop could only
		// be set from the stack panel, which never opens unless a stop is
		// already set or a Reflex is in hand (chicken-and-egg). Anchored above
		// the End Turn stack, wider than EndTurnWidth so the row fits; hidden
		// while the stack panel (which carries its own mirrored set) is up.
		_stopsBar = new HBoxContainer
		{
			Name = "StackStopsBar",
			AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
			OffsetLeft = -12 - 300, OffsetRight = -12,
			OffsetTop = -12 - 112 - 26, OffsetBottom = -12 - 112,   // clear of Satchel + End Turn (102 tall)
			GrowHorizontal = Control.GrowDirection.Begin,
			GrowVertical = Control.GrowDirection.Begin,
			Alignment = BoxContainer.AlignmentMode.End,
		};
		_stopsBar.AddThemeConstantOverride("separation", 6);
		AddChild(_stopsBar);
		AddStopToggleSet(_stopsBar);
		BuildWithdrawBar();   // C1
	}

	// ════════════════════════════════════════════════════════════════════
	// V1: bottom-center holds the hint line above the fan, deck/grave flanking it
	// ════════════════════════════════════════════════════════════════════

	private void BuildBottomCenter()
	{
		// (V1 fix: the hint line moved into the top banner; above the fan it
		// sat on the card tops.)

		// Deck / Grave counters flank the fan left/right (§5), placed just
		// INSIDE the hand reserves so they never collide with cards, the
		// bottom-left block, or the End Turn corner (see UITheme tiling note).
		_deckButton = MakeSmallButton("Deck");
		_deckButton.Name = "DeckButton";
		UITheme.ApplyGlassButtonStyle(_deckButton);
		_deckButton.AnchorLeft = 0f; _deckButton.AnchorRight = 0f;
		_deckButton.AnchorTop = 1f; _deckButton.AnchorBottom = 1f;
		_deckButton.OffsetLeft = UITheme.HandReserveLeft - 8 - FlankButtonWidth;
		_deckButton.OffsetRight = UITheme.HandReserveLeft - 8;
		_deckButton.OffsetTop = -52; _deckButton.OffsetBottom = -14;
		_deckButton.GrowVertical = Control.GrowDirection.Begin;
		_deckButton.TooltipText = "Show the cards left in your deck.";
		_deckButton.Pressed += OnDeckButtonPressed;
		AddChild(_deckButton);

		_graveButton = MakeSmallButton("Grave");
		_graveButton.Name = "GraveButton";
		UITheme.ApplyGlassButtonStyle(_graveButton);
		_graveButton.AnchorLeft = 1f; _graveButton.AnchorRight = 1f;
		_graveButton.AnchorTop = 1f; _graveButton.AnchorBottom = 1f;
		_graveButton.OffsetLeft = -(UITheme.HandReserveRight - 8);
		_graveButton.OffsetRight = -(UITheme.HandReserveRight - 8 - FlankButtonWidth);
		_graveButton.OffsetTop = -52; _graveButton.OffsetBottom = -14;
		_graveButton.GrowHorizontal = Control.GrowDirection.Begin;
		_graveButton.GrowVertical = Control.GrowDirection.Begin;
		_graveButton.TooltipText = "Show the cards in your grave.";
		_graveButton.Pressed += OnGraveButtonPressed;
		AddChild(_graveButton);
	}

	// ════════════════════════════════════════════════════════════════════
	// Right column: the enemy roster, then the turn panel under it
	// ════════════════════════════════════════════════════════════════════

	/// <summary>The top-right column. It carries the anchors; the roster and the turn panel
	/// stack inside it, so the turn panel follows the roster down as enemies arrive.</summary>
	private void BuildRightColumn()
	{
		_rightColumn = new VBoxContainer
		{
			Name = "RightColumn",
			AnchorLeft = 1f,
			AnchorTop = 0f,
			AnchorRight = 1f,
			AnchorBottom = 0f,
			OffsetTop = TopInset + GlassEdgeMargin, // clear the global top bar when it shows
			OffsetLeft = -RightColumnWidth - GlassEdgeMargin,
			OffsetRight = -GlassEdgeMargin,
			GrowHorizontal = Control.GrowDirection.Begin,
			GrowVertical = Control.GrowDirection.End,
		};
		_rightColumn.AddThemeConstantOverride("separation", 8);
		AddChild(_rightColumn);
	}

	private void BuildRightPanel()
	{
		_rightPanel = new GlassPanel { Name = "RightPanel" };
		_rightPanel.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		_rightColumn.AddChild(_rightPanel);

		var margin = new MarginContainer { Name = "Margin" };
		margin.AddThemeConstantOverride("margin_left", PanelPadding);
		margin.AddThemeConstantOverride("margin_right", PanelPadding);
		margin.AddThemeConstantOverride("margin_top", PanelPadding);
		margin.AddThemeConstantOverride("margin_bottom", PanelPadding);
		_rightPanel.AddChild(margin);

		var vbox = new VBoxContainer { Name = "VBox" };
		vbox.AddThemeConstantOverride("separation", 4);
		margin.AddChild(vbox);

		var header = MakeLabel("Enemies", UITheme.FontSizeNormal, UITheme.GlassHostileTitle);
		header.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
		header.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(header);

		vbox.AddChild(MakeDivider(UITheme.GlassLineDim));

		_enemyRosterBox = new VBoxContainer { Name = "EnemyRoster" };
		_enemyRosterBox.AddThemeConstantOverride("separation", 5);
		vbox.AddChild(_enemyRosterBox);
	}

	// ════════════════════════════════════════════════════════════════════
	// Popups
	// ════════════════════════════════════════════════════════════════════

	private void BuildPopups()
	{
		// V1: full combat-log history (ticker click).
		_logPopup = new PopupPanel { Name = "LogPopup" };
		_logHistoryList = new ItemList { Name = "LogHistoryList" };
		_logHistoryList.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_logHistoryList.CustomMinimumSize = new Vector2(520, 420);
		_logPopup.AddChild(_logHistoryList);
		AddChild(_logPopup);
	}

	// ════════════════════════════════════════════════════════════════════
	// Public API, called by CombatManager
	// ════════════════════════════════════════════════════════════════════

	// ── Phase / hint ─────────────────────────────────────────────────────

	// Pending-replay (2026-07-09): phase/hint pushed before BuildUI used to
	// drop silently. Skip-deploy launches showed a blank top banner all of
	// round 1 (RefreshPhaseUI fires from the handoff, pre-build; the next
	// re-push only comes at the round-2 phase change).
	private string _lastPhaseText;
	private string _lastHintText;
	private string _lastObjectiveText;
	private string _lastObjectiveTooltip;

	public void SetPhaseText(string text)
	{
		_lastPhaseText = text;
		if (_phaseLabel != null)
			_phaseLabel.Text = text.ToUpper();
	}

	/// <summary>O-track: set the mission line. Empty string hides it. Carries
	/// the same pending-replay guard as the phase and hint lines - anything
	/// pushed before the deferred BuildUI would otherwise no-op silently,
	/// and the objective is pushed from QueueEncounterFromContext, which
	/// runs well before the UI exists.</summary>
	public void SetObjectiveText(string text)
	{
		_lastObjectiveText = text ?? "";
		if (_objectiveLabel == null)
			return;
		_objectiveLabel.Text = _lastObjectiveText;
		_objectiveLabel.Visible = _lastObjectiveText.Length > 0;
	}

	/// <summary>The objective line's hover text (the Sundering: what the sentence is, what it
	/// holds, and the traitor's spell). Empty clears it, and the line stops taking the mouse.</summary>
	public void SetObjectiveTooltip(string text)
	{
		_lastObjectiveTooltip = text ?? "";
		if (_objectiveLabel == null)
			return;
		_objectiveLabel.TooltipText = _lastObjectiveTooltip;
		_objectiveLabel.MouseFilter = _lastObjectiveTooltip.Length > 0
			? Control.MouseFilterEnum.Pass
			: Control.MouseFilterEnum.Ignore;
	}

	/// <summary>Shows or hides the turn controls in the bottom-right corner (End Turn, the
	/// satchel and the stops): hidden while there are no turns, from the Sundering's last clause
	/// through its frozen hall (S2, CombatManager.Sundering.cs).</summary>
	public void SetTurnControlsVisible(bool visible)
	{
		var block = GetNodeOrNull<Control>("BottomRight");
		if (block != null)
			block.Visible = visible;
		if (_endTurnButton != null)
			_endTurnButton.Visible = visible;
	}

	// ── C1: Withdraw (docs/combat_c1_break_withdraw_outcome_v1.md) ───────────
	// A small stack above the stop toggles: the reason line, then the button.
	// CombatManager pushes its state on a slow tick (CombatManager.Outcome.cs), so
	// nothing here needs a pending replay: a call before the build is repeated.

	private VBoxContainer _withdrawBar;
	private Button _withdrawButton;
	private Label _withdrawReason;

	private void BuildWithdrawBar()
	{
		_withdrawBar = new VBoxContainer
		{
			Name = "WithdrawBar",
			AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
			OffsetLeft = -12 - 300, OffsetRight = -12,
			OffsetTop = -12 - 112 - 26 - 8, OffsetBottom = -12 - 112 - 26 - 8,   // just above the stop toggles
			GrowHorizontal = Control.GrowDirection.Begin,
			GrowVertical = Control.GrowDirection.Begin,
			Alignment = BoxContainer.AlignmentMode.End,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		_withdrawBar.AddThemeConstantOverride("separation", 4);
		AddChild(_withdrawBar);
		BuildPowers(_withdrawBar);

		// The reason a disabled button is disabled, in visible text (CLAUDE.md).
		_withdrawReason = MakeLabel("", UITheme.FontSizeSmall, UITheme.Gold);
		_withdrawReason.Name = "WithdrawReason";
		_withdrawReason.HorizontalAlignment = HorizontalAlignment.Right;
		_withdrawReason.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_withdrawReason.CustomMinimumSize = new Vector2(300, 0);
		_withdrawReason.MouseFilter = Control.MouseFilterEnum.Ignore;
		_withdrawReason.Visible = false;
		_withdrawBar.AddChild(_withdrawReason);

		_withdrawButton = new Button
		{
			Name = "WithdrawButton",
			Text = "Withdraw",
			CustomMinimumSize = new Vector2(EndTurnWidth, 36),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Visible = false,
		};
		_withdrawButton.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
		UITheme.ApplyGlassButtonStyle(_withdrawButton);
		_withdrawButton.Pressed += () => EmitSignal(SignalName.WithdrawPressed);
		_withdrawBar.AddChild(_withdrawButton);
	}

	/// <summary>Shows, enables and labels the Withdraw button. <paramref name="reason"/> is the
	/// line above it: why it is disabled, or what confirming will cost. Empty hides the line.</summary>
	public void SetWithdrawState(bool offered, bool enabled, string label, string reason)
	{
		if (_withdrawBar == null || _withdrawButton == null || _withdrawReason == null)
			return;
		_withdrawButton.Visible = offered;
		_withdrawButton.Disabled = !enabled;
		if (_withdrawButton.Text != label)
			_withdrawButton.Text = label;
		string line = offered ? reason ?? "" : "";
		if (_withdrawReason.Text != line)
			_withdrawReason.Text = line;
		_withdrawReason.Visible = line.Length > 0;
	}

	// ── The finale's one-use powers (docs/convergence_finale_v3_siege.md, section 6) ─────
	// A button above Withdraw that opens the list: each power's name, uses left and rule.

	private const int PowersListHeight = 380;

	private Button _powersButton;
	private PanelContainer _powersPanel;
	private VBoxContainer _powersList;

	private void BuildPowers(VBoxContainer bar)
	{
		_powersPanel = new PanelContainer { Name = "PowersPanel", Visible = false };
		_powersPanel.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		var scroll = new ScrollContainer
		{
			CustomMinimumSize = new Vector2(300, PowersListHeight),
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
		};
		_powersPanel.AddChild(scroll);
		_powersList = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		_powersList.AddThemeConstantOverride("separation", 8);
		scroll.AddChild(_powersList);
		bar.AddChild(_powersPanel);

		_powersButton = new Button
		{
			Name = "PowersButton",
			CustomMinimumSize = new Vector2(EndTurnWidth, 36),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Visible = false,
		};
		_powersButton.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
		UITheme.ApplyGlassButtonStyle(_powersButton);
		_powersButton.Pressed += () => _powersPanel.Visible = !_powersPanel.Visible;
		bar.AddChild(_powersButton);
	}

	/// <summary>Shows the one-use powers, or hides the button when there are none.
	/// <paramref name="ready"/> is false while the player cannot act.</summary>
	public void SetPowers(List<ConvergencePowers.Power> powers, bool ready)
	{
		if (_powersButton == null || _powersList == null)
			return;
		int left = 0;
		foreach (Node old in _powersList.GetChildren())
		{
			_powersList.RemoveChild(old);
			old.QueueFree();
		}
		if (!ready)
			_powersList.AddChild(PowerLabel("You can use a power only on your turn, once your last action is finished.", UITheme.Gold));
		foreach (ConvergencePowers.Power power in powers)
		{
			left += power.Uses;
			string id = power.Id;
			var use = new Button
			{
				Text = power.Uses == 0 ? $"{power.Name}: used up" : $"{power.Name}: {power.Uses} {(power.Uses == 1 ? "use" : "uses")} left",
				Disabled = !ready || power.Uses == 0,
			};
			use.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
			UITheme.ApplyGlassButtonStyle(use);
			use.Pressed += () =>
			{
				_powersPanel.Visible = false;
				EmitSignal(SignalName.PowerPressed, id);
			};
			_powersList.AddChild(use);
			_powersList.AddChild(PowerLabel(power.Rule, UITheme.TextSecondary));
		}
		_powersButton.Text = $"Powers ({left})";
		_powersButton.Visible = powers.Count > 0;
		if (powers.Count == 0)
			_powersPanel.Visible = false;
	}

	private Label PowerLabel(string text, Color color)
	{
		Label label = MakeLabel(text, UITheme.FontSizeSmall, color);
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		return label;
	}

	public void SetHintText(string text)
	{
		_lastHintText = text;
		if (_hintLabel != null)
			_hintLabel.Text = text;
	}

	/// <summary>Shows or hides the line about holding Alt. CombatManager repeats this on its
	/// slow tick, so a call before the build needs no replay.</summary>
	public void SetElementHintVisible(bool visible)
	{
		if (_elementHintLabel != null)
			_elementHintLabel.Visible = visible;
	}

	// ── V3: the stack panel (§7c); replaces the U3 interim prompt ──────────
	// Compact vertical strip, center-right above the hand: pending stack
	// objects top-down (source · name · one-line effect), resolving object
	// highlighted. Interactive only while the player holds priority; during
	// auto-pass it plays through with ZERO input.

	private PanelContainer _stackPanel;
	private VBoxContainer _stackList;
	private Button _stackPassBtn;
	private Button _stackRespondBtn;   // §7c: explicit Respond affordance
	private HBoxContainer _stopsBar;   // §7c: always-visible stop toggles (main HUD)

	private void EnsureStackPanel()
	{
		if (_stackPanel != null)
			return;

		_stackPanel = new PanelContainer
		{
			Name = "StackPanel",
			AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
			OffsetLeft = -12 - 320, OffsetRight = -12,
			// §7c: taller than the v1 strip (stop-toggle row + Respond/Pass row).
			OffsetTop = -12 - 462, OffsetBottom = -12 - 112,   // sits above Satchel; at -80 it covered it
			GrowHorizontal = Control.GrowDirection.Begin,
			GrowVertical = Control.GrowDirection.Begin,
			Visible = false,
		};
		_stackPanel.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		AddChild(_stackPanel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 8);
		margin.AddThemeConstantOverride("margin_right", 8);
		margin.AddThemeConstantOverride("margin_top", 6);
		margin.AddThemeConstantOverride("margin_bottom", 6);
		_stackPanel.AddChild(margin);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 4);
		margin.AddChild(vbox);

		var header = MakeLabel("─ THE STACK ─", UITheme.FontSizeSmall, UITheme.Gold);
		header.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(header);

		// §7c stops: per-trigger-type toggles in the strip header, the
		// digital-card-game full-control pattern. Persist via PlayerSession.
		var stopRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		stopRow.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(stopRow);

		AddStopToggleSet(stopRow);

		_stackList = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		_stackList.AddThemeConstantOverride("separation", 3);
		vbox.AddChild(_stackList);

		// §7c: Respond + Pass. Respond is the explicit affordance, enabled only
		// when a castable Reflex is actually in a hand; it pulls that unit's
		// hand up (casting stays drag-to-cast). Pass surrenders priority.
		var btnRow = new HBoxContainer();
		btnRow.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(btnRow);

		_stackRespondBtn = new Button
		{
			Text = "Respond",
			CustomMinimumSize = new Vector2(0, 32),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
		};
		UITheme.ApplyGlassButtonStyle(_stackRespondBtn);
		_stackRespondBtn.Pressed += () => EmitSignal(SignalName.PriorityRespondPressed);
		btnRow.AddChild(_stackRespondBtn);

		_stackPassBtn = new Button
		{
			Text = "Pass",
			CustomMinimumSize = new Vector2(0, 32),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
		};
		UITheme.ApplyGlassButtonStyle(_stackPassBtn, isPrimary: true);
		_stackPassBtn.Pressed += () => EmitSignal(SignalName.PriorityPassPressed);
		btnRow.AddChild(_stackPassBtn);
	}

	// §7c stop toggles exist in TWO places: the stack-panel header and the
	// always-visible bottom-right bar (you must be able to arm a stop BEFORE
	// a window exists; without one set and no Reflex in hand, the stack
	// auto-passes and the panel's own toggles are unreachable). All instances
	// write the same PlayerSession flags and stay mirrored via SyncStopToggles.
	private readonly List<(CheckBox cb, System.Func<bool> read)> _stopToggles = new();

	// ── Consumables (2026-08-13): the scroll satchel popup ────────────────

	/// <summary>One row of the satchel: definition-grouped with a count.</summary>
	public readonly struct ConsumableEntry
	{
		public readonly string InstanceId;   // one instance to consume on pick
		public readonly string Label;        // "Healing Draught ×3: restore 8 HP"
		public ConsumableEntry(string instanceId, string label)
		{ InstanceId = instanceId; Label = label; }
	}

	/// <summary>Show (or replace) the satchel popup above the Scrolls button.
	/// Empty list shows the empty line. Manager owns eligibility; this only
	/// renders what it is handed and reports the pick.</summary>
	public void ShowConsumableList(List<ConsumableEntry> entries, string gateNote)
	{
		CloseConsumableList();

		_consumablePopup = new PanelContainer
		{
			Name = "ConsumablePopup",
			// Centred and wide: it was a narrow box tucked beside End Turn, which made the
			// items read as an afterthought.
			AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
			GrowHorizontal = Control.GrowDirection.Both,
			GrowVertical = Control.GrowDirection.Both,
			CustomMinimumSize = new Vector2(520, 0),
		};
		_consumablePopup.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle());
		AddChild(_consumablePopup);

		var margins = new MarginContainer();
		margins.AddThemeConstantOverride("margin_left", 20);
		margins.AddThemeConstantOverride("margin_right", 20);
		margins.AddThemeConstantOverride("margin_top", 16);
		margins.AddThemeConstantOverride("margin_bottom", 16);
		_consumablePopup.AddChild(margins);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		margins.AddChild(vbox);

		var head = new HBoxContainer();
		vbox.AddChild(head);
		var title = MakeLabel("Satchel", UITheme.FontSizeLarge, UITheme.GlassTitle);
		title.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
		title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		head.AddChild(title);
		var close = new Button { Text = "Close", CustomMinimumSize = new Vector2(88, 36) };
		UITheme.ApplyGlassButtonStyle(close);
		close.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
		close.Pressed += CloseConsumableList;
		head.AddChild(close);

		if (!string.IsNullOrEmpty(gateNote))
		{
			Label gate = MakeLabel(gateNote, UITheme.FontSizeNormal, UITheme.TextSecondary);
			gate.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			vbox.AddChild(gate);
		}

		if (entries == null || entries.Count == 0)
			vbox.AddChild(MakeLabel("The satchel is empty.", UITheme.FontSizeNormal, UITheme.TextSecondary));
		else
		{
			foreach (var e in entries)
			{
				var btn = new Button
				{
					Text = e.Label,
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
					CustomMinimumSize = new Vector2(0, 44),
				};
				btn.AddThemeFontSizeOverride("font_size", UITheme.FontSizeNormal);
				UITheme.ApplyGlassButtonStyle(btn);
				string captured = e.InstanceId;
				btn.Pressed += () => EmitSignal(SignalName.UseConsumablePressed, captured);
				vbox.AddChild(btn);
			}
		}
	}

	public void CloseConsumableList()
	{
		_consumablePopup?.QueueFree();
		_consumablePopup = null;
	}

	/// <summary>Adds the standard "stop: Strikes/Abilities/Items" toggle set.</summary>
	private void AddStopToggleSet(HBoxContainer parent)
	{
		parent.AddChild(MakeLabel("stop:", UITheme.FontSizeSmall - 1, UITheme.TextDim));
		MakeStopToggle(parent, "Strikes",
			"Always open a window before an enemy strike resolves",
			() => PlayerSession.StopOnStrikes, v => SettingsManager.SetStackStop(() => PlayerSession.StopOnStrikes = v));
		MakeStopToggle(parent, "Abilities",
			"Always open a window before an enemy triggered ability resolves",
			() => PlayerSession.StopOnEnemyAbilities, v => SettingsManager.SetStackStop(() => PlayerSession.StopOnEnemyAbilities = v));
		MakeStopToggle(parent, "Items",
			"Always open a window before an item proc resolves",
			() => PlayerSession.StopOnItemProcs, v => SettingsManager.SetStackStop(() => PlayerSession.StopOnItemProcs = v));
	}

	/// <summary>One §7c stop toggle: small CheckBox writing straight to its
	/// PlayerSession flag, and kept with the player's settings (SetStackStop).</summary>
	private void MakeStopToggle(HBoxContainer parent, string text, string tooltip,
		System.Func<bool> read, System.Action<bool> write)
	{
		var cb = new CheckBox
		{
			Text = text,
			ButtonPressed = read(),
			TooltipText = tooltip,
		};
		cb.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall - 1);
		cb.Toggled += pressed => { write(pressed); SyncStopToggles(); };
		parent.AddChild(cb);
		_stopToggles.Add((cb, read));
	}

	/// <summary>Mirrors every stop CheckBox to its PlayerSession flag without
	/// re-firing Toggled (SetPressedNoSignal), so the two sets never diverge.</summary>
	private void SyncStopToggles()
	{
		foreach (var (cb, read) in _stopToggles)
			if (IsInstanceValid(cb))
				cb.SetPressedNoSignal(read());
	}

	/// <summary>Renders the strip from top-of-stack down. <paramref name="items"/>
	/// = (source, name, effect); index 0 is the top (resolving next, highlighted).
	/// <paramref name="interactive"/> shows the Respond/Pass row (player holds
	/// priority); otherwise the strip is display-only and plays through with zero
	/// input. <paramref name="canRespond"/> enables Respond; false greys it out
	/// (window opened by a stop, no castable Reflex in hand).</summary>
	public void ShowStackStrip(List<(string source, string name, string effect)> items, bool interactive,
		bool canRespond = false)
	{
		EnsureStackPanel();

		foreach (Node child in _stackList.GetChildren())
			child.QueueFree();

		for (int i = 0; i < items.Count; i++)
		{
			var (source, name, effect) = items[i];
			bool top = i == 0;

			var line1 = MakeLabel($"{name} · {source}", UITheme.FontSizeSmall,
				top ? UITheme.Gold : UITheme.TextSecondary);
			_stackList.AddChild(line1);

			if (!string.IsNullOrEmpty(effect))
			{
				var line2 = MakeLabel(effect, UITheme.FontSizeSmall - 1,
					top ? UITheme.TextPrimary : UITheme.TextDim);
				line2.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				_stackList.AddChild(line2);
			}

			if (i < items.Count - 1)
				_stackList.AddChild(MakeDivider(UITheme.GlassLineDim));
		}

		_stackPassBtn.Visible = interactive;
		_stackRespondBtn.Visible = interactive;
		_stackRespondBtn.Disabled = !canRespond;
		_stackRespondBtn.TooltipText = canRespond
			? "Bring up the responder's hand"
			: "No castable Reflex-speed card in hand";
		_stackPanel.Visible = items.Count > 0;

		// The panel carries its own stop toggles and overlaps the main-HUD bar,
		// so keep exactly one set on screen. SyncStopToggles so the panel's set
		// reflects flags flipped on the bar since the panel last showed.
		SyncStopToggles();
		if (_stopsBar != null)
			_stopsBar.Visible = !_stackPanel.Visible;
	}

	public void HideStackStrip()
	{
		if (_stackPanel != null)
			_stackPanel.Visible = false;
		if (_stopsBar != null)
			_stopsBar.Visible = true;
	}

	/// <summary>True while the strip is interactive; the Enter-to-end-turn guard
	/// reads this so Enter can never blind-pass a stack window.</summary>
	public bool StackWindowInteractive =>
		_stackPanel != null && _stackPanel.Visible && _stackPassBtn.Visible;

	// ── Deployment mode ──────────────────────────────────────────────────

	public void SetDeploymentMode(bool isDeployment)
	{
		_pendingDeploymentMode = isDeployment;
		_deploymentModePending = true;
		if (_endTurnButton != null)
			ApplyDeploymentMode();
	}

	private void ApplyDeploymentMode()
	{
		_endTurnButton.Text = _pendingDeploymentMode
			? "Confirm Deployment"
			: "End Turn";
		_deploymentModePending = false;
	}

	// ── Selected unit panel ──────────────────────────────────────────────

	// The panel keeps the last unit it showed while nothing is selected (the enemy turn
	// clears the selection), so it does not blank to a dash between turns.
	private Unit _lastShownUnit;
	private int _lastShownMana;

	public void ShowSelectedUnit(Unit unit, int mana)
	{
		if (unit != null)
		{
			_lastShownUnit = unit;
			_lastShownMana = mana;
		}
		else if (_lastShownUnit != null && IsInstanceValid(_lastShownUnit)
				 && _lastShownUnit.Stats != null && _lastShownUnit.Stats.IsAlive)
		{
			unit = _lastShownUnit;
			mana = _lastShownMana;
		}
		if (_unitNameLabel == null)
		{
			_pendingUnit = unit;
			_pendingMana = mana;
			_unitPending = true;
			return;
		}
		_unitPending = false;
		ApplySelectedUnit(unit, mana);
	}

	private void ApplySelectedUnit(Unit unit, int mana)
	{
		if (_unitNameLabel == null)
			return;

		if (unit == null)
		{
			_unitNameLabel.Text = "-";
			_unitNameLabel.Modulate = UITheme.TextPrimary;
			if (_hpBar != null)
				SetHpBarWithered(_hpBar, 0, 1, 0, UITheme.StatBarHealth, UITheme.BgDeep);
			if (_mpBar != null)
				_mpBar.Visible = false;
			if (_mpText != null)
				_mpText.Visible = false;
			if (_statLine != null)
				_statLine.Text = "";
			if (_stanceLine != null)
				_stanceLine.Visible = false;
			ClearStatusIcons();
			RefreshInspectBlock(null, false);   // V2: hide enemy blocks
			return;
		}

		bool isEnemy = !unit.IsPlayerControlled;

		_unitNameLabel.Text = isEnemy ? $"[Enemy]  {unit.Name}" : unit.Name;
		_unitNameLabel.Modulate = isEnemy ? UITheme.Danger : UITheme.TextPrimary;

		int hpWither = Mathf.Max(0, unit.Stats.WitheredMaxHp);
		int hpOrigMax = Mathf.Max(1, unit.Stats.MaxHealth + hpWither);
		float hpPct = Mathf.Clamp((float)unit.Stats.Health / hpOrigMax, 0f, 1f);
		Color hpCol = hpPct > 0.5f
			? UITheme.Success.Lerp(UITheme.Warning, (1f - hpPct) * 2f)
			: UITheme.Warning.Lerp(UITheme.Danger, (0.5f - hpPct) * 2f);
		SetHpBarWithered(_hpBar, unit.Stats.Health, unit.Stats.MaxHealth, hpWither, hpCol, UITheme.BgDeep);
		if (_hpText != null)
			_hpText.Text = hpWither > 0
				? $"{unit.Stats.Health}/{unit.Stats.MaxHealth} (−{hpWither})"
				: $"{unit.Stats.Health}/{unit.Stats.MaxHealth}";

		bool hasMana = unit.Stats.MaxMana > 0;
		if (_mpBar != null)
			_mpBar.Visible = hasMana;
		if (_mpText != null)
			_mpText.Visible = hasMana;
		if (hasMana)
		{
			SetBar(_mpBar, unit.Stats.MaxMana, mana, UITheme.ArcaneBlue, UITheme.BgDeep);
			if (_mpText != null)
				_mpText.Text = $"{mana}/{unit.Stats.MaxMana}";
		}

		if (_statLine != null)
		{
			string apPips = "";
			if (!isEnemy)
				for (int i = 0; i < unit.MaxActionPoints; i++)
					apPips += i < unit.CurrentActionPoints ? "●" : "○";

			string armor = unit.Stats.Armor > 0 ? $"Armor {unit.Stats.Armor}  " : "";
			string shield = unit.Stats.Shield > 0 ? $"Shield {unit.Stats.Shield}  " : "";
			// Cover = cover armour left this turn: only bolts from behind the wall spend it.
			string cover = unit.Stats.CoverArmor > 0 ? $"Cover {unit.Stats.CoverArmor}  " : "";
			// A manned castle station: the bonus is live on the normal attack.
			string station = !string.IsNullOrEmpty(unit.StationLabel) ? $"{unit.StationLabel}  " : "";
			string ap = !isEnemy && unit.MaxActionPoints > 0 ? $"AP {apPips}  " : "";
			// Speed = the real per-move reach (MoveRange + movespeed grants, adjusted for
			// rooted/slowed), the same value every movement path uses. Shows base→eff
			// when buffed/debuffed so Dash/Imbue/stance changes are visible.
			int spdEff = unit.EffectiveMoveRange;
			string spd = spdEff != unit.MoveRange
				? $"Speed {unit.MoveRange}→{spdEff}"
				: $"Speed {unit.MoveRange}";
			_statLine.Text = $"{armor}{shield}{cover}{station}{ap}{spd}";
		}

		if (_stanceLine != null)
		{
			if (!isEnemy && unit.IsMartial && unit.ActiveStance != null)
			{
				// Edge (spec v1 §3): the count rides the stance line as pips, and the
				// stance's own Edge trigger text is the tooltip. Levies and wildlife
				// (MaxEdge 0) keep the bare stance tag.
				string edge = "";
				if (unit.MaxEdge > 0)
				{
					string pips = "";
					for (int i = 0; i < unit.MaxEdge; i++)
						pips += i < unit.Edge ? "◆" : "◇";
					edge = $"   Edge {pips} {unit.Edge}/{unit.MaxEdge}";
				}
				_stanceLine.Text = $"[{unit.ActiveStance.DisplayName}]{edge}";
				_stanceLine.TooltipText = unit.ActiveStance.Description;
				_stanceLine.MouseFilter = Control.MouseFilterEnum.Pass;
				_stanceLine.Visible = true;
			}
			else
			{
				_stanceLine.Visible = false;
			}
		}

		RefreshActionRow(unit, isEnemy);

		RefreshStatusIcons(unit);
		RefreshInspectBlock(unit, isEnemy);
	}

	/// <summary>Rebuilds the action bar for the selected unit from ActionProvider.
	/// Hidden for enemies and units with no non-card actions.</summary>
	private void RefreshActionRow(Unit unit, bool isEnemy)
	{
		if (_actionRow == null)
			return;
		foreach (Node child in _actionRow.GetChildren())
			child.QueueFree();
		var actions = !isEnemy && unit != null && ActionProvider != null ? ActionProvider(unit) : null;
		bool show = actions != null && actions.Count > 0;
		_actionRow.Visible = show;
		if (!show)
			return;
		foreach (var a in actions)
		{
			var btn = new Button
			{
				Text = a.Armed ? $"▸ {a.Label}" : a.Label,
				Disabled = !a.Enabled,
				TooltipText = a.Tooltip,
			};
			btn.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall - 1);
			UITheme.ApplyGlassButtonStyle(btn, isPrimary: a.Armed);
			int kind = (int)a.Kind;
			btn.Pressed += () => EmitSignal(SignalName.UnitActionRequested, kind);
			_actionRow.AddChild(btn);
		}
	}

	/// <summary>V2 (§7b): three enemy-only blocks. Plain-language behavior line
	/// from BehaviorKey + tags, one block per ability (icon, name, intel), and
	/// the role/faction line. Strings live in UIContent (content, not code).</summary>
	private void RefreshInspectBlock(Unit unit, bool isEnemy)
	{
		if (_inspectBlock == null)
			return;

		foreach (Node child in _inspectBlock.GetChildren())
			child.QueueFree();

		if (!isEnemy)
		{
			_inspectBlock.Visible = false;
			return;
		}
		_inspectBlock.Visible = true;

		_inspectBlock.AddChild(MakeDivider(UITheme.GlassLineDim));

		// Behavior line: rules and reach, plain language.
		var behavior = MakeLabel(
			UIContent.DescribeBehavior(unit.BehaviorKey, unit.BehaviorTags),
			UITheme.FontSizeSmall, UITheme.TextSecondary);
		behavior.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_inspectBlock.AddChild(behavior);

		// One block per ability: icon + name, then the telegraph sentence.
		// §8 ability state (2026-07-17): the "current state" line, a live
		// use-count for stacking/fired abilities (Requiem: "×2 this combat").
		foreach (var ab in unit.Abilities)
		{
			int uses = AbilityUseCount(unit, ab.Key);
			var nameLine = MakeLabel(
				uses > 0
					? $"{UIContent.AbilityIcon(ab.Key)} {ab.Name} ×{uses}"
					: $"{UIContent.AbilityIcon(ab.Key)} {ab.Name}",
				UITheme.FontSizeSmall, UITheme.Gold);
			_inspectBlock.AddChild(nameLine);

			// §5d: never blank. The authored line wins; UIContent carries the floor
			// so a key can no longer ship with no player-facing sentence at all.
			string abLine = UIContent.DescribeAbility(ab.Key, ab.IntelDescription);
			if (!string.IsNullOrEmpty(abLine))
			{
				var intel = MakeLabel(abLine, UITheme.FontSizeSmall, UITheme.TextDim);
				intel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				_inspectBlock.AddChild(intel);
			}

			if (uses > 0)
			{
				var state = MakeLabel($"Fired ×{uses} this combat.",
					UITheme.FontSizeSmall, UITheme.TextSecondary);
				_inspectBlock.AddChild(state);
			}
		}

		// Role · faction line ("Elite · The Long Table"), valence-aware (V2 §6):
		// a corrupted faction shows its corrupted name; factionless = Blighted.
		var (blighted, _, _) = ResolveValence(unit);
		string factionName = "";
		if (!string.IsNullOrEmpty(unit.FactionId)
			&& ArchmageRegistry.Get(unit.FactionId) is { } arch)
			factionName = blighted && !string.IsNullOrEmpty(arch.CorruptedFactionName)
				? arch.CorruptedFactionName : arch.FactionName;
		else if (blighted)
			factionName = "Blighted";

		string roleLine = string.IsNullOrEmpty(factionName)
			? UIContent.RoleDisplay(unit.Role)
			: $"{UIContent.RoleDisplay(unit.Role)} · {factionName}";
		var role = MakeLabel(roleLine, UITheme.FontSizeSmall,
			unit.Role == "elite" ? UITheme.RoleElite
			: unit.Role == "boss" ? UITheme.RoleBoss
			: UITheme.TextDim);
		role.HorizontalAlignment = HorizontalAlignment.Center;
		_inspectBlock.AddChild(role);
	}

	// ── Status icons ─────────────────────────────────────────────────────

	/// <summary>One chip per condition (StatusCatalog.Collect): full name and
	/// count, family colour, and the rules text as the tooltip. Replaces the
	/// symbol row, which only knew 13 of the game's statuses.</summary>
	private void RefreshStatusIcons(Unit unit)
	{
		ClearStatusIcons();
		if (_statusIconRow == null || unit == null)
			return;

		foreach (var c in StatusCatalog.Collect(unit))
		{
			Color tone = StatusCatalog.ToneColor(c.Tone);
			var box = new StyleBoxFlat { BgColor = tone.Darkened(0.62f), BorderColor = tone };
			box.SetBorderWidthAll(1);
			box.SetCornerRadiusAll(4);
			box.ContentMarginLeft = box.ContentMarginRight = 5;
			box.ContentMarginTop = box.ContentMarginBottom = 1;

			var chip = new PanelContainer
			{
				Name = $"SI_{c.Key}",
				TooltipText = $"{c.TooltipTitle()}\n{c.Description}",
				MouseFilter = Control.MouseFilterEnum.Stop,
			};
			chip.AddThemeStyleboxOverride("panel", box);

			var lbl = new Label { Text = c.ChipText(true), MouseFilter = Control.MouseFilterEnum.Ignore };
			lbl.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
			lbl.AddThemeColorOverride("font_color", UITheme.TextPrimary);
			chip.AddChild(lbl);
			_statusIconRow.AddChild(chip);
		}
	}

	private void ClearStatusIcons()
	{
		if (_statusIconRow == null)
			return;
		foreach (Node child in _statusIconRow.GetChildren())
			child.QueueFree();
	}

	// ── Action log ───────────────────────────────────────────────────────

	// The log's writers tag their lines for the console ("[Stack] ...", "[Attunement] ...").
	// The tag is a code label, so the player's log drops it.
	private static readonly System.Text.RegularExpressions.Regex LogTag =
		new System.Text.RegularExpressions.Regex(@"^\[[A-Za-z][A-Za-z \-]*\]\s*");

	public void AppendActionLog(string message)
	{
		if (string.IsNullOrWhiteSpace(message))
			return;
		message = LogTag.Replace(message, "");
		if (message.Length == 0)
			return;
		_logQueue.Enqueue(message);
		while (_logQueue.Count > LogLineCount)
			_logQueue.Dequeue();

		_logHistory.Add(message);
		if (_logHistory.Count > LogHistoryCap)
			_logHistory.RemoveAt(0);

		RedrawLog();
	}

	/// <summary>V1: ticker click opens the full scrollable history (§5).</summary>
	private void OnLogTickerPressed()
	{
		if (_logPopup == null)
			return;
		_logHistoryList.Clear();
		foreach (var line in _logHistory)
			_logHistoryList.AddItem(line);
		_logPopup.PopupCentered();
		if (_logHistory.Count > 0)
			_logHistoryList.EnsureCurrentIsVisible();
	}

	private void RedrawLog()
	{
		if (_logLines == null || _logLines.Length == 0)
			return;
		var lines = new List<string>(_logQueue);
		int padCount = _logLines.Length - lines.Count;

		for (int i = 0; i < _logLines.Length; i++)
		{
			int lineIndex = i - padCount;
			if (_logLines[i] == null)
				continue;

			if (lineIndex < 0)
			{
				_logLines[i].Text = "";
				_logLines[i].Modulate = UITheme.TextDim;
			}
			else
			{
				_logLines[i].Text = lines[lineIndex];
				float age = _logLines.Length <= 1 ? 0f
					: (float)(_logLines.Length - 1 - lineIndex) / (_logLines.Length - 1);
				_logLines[i].Modulate = UITheme.TextDim.Lerp(UITheme.TextPrimary, 1f - age * 0.8f);
			}
		}
	}

	// ── Enemy roster v2 (combat_ui_v2 §6) ────────────────────────────────

	/// <summary>V2: roster hover reports index + entering. CombatManager wires this to
	/// the threat-range overlay (hovering a row = hovering the unit in-world).</summary>
	[Signal] public delegate void EnemyRowHoveredEventHandler(int unitIndex, bool entering);

	private List<Unit> _lastRosterEnemies;
	private Unit _activeRosterEnemy;

	/// <summary>V2: highlights the currently-acting enemy's row during the enemy
	/// phase; the roster doubles as the phase's progress bar. Null clears.</summary>
	public void SetActiveEnemy(Unit enemy)
	{
		_activeRosterEnemy = enemy;
		if (_lastRosterEnemies != null)
			RefreshEnemyRoster(_lastRosterEnemies);
	}

	public void RefreshEnemyRoster(List<Unit> enemies)
	{
		// Store BEFORE the built-check (2026-07-09): a call arriving before
		// BuildUI is remembered and replayed at the end of the build instead
		// of dropping silently.
		_lastRosterEnemies = enemies;

		if (_enemyRosterBox == null)
			return;

		foreach (Node child in _enemyRosterBox.GetChildren())
			child.QueueFree();

		for (int i = 0; i < enemies.Count; i++)
		{
			var enemy = enemies[i];
			if (enemy == null)
				continue;

			bool isActive = enemy == _activeRosterEnemy && enemy.Stats.IsAlive;

			var row = new HBoxContainer { Name = $"Enemy_{i}" };
			row.AddThemeConstantOverride("separation", 4);

			// Role marker (§6): Line dot, Elite chevron, Boss crest. The active
			// marker overrides it with ▶ during that unit's activation.
			Color roleCol = enemy.Role == "elite" ? UITheme.RoleElite
						 : enemy.Role == "boss" ? UITheme.RoleBoss
						 : UITheme.RoleLine;
			var marker = MakeLabel(
				isActive ? "▶" : UIContent.RoleMarker(enemy.Role),
				UITheme.FontSizeSmall,
				isActive ? UITheme.Gold : roleCol);
			marker.CustomMinimumSize = new Vector2(14, 0);
			marker.HorizontalAlignment = HorizontalAlignment.Center;
			row.AddChild(marker);

			// Nameplate policy (§6/§11): Line units carry ThreatLabel + spawn
			// index (already baked into unit.Name); Elite/Boss read as names.
			var btn = new Button
			{
				Text = enemy.Stats.IsAlive ? enemy.Name : $"✕ {enemy.Name}",
				Disabled = !enemy.Stats.IsAlive,
				CustomMinimumSize = new Vector2(80, 0),
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
				TooltipText = enemy.Stats.IsAlive
					? UIContent.DescribeBehavior(enemy.BehaviorKey, enemy.BehaviorTags)
					: "",
			};
			btn.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
			if (!enemy.Stats.IsAlive)
				btn.Modulate = UITheme.TextDim;
			else if (enemy.Role == "elite" || enemy.Role == "boss")
				btn.Modulate = roleCol;

			int capturedIndex = i;
			btn.Pressed += () => EmitSignal(SignalName.EnemyButtonPressed, capturedIndex);
			// V2: row hover = world hover (threat-range overlay).
			btn.MouseEntered += () => EmitSignal(SignalName.EnemyRowHovered, capturedIndex, true);
			btn.MouseExited += () => EmitSignal(SignalName.EnemyRowHovered, capturedIndex, false);
			row.AddChild(btn);

			if (enemy.Stats.IsAlive)
			{
				// V3 charge dot (§8): ranged_charge units telegraph their cycle.
				// Hollow ○ = will begin channelling, filled ✸ = releases next
				// activation. Replaces the implicit every-other-turn counting.
				if (enemy.BehaviorKey == "ranged_charge")
				{
					bool charged = enemy.HasStatus("wizard_charging");
					var chargeDot = MakeLabel(charged ? "✸" : "○", UITheme.FontSizeSmall,
						charged ? UITheme.ChargeReady : UITheme.ChargeSpent);
					chargeDot.TooltipText = charged
						? "Charged: releases its blast next activation"
						: "Will begin channelling";
					chargeDot.CustomMinimumSize = new Vector2(14, 0);
					row.AddChild(chargeDot);
				}

				// Ability chips (§6): one icon per ability, tooltip = telegraph.
				// §8 ability state (2026-07-17): stacking/fired abilities carry a
				// live use-count from Unit.AbilityUseCounts ("✦2" = Requiem ×2).
				foreach (var ab in enemy.Abilities)
				{
					int uses = AbilityUseCount(enemy, ab.Key);
					string icon = UIContent.AbilityIcon(ab.Key);
					var chip = MakeLabel(uses > 0 ? $"{icon}{uses}" : icon,
						UITheme.FontSizeSmall, UITheme.Gold);
					string chipLine = UIContent.DescribeAbility(ab.Key, ab.IntelDescription);
					chip.TooltipText = uses > 0
						? $"{ab.Name} ×{uses}: {chipLine}"
						: $"{ab.Name}: {chipLine}";
					chip.CustomMinimumSize = new Vector2(14, 0);
					row.AddChild(chip);
				}

				// Behavior-tag chips (v2.2 §7b): pack/charge/bulwark telegraph.
				// Only tags with an authored chip render; a chip is a promise
				// the mechanic is wired, so inert tags (flock/flying) stay off.
				if (enemy.BehaviorTags != null)
				{
					foreach (var tag in enemy.BehaviorTags)
					{
						string letter = UIContent.TagChipLetter(tag);
						if (letter == null)
							continue;
						Color tagCol = tag.ToLowerInvariant() switch
						{
							"pack"    => UITheme.TagPack,
							"charge"  => UITheme.TagCharge,
							"bulwark" => UITheme.TagBulwark,
							_         => UITheme.TagNeutral,
						};
						var tagChip = MakeLabel(letter, UITheme.FontSizeSmall, tagCol);
						tagChip.TooltipText = UIContent.TagChipTooltip(tag);
						tagChip.CustomMinimumSize = new Vector2(12, 0);
						tagChip.HorizontalAlignment = HorizontalAlignment.Center;
						row.AddChild(tagChip);
					}
				}

				// HP bar (§6): faction-tinted at low saturation so the roster
				// doubles as a faction read; generics keep the health gradient.
				float pct = (float)enemy.Stats.Health / enemy.Stats.MaxHealth;
				Color barCol;
				if (!string.IsNullOrEmpty(enemy.FactionId)
					&& ArchmageRegistry.Get(enemy.FactionId) is { } arch)
				{
					barCol = new Color(arch.FactionColorHex).Lerp(UITheme.TextPrimary, 0.25f);
				}
				else
				{
					barCol = pct > 0.5f
						? UITheme.Success.Lerp(UITheme.Warning, (1f - pct) * 2f)
						: UITheme.Warning.Lerp(UITheme.Danger, (0.5f - pct) * 2f);
				}

				var bar = new ProgressBar
				{
					MaxValue = Mathf.Max(1, enemy.Stats.MaxHealth),
					Value = enemy.Stats.Health,
					ShowPercentage = false,
					CustomMinimumSize = new Vector2(EnemyBarWidth, BarHeight),
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
					SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
				};
				bar.AddThemeStyleboxOverride("fill", MakeFillStyle(barCol));
				bar.AddThemeStyleboxOverride("background", MakeFillStyle(UITheme.BgDeep));
				row.AddChild(bar);

				var lbl = MakeLabel(
					$"{enemy.Stats.Health}/{enemy.Stats.MaxHealth}",
					UITheme.FontSizeSmall, UITheme.TextSecondary);
				lbl.CustomMinimumSize = new Vector2(44, 0);
				lbl.HorizontalAlignment = HorizontalAlignment.Right;
				row.AddChild(lbl);

				// Valence tag (V2 §6): kingdom chip vs blight chip. Who claims
				// this unit is echo-relevant everywhere, not only in settlements.
				var (_, valenceTip, valenceCol) = ResolveValence(enemy);
				var valChip = MakeLabel("■", UITheme.FontSizeSmall, valenceCol);
				valChip.TooltipText = valenceTip;
				valChip.CustomMinimumSize = new Vector2(12, 0);
				valChip.HorizontalAlignment = HorizontalAlignment.Center;
				row.AddChild(valChip);
			}

			_enemyRosterBox.AddChild(row);
		}
	}

	// R22 damage preview note: the preview renders as a flashing span of the
	// victim's in-world HP bar (HealthBarRoot.ShowDamagePreview), driven by
	// CombatManager.UpdateDamagePreview; no CombatUI surface involved.

	/// <summary>§8 ability state: case-insensitive read of a unit's live
	/// use-count for an ability key (RequiemEffect writes lowercase keys).</summary>
	private static int AbilityUseCount(Unit unit, string abilityKey)
	{
		if (unit?.AbilityUseCounts == null || string.IsNullOrEmpty(abilityKey))
			return 0;
		if (unit.AbilityUseCounts.TryGetValue(abilityKey, out var n))
			return n;
		return unit.AbilityUseCounts.TryGetValue(abilityKey.ToLowerInvariant(), out n) ? n : 0;
	}

	/// <summary>V2 §6 valence: a unit whose archmage faction is uncorrupted is
	/// kingdom-aligned (chip in the faction color); a corrupted faction's unit
	/// or a factionless monster is blighted (spec accent #1A3A5C). Debug fights
	/// with no active save read as uncorrupted.</summary>
	private static (bool blighted, string tooltip, Color color) ResolveValence(Unit unit)
	{
		if (!string.IsNullOrEmpty(unit.FactionId)
			&& ArchmageRegistry.Get(unit.FactionId) is { } arch)
		{
			bool corrupted = SaveManager.ActiveSave?.Campaign?
				.GetDisposition(unit.FactionId) == ArchmageDisposition.Corrupted;
			if (!corrupted)
				return (false, $"{arch.FactionName} (kingdom-aligned)",
					new Color(arch.FactionColorHex));

			string cname = string.IsNullOrEmpty(arch.CorruptedFactionName)
				? arch.FactionName : arch.CorruptedFactionName;
			return (true, $"{cname} (corrupted)", UITheme.ValenceBlight);
		}
		return (true, "Blighted, claimed by no kingdom", UITheme.ValenceBlight);
	}

	public void ShowEnemyIntel(List<EnemyIntelEntry> entries)
	{
		if (_enemyRosterBox == null)
		{
			// UI not built yet; cache and apply once built
			_pendingIntel = entries;
			return;
		}
		_pendingIntel = null;
		BuildEnemyIntelRows(entries);
	}

	private void BuildEnemyIntelRows(List<EnemyIntelEntry> entries)
	{
		foreach (Node child in _enemyRosterBox.GetChildren())
			child.QueueFree();

		var header = MakeLabel("Known before the fight", UITheme.FontSizeSmall, UITheme.Gold);
		header.HorizontalAlignment = HorizontalAlignment.Center;
		_enemyRosterBox.AddChild(header);

		foreach (var entry in entries)
		{
			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 5);

			// V2: role marker on deployment intel too.
			var marker = MakeLabel(UIContent.RoleMarker(entry.Role),
				UITheme.FontSizeSmall,
				entry.Role == "elite" ? UITheme.RoleElite
				: entry.Role == "boss" ? UITheme.RoleBoss
				: UITheme.RoleLine);
			marker.CustomMinimumSize = new Vector2(12, 0);
			row.AddChild(marker);

			var swatch = new ColorRect
			{
				Color = entry.BodyColor,
				CustomMinimumSize = new Vector2(8, 18),
			};
			row.AddChild(swatch);

			string txt = $"{entry.ThreatLabel}  HP {entry.MaxHealth}  Speed {entry.BaseSpeed}";
			if (entry.Armor > 0)
				txt += $"  Armor {entry.Armor}";
			var lbl = MakeLabel(txt, UITheme.FontSizeSmall, UITheme.TextSecondary);
			lbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			if (!string.IsNullOrEmpty(entry.Intel))
				lbl.TooltipText = entry.Intel;
			row.AddChild(lbl);

			_enemyRosterBox.AddChild(row);
		}

		var hint = MakeLabel("Formation unknown until deployment ends.",
			UITheme.FontSizeSmall, UITheme.TextDim);
		hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_enemyRosterBox.AddChild(hint);
	}

	// ── Party strip (2026-10-26) ─────────────────────────────────────────
	// The party at the top center: one chip per unit with a portrait, the name, AP
	// pips and HP; click a chip to select that unit. It replaces the chips that sat
	// above the log ticker. Not an initiative bar: the player phase has no order,
	// so the strip shows who still has actions, never who goes next.

	/// <summary>Swappable unit portraits: <c>&lt;CompanionId&gt;.png</c> or
	/// <c>&lt;DefinitionId&gt;.png</c> here replaces the school crest.</summary>
	private const string UnitPortraitDir = "res://Assets/Portraits/Units/";
	private static readonly Dictionary<string, Texture2D> _unitPortraits = new();

	private void BuildPartyStrip()
	{
		_playerUnitBar = new HBoxContainer
		{
			Name = "PartyStrip",
			AnchorLeft = 0.5f,
			AnchorTop = 0f,
			AnchorRight = 0.5f,
			AnchorBottom = 0f,
			OffsetTop = TopInset + 6,
			GrowHorizontal = Control.GrowDirection.Both,
			GrowVertical = Control.GrowDirection.End,
			Alignment = BoxContainer.AlignmentMode.Center,
		};
		_playerUnitBar.AddThemeConstantOverride("separation", 6);
		AddChild(_playerUnitBar);
        NameplateLayer plates = NameplateLayer.For(this);
        if (plates != null)
            plates.PartyStrip = _playerUnitBar;
	}

	/// <summary>The unit's portrait texture, or null for the crest. Looked up once per key.</summary>
	private static Texture2D UnitPortrait(Unit unit)
	{
		foreach (var key in new[] { unit.CompanionId, unit.DefinitionId })
		{
			if (string.IsNullOrEmpty(key))
				continue;
			if (!_unitPortraits.TryGetValue(key, out var tex))
			{
				string path = UnitPortraitDir + key + ".png";
				tex = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
				_unitPortraits[key] = tex;
			}
			if (tex != null)
				return tex;
		}
		return null;
	}

	/// <summary>The portrait slot: the unit's portrait when one is authored, else a crest in
	/// its school's color with its initial (martials read neutral).</summary>
	private Control BuildPartyPortrait(Unit unit, bool isAlive)
	{
		var size = new Vector2(PartyPortraitSize, PartyPortraitSize);
		var tex = UnitPortrait(unit);
		if (tex != null)
		{
			var rect = new TextureRect
			{
				Texture = tex,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
				CustomMinimumSize = size,
			};
			if (!isAlive)
				rect.Modulate = UITheme.TextDim;
			return rect;
		}

		Color school = unit.IsMartial ? UITheme.Neutral : SchoolColors.GetBorderColor(unit.School);
		var crest = new PanelContainer { CustomMinimumSize = size };
		var crestStyle = new StyleBoxFlat { BgColor = school.Darkened(0.7f), BorderColor = school };
		crestStyle.SetBorderWidthAll(2);
		crestStyle.SetCornerRadiusAll(UITheme.CornerRadius);
		crest.AddThemeStyleboxOverride("panel", crestStyle);
		string name = unit.DisplayName ?? "";
		var initial = MakeLabel(name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?",
			UITheme.FontSizeNormal, isAlive ? school : UITheme.TextDim);
		initial.HorizontalAlignment = HorizontalAlignment.Center;
		initial.VerticalAlignment = VerticalAlignment.Center;
		crest.AddChild(initial);
		return crest;
	}

	public void RefreshPlayerUnitBar(List<Unit> playerUnits, Unit selectedUnit)
	{
		if (_playerUnitBar == null)
			return;

		foreach (Node child in _playerUnitBar.GetChildren())
			child.QueueFree();

		for (int i = 0; i < playerUnits.Count; i++)
		{
			var unit = playerUnits[i];
			if (unit == null)
				continue;
			// O3: the ward is a mission element, not a squad member; its
			// health reads on the board, not in the party bar.
			if (unit.IsObjectiveWard)
				continue;

			bool isSelected = unit == selectedUnit;
			bool isAlive = unit.Stats.IsAlive;
			bool inTransit = unit.IsAwaitingArrival;   // castle_defense_v1: in the waystone

			var panel = new PanelContainer { Name = $"UnitPanel_{i}" };
			panel.CustomMinimumSize = new Vector2(PartyChipWidth, 0);

			var style = new StyleBoxFlat
			{
				BgColor = isSelected ? UITheme.GlassInkRaised : UITheme.GlassInk,
				BorderColor = isSelected ? UITheme.GlassLine : UITheme.GlassLineDim,
				ContentMarginLeft = 4,
				ContentMarginRight = 6,
				ContentMarginTop = 4,
				ContentMarginBottom = 4,
			};
			style.SetBorderWidthAll(isSelected ? 2 : 1);
			style.SetCornerRadiusAll(UITheme.GlassCornerRadius);
			panel.AddThemeStyleboxOverride("panel", style);

			var chipRow = new HBoxContainer { Name = "Row" };
			chipRow.AddThemeConstantOverride("separation", 6);
			panel.AddChild(chipRow);
			chipRow.AddChild(BuildPartyPortrait(unit, isAlive && !inTransit));

			var vbox = new VBoxContainer { Name = "VBox", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
			vbox.AddThemeConstantOverride("separation", 2);
			chipRow.AddChild(vbox);

			// Name
			var nameLbl = MakeLabel(
				!isAlive ? $"✕ {unit.DisplayName}" : inTransit ? $"◌ {unit.DisplayName}" : unit.DisplayName,
				UITheme.FontSizeSmall,
				!isAlive || inTransit ? UITheme.TextDim
					: (isSelected ? UITheme.TextPrimary : UITheme.TextSecondary));
			nameLbl.ClipText = true;
			vbox.AddChild(nameLbl);

			if (inTransit)
			{
				var transitLbl = MakeLabel("in the waystone", UITheme.FontSizeSmall - 1, UITheme.TextDim);
				vbox.AddChild(transitLbl);
			}
			else if (isAlive)
			{
				// AP pips
				string pips = "";
				for (int p = 0; p < unit.MaxActionPoints; p++)
					pips += p < unit.CurrentActionPoints ? "●" : "○";

				var pipLbl = MakeLabel(pips, UITheme.FontSizeSmall,
					isSelected ? UITheme.GlassTitle : UITheme.NeutralDim);
				vbox.AddChild(pipLbl);

				// HP text
				int chipWither = Mathf.Max(0, unit.Stats.WitheredMaxHp);
				int chipOrigMax = Mathf.Max(1, unit.Stats.MaxHealth + chipWither);
				var hpLbl = MakeLabel(
					chipWither > 0
						? $"{unit.Stats.Health}/{unit.Stats.MaxHealth} (−{chipWither})"
						: $"{unit.Stats.Health}/{unit.Stats.MaxHealth}",
					UITheme.FontSizeSmall - 1, UITheme.TextSecondary);
				vbox.AddChild(hpLbl);

				// HP strip (V2.2: original max = full width, withered span painted)
				float pct = Mathf.Clamp((float)unit.Stats.Health / chipOrigMax, 0f, 1f);
				Color hpCol = pct > 0.5f
					? UITheme.Success.Lerp(UITheme.Warning, (1f - pct) * 2f)
					: UITheme.Warning.Lerp(UITheme.Danger, (0.5f - pct) * 2f);

				var hpStrip = new ProgressBar
				{
					ShowPercentage = false,
					CustomMinimumSize = new Vector2(0, 4),
					SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
				};
				vbox.AddChild(hpStrip);
				SetHpBarWithered(hpStrip, unit.Stats.Health, unit.Stats.MaxHealth, chipWither, hpCol, UITheme.BgDeep);
			}

			// Invisible click catcher
			var clickCatcher = new Button
			{
				Name = "ClickCatcher",
				Flat = true,
				Text = "",
				MouseFilter = Control.MouseFilterEnum.Stop,
			};
			clickCatcher.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			clickCatcher.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
			clickCatcher.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
			clickCatcher.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
			clickCatcher.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
			int capturedIndex = i;
			clickCatcher.Pressed += () => EmitSignal(SignalName.UnitButtonPressed, capturedIndex);
			panel.AddChild(clickCatcher);

			_playerUnitBar.AddChild(panel);
		}
	}

	// ── Deck / grave counts ──────────────────────────────────────────────

	public void RefreshDeckCounts(List<Card> drawPile, List<Card> discardPile)
	{
		if (_deckButton != null)
			_deckButton.Text = $"Deck  {drawPile?.Count ?? 0}";
		if (_graveButton != null)
			_graveButton.Text = $"Grave {discardPile?.Count ?? 0}";

		_drawPileShown = drawPile != null ? new List<Card>(drawPile) : new List<Card>();
		_discardPileShown = discardPile != null ? new List<Card>(discardPile) : new List<Card>();
	}

	// ════════════════════════════════════════════════════════════════════
	// Private helpers
	// ════════════════════════════════════════════════════════════════════

	// The piles open as card faces (PileViewer). The deck is sorted by name so the draw
	// order stays hidden; the grave keeps the order the cards arrived in. Ruled 2026-11-13.
	private List<Card> _drawPileShown = new List<Card>();
	private List<Card> _discardPileShown = new List<Card>();

	private void OnDeckButtonPressed() => PileViewer.Open(this, "Deck",
		"Sorted by name. The order you will draw them in stays hidden.", _drawPileShown, groupByName: true);

	private void OnGraveButtonPressed() => PileViewer.Open(this, "Grave",
		"In the order the cards went to the grave, first to last.", _discardPileShown, groupByName: false);
	public VBoxContainer AttunementSection => _attunementSection;

	private VBoxContainer _almanacSection;
	private Label _almanacText;

	/// <summary>Shows the scheduled-spell list (one entry per line), or hides the
	/// section when <paramref name="text"/> is null or empty.</summary>
	public void SetAlmanac(string text)
	{
		if (_almanacSection == null)
			return;
		bool any = !string.IsNullOrEmpty(text);
		_almanacText.Text = any ? text : "";
		_almanacSection.Visible = any;
	}

	private static StyleBoxFlat MakeFillStyle(Color col)
	{
		var s = new StyleBoxFlat { BgColor = col };
		s.SetCornerRadiusAll(2);
		return s;
	}

	private static Label MakeLabel(string text, int fontSize, Color color)
	{
		var lbl = new Label { Text = text, Modulate = color };
		lbl.AddThemeFontSizeOverride("font_size", fontSize);
		return lbl;
	}

	private static HSeparator MakeDivider(Color? col = null)
	{
		var sep = new HSeparator { Name = "Divider" };
		sep.AddThemeColorOverride("separator_color",
			col ?? new Color(UITheme.Neutral.R, UITheme.Neutral.G, UITheme.Neutral.B, 0.5f));
		return sep;
	}

	private static Button MakeSmallButton(string text)
	{
		var btn = new Button { Text = text };
		btn.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
		UITheme.ApplyGlassButtonStyle(btn);
		return btn;
	}

	private static void StyleEndTurnButton(Button btn)
	{
		UITheme.ApplyGlassButtonStyle(btn, isPrimary: true);
		btn.AddThemeFontSizeOverride("font_size", UITheme.FontSizeMedium);
	}

	private static HBoxContainer MakeBarRow(
		string labelText, int barHeight,
		out ProgressBar bar, out Label valueText,
		Color fillCol, Color backCol)
	{
		var row = new HBoxContainer { Name = $"{labelText}Row" };
		row.AddThemeConstantOverride("separation", 5);

		var prefix = MakeLabel(labelText, UITheme.FontSizeSmall, UITheme.TextSecondary);
		prefix.CustomMinimumSize = new Vector2(18, 0);
		row.AddChild(prefix);

		bar = new ProgressBar
		{
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(0, barHeight),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
		};
		bar.AddThemeStyleboxOverride("fill", MakeFillStyle(fillCol));
		bar.AddThemeStyleboxOverride("background", MakeFillStyle(backCol));
		row.AddChild(bar);

		valueText = MakeLabel("", UITheme.FontSizeSmall, UITheme.TextSecondary);
		valueText.CustomMinimumSize = new Vector2(48, 0);
		valueText.HorizontalAlignment = HorizontalAlignment.Right;
		row.AddChild(valueText);

		return row;
	}

	private static void SetBar(ProgressBar bar, int max, int current,
		Color fillCol, Color backCol)
	{
		if (bar == null)
			return;
		bar.MaxValue = Mathf.Max(1, max);
		bar.Value = Mathf.Clamp(current, 0, max);
		bar.AddThemeStyleboxOverride("fill", MakeFillStyle(fillCol));
		bar.AddThemeStyleboxOverride("background", MakeFillStyle(backCol));
	}
	/// <summary>V2.2 (combat_ui §8): HP bar with the withered-max span, matching the
	/// in-world HealthBarRoot. Full width = original max (curMax + withered); current HP
	/// fills against that; the withered span is painted bruised-violet, right-anchored,
	/// via a lazily-created ColorRect so the effective max visibly shrinks.</summary>
	private static void SetHpBarWithered(ProgressBar bar, int health, int curMax,
		int withered, Color fillCol, Color backCol)
	{
		if (bar == null)
			return;
		withered = Mathf.Max(0, withered);
		int originalMax = Mathf.Max(1, curMax + withered);
		bar.MaxValue = originalMax;
		bar.Value = Mathf.Clamp(health, 0, originalMax);
		bar.AddThemeStyleboxOverride("fill", MakeFillStyle(fillCol));
		bar.AddThemeStyleboxOverride("background", MakeFillStyle(backCol));

		var overlay = bar.GetNodeOrNull<ColorRect>("WitherOverlay");
		if (withered > 0)
		{
			if (overlay == null)
			{
				overlay = new ColorRect { Name = "WitherOverlay", MouseFilter = Control.MouseFilterEnum.Ignore };
				bar.AddChild(overlay);
			}
			float frac = (float)withered / originalMax;
			overlay.AnchorLeft = 1f - frac;
			overlay.AnchorRight = 1f;
			overlay.AnchorTop = 0f;
			overlay.AnchorBottom = 1f;
			overlay.OffsetLeft = 0f;
			overlay.OffsetRight = 0f;
			overlay.OffsetTop = 0f;
			overlay.OffsetBottom = 0f;
			overlay.Color = UITheme.WitherFill;
			overlay.Visible = true;
			GD.Print($"[WitherHUD] {health}/{curMax} (−{withered}) origMax={originalMax} frac={frac:F2}");
		}
		else if (overlay != null)
		{
			overlay.Visible = false;
		}
	}

}
