using Godot;
using System;

// ============================================================
// CardUi.cs
//
// Purpose:        Control node that renders one Card in the hand:
//                 split-view labels, full-card hover state, mana
//                 affordability tint, lift/drag animations, and the
//                 drag-and-drop payload for play.
// Layer:          UI
// Collaborators:  DeckUiManager.cs (instantiates these into the hand
//                 and drives layout / hover propagation),
//                 CombatManager.cs (consumes CardHalfHovered /
//                 CardHalfSelected / CardDropped signals),
//                 CardDropHandler.cs, DragPayloadManager.cs (drag state)
// See:            README §3 (Architecture Overview),
//                 README §8 (Godot 4.6 compat: CallDeferred on exits)
// ============================================================

/// <summary>
/// Visual representation of a single <see cref="Card"/> in the player's hand. Owns the
/// split-view panels, the hover-triggered full-card view, mana affordability tinting,
/// the lift/breathe animations, and the drag-and-drop payload. Holds no game state of
/// its own. The underlying <see cref="Card"/> is set via <see cref="SetCard(Card)"/>
/// and any rules logic lives elsewhere (CombatManager, DeckManager).
/// </summary>
public partial class CardUi : Control
{
    /// <summary>The runtime <see cref="Card"/> this UI is currently displaying. Null until <see cref="SetCard(Card)"/> is called.</summary>
    public Card CardInstance { get; private set; }

    /// <summary>Top half of <see cref="CardInstance"/>. Cached on <see cref="SetCard(Card)"/> so the hover/drag code can read it without re-walking the Card.</summary>
    public CardHalf TopHalf { get; private set; }

    /// <summary>Bottom half of <see cref="CardInstance"/>. Cached on <see cref="SetCard(Card)"/>.</summary>
    public CardHalf BottomHalf { get; private set; }

    private DeckUiManager _deckUiManager;

    private Control _visualNode;
    private Control topArea;   // TopControl: mouse hover zone for top half
    private Control bottomArea; // BottomControl: mouse hover zone for bottom half

    // Hover animation
    private bool _cardIsLifted = false;
    private float _restRotation;
    private float _smoothBreathe = 0f;
    private Tween _cardTween;
    private Tween _halfTween;
    private bool _isDiscardFlagged = false;
    private Tween _amberPulseTween;

    /// <summary>Scale the card rests at (pages on the Register's leaf sit smaller than
    /// hand cards and grow to full size when hovered).</summary>
    public float RestScale = 1f;
    private Label _pagePlate;
    private Panel _glow;   // daylight glass trial: school-coloured light behind a castable hand card

    /// <summary>Shows a small plate above the card ("PAGE · +1 Charge"); null hides it.</summary>
    public void SetPagePlate(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            if (_pagePlate != null)
                _pagePlate.Visible = false;
            return;
        }
        if (_pagePlate == null)
        {
            _pagePlate = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = MouseFilterEnum.Ignore,
                Position = new Vector2(0f, -44f),
                Size = new Vector2(UITheme.HandCardWidth, 40f),
            };
            _pagePlate.AddThemeFontSizeOverride("font_size", 26);
            _pagePlate.AddThemeColorOverride("font_color", UITheme.Warning);
            _pagePlate.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            _pagePlate.AddThemeConstantOverride("outline_size", 6);
            AddChild(_pagePlate);
        }
        _pagePlate.Text = text;
        _pagePlate.Visible = true;
    }

    // Card exit safety
    private bool _entryTweenComplete = false;
    private float _notOnCardTimer = 0f;
    private const float StuckExitTimeout = 0.08f;
    private int _restTransformGeneration = 0;

    // Half-hover debounce
    private string _currentHalf = "none";
    private string _pendingHalf = "none";
    private float _halfTimer = 0f;
    private const float HalfDebounce = 0.08f;
    private bool _lastHoveredTop = true;

    // ── Split view panels (for tinting) ──────────────────────────────
    private Control _splitView;
    private Panel _topPanel;
    private Panel _bottomPanel;
    private ColorRect _splitDivider;
    private Tween _transitionTween; // crossfade between split and full view

    // ── Split view labels (top half) ─────────────────────────────────
    private Label _topManaLabel;
    private Label _topNameLabel;
    private HBoxContainer _topElementTags;
    private RichTextLabel _topRulesLabel;
    private Panel _topChannelPanel;
    private RichTextLabel _topChannelLabel;

    // ── Split view labels (bottom half) ──────────────────────────────
    private Label _botManaLabel;
    private Label _botNameLabel;
    private HBoxContainer _botElementTags;
    private RichTextLabel _botRulesLabel;
    private Panel _botChannelPanel;
    private RichTextLabel _botChannelLabel;

    // ── Full-card view (hover state) ─────────────────────────────────
    private Control _fullCardView;
    private Panel _artPanel;

    // Cipher sigil drawn over the art panel. Created lazily on first full-card
    // hover; reused thereafter. See docs/glyph_cipher_spec_v2.md.
    private GlyphCipherView _cipherView;
    private Label _schoolBadge;
    private HBoxContainer _elementTagContainer;
    private Panel _fullDivider;
    private Panel _fullInfoPanel;
    private Label _fullManaLabel;
    /// <summary>U3e: the half currently rendered in the full-card hover, so a tithe
    /// change repaints its pip without re-running the whole populate pass.</summary>
    private CardHalf _lastFullHalf;
    private Label _fullNameLabel;
    private RichTextLabel _fullRulesLabel;
    private Panel _fullChannelPanel;
    private RichTextLabel _fullChannelLabel;
    private string _fullViewHalf = "none";

    // Signals
    [Signal] public delegate void CardDroppedEventHandler();
    [Signal] public delegate void CardHalfSelectedEventHandler(CardUi cardUi, bool isTop);
    [Signal] public delegate void CardHalfHoveredEventHandler(CardUi cardUi, bool isTop, bool isEntering);

    // Drag handling
    private bool _dragPressed = false;
    private bool _dragQueued = false;
    private bool _isDragging = false;
    private Vector2 _dragStartPosition;
    private Vector2 _originalPosition;
    public Vector2 _restPosition => _originalPosition;
    private const float DragThreshold = 10f;
    private bool _dragTopCard = false;
    private int _lastKnownMana = 999;
    public bool HasBeenPlaced { get; private set; } = false;
    private bool _isReady = false;
    private Card _pendingCard = null;

    // ── Node paths (centralized for easy maintenance) ──────────────────────

    private const string SplitTop = "CardVisual/SplitView/TopPanel/TopControl/TopContainer";
    private const string SplitBot = "CardVisual/SplitView/BottomPanel/BottomControl/BottomContainer";
    private const string Full = "CardVisual/FullCardView";

    public override void _Ready()
    {
        _visualNode = GetNode<Control>("CardVisual");
        _originalPosition = Position;
        _restRotation = Rotation;

        // ── Split view: hover zones ─────────────────────────────────
        _splitView = GetNode<Control>("CardVisual/SplitView");
        topArea = GetNode<Control>("CardVisual/SplitView/TopPanel/TopControl");
        bottomArea = GetNode<Control>("CardVisual/SplitView/BottomPanel/BottomControl");

        // ── Split view: panels for tinting ──────────────────────────
        _topPanel = GetNode<Panel>("CardVisual/SplitView/TopPanel");
        _bottomPanel = GetNode<Panel>("CardVisual/SplitView/BottomPanel");
        _splitDivider = GetNodeOrNull<ColorRect>("CardVisual/SplitView/SplitDivider");

        // ── Split view: top half labels ─────────────────────────────
        _topManaLabel = GetNodeOrNull<Label>($"{SplitTop}/NameBar/ManaPip/ManaLabel");
        _topNameLabel = GetNodeOrNull<Label>($"{SplitTop}/NameBar/SpellName");
        _topElementTags = GetNodeOrNull<HBoxContainer>($"{SplitTop}/ElementTags");
        _topRulesLabel = GetNodeOrNull<RichTextLabel>($"{SplitTop}/RulesText");
        _topChannelPanel = GetNodeOrNull<Panel>($"{SplitTop}/ChannelStrip");
        _topChannelLabel = GetNodeOrNull<RichTextLabel>($"{SplitTop}/ChannelStrip/ChannelLabel");

        // ── Split view: bottom half labels ──────────────────────────
        _botManaLabel = GetNodeOrNull<Label>($"{SplitBot}/NameBar/ManaPip/ManaLabel");
        _botNameLabel = GetNodeOrNull<Label>($"{SplitBot}/NameBar/SpellName");
        _botElementTags = GetNodeOrNull<HBoxContainer>($"{SplitBot}/ElementTags");
        _botRulesLabel = GetNodeOrNull<RichTextLabel>($"{SplitBot}/RulesText");
        _botChannelPanel = GetNodeOrNull<Panel>($"{SplitBot}/ChannelStrip");
        _botChannelLabel = GetNodeOrNull<RichTextLabel>($"{SplitBot}/ChannelStrip/ChannelLabel");

        // ── Full card view ──────────────────────────────────────────
        _fullCardView = GetNodeOrNull<Control>(Full);
        _artPanel = GetNodeOrNull<Panel>($"{Full}/ArtPanel");
        _schoolBadge = GetNodeOrNull<Label>($"{Full}/ArtPanel/SchoolBadge");
        _elementTagContainer = GetNodeOrNull<HBoxContainer>($"{Full}/ArtPanel/ElementTagContainer");
        _fullDivider = GetNodeOrNull<Panel>($"{Full}/FullDivider");
        _fullInfoPanel = GetNodeOrNull<Panel>($"{Full}/InfoPanel");
        _fullManaLabel = GetNodeOrNull<Label>($"{Full}/InfoPanel/InfoContainer/NameBar/ManaPip/ManaLabel");
        _fullNameLabel = GetNodeOrNull<Label>($"{Full}/InfoPanel/InfoContainer/NameBar/SpellName");
        _fullRulesLabel = GetNodeOrNull<RichTextLabel>($"{Full}/InfoPanel/InfoContainer/RulesText");
        _fullChannelPanel = GetNodeOrNull<Panel>($"{Full}/InfoPanel/InfoContainer/ChannelStrip");
        _fullChannelLabel = GetNodeOrNull<RichTextLabel>($"{Full}/InfoPanel/InfoContainer/ChannelStrip/ChannelLabel");

        if (_fullCardView == null)
            GD.Print("CardUi: FullCardView not found, so hover art is disabled");

        // Daylight glass trial: the clip moves from the root to the two views, so the
        // glow behind the card can reach past the card edge. Card content is clipped
        // to the same 200x300 rect as before.
        ClipContents = false;
        _splitView.ClipContents = true;
        if (_fullCardView != null)
            _fullCardView.ClipContents = true;

        // ── Mouse events ────────────────────────────────────────────
        topArea.MouseEntered += OnCardEnter;
        bottomArea.MouseEntered += OnCardEnter;
        topArea.MouseExited += OnCardMaybeExit;
        bottomArea.MouseExited += OnCardMaybeExit;
        topArea.GuiInput += (e) => OnCardGuiInput(e, true);
        bottomArea.GuiInput += (e) => OnCardGuiInput(e, false);
        bottomArea.MouseEntered += () => { _lastHoveredTop = false; OnCardEnter(); EmitSignal(SignalName.CardHalfHovered, this, _lastHoveredTop, true); };
        topArea.MouseEntered += () => { _lastHoveredTop = true; OnCardEnter(); EmitSignal(SignalName.CardHalfHovered, this, _lastHoveredTop, true); };

        // Start off-screen for draw-in animation
        Position = _originalPosition + new Vector2(0, 300f);
        Modulate = new Color(1, 1, 1, 0);

        _isReady = true;

        // If SetCard was called before _Ready (common with Instantiate + SetCard + AddChild),
        // apply the pending card data now that nodes are cached.
        if (_pendingCard != null)
        {
            ApplyCardData(_pendingCard.TopHalf, _pendingCard.BottomHalf);
            _pendingCard = null;
        }

        if (_previewScale > 0f)
            PinPreview();
    }

    public override void _Process(double delta)
    {
        if (_entryTweenComplete && !_isDragging)
        {
            float targetBreathe = Mathf.Sin(
                (float)Time.GetTicksMsec() / 1000f * 1.2f + GetIndex() * 0.8f) * 2.5f;
            _smoothBreathe = Mathf.Lerp(_smoothBreathe, targetBreathe, (float)delta * 12f);

            float liftOffset = _cardIsLifted ? -35f : 0f;
            Position = _originalPosition + new Vector2(0, liftOffset + _smoothBreathe);
        }

        if (!_cardIsLifted || _isDragging) return;

        Vector2 mouse = GetViewport().GetMousePosition();
        Rect2 cardRect = GetGlobalRect().GrowIndividual(10, 40, 10, 10);
        bool onCard = cardRect.HasPoint(mouse);

        if (!onCard)
        {
            _notOnCardTimer += (float)delta;
            if (_notOnCardTimer >= StuckExitTimeout)
            {
                DoCardExit();
                return;
            }
        }
        else
        {
            _notOnCardTimer = 0f;
        }

        string detected = topArea.GetGlobalRect().HasPoint(mouse) ? "top"
                        : bottomArea.GetGlobalRect().HasPoint(mouse) ? "bottom"
                        : "none";

        if (detected == _currentHalf)
        {
            _pendingHalf = detected;
            _halfTimer = 0f;
        }
        else if (detected != _pendingHalf)
        {
            _pendingHalf = detected;
            _halfTimer = 0f;
        }
        else
        {
            _halfTimer += (float)delta;
            if (_halfTimer >= HalfDebounce)
            {
                _currentHalf = _pendingHalf;
                _halfTimer = 0f;
                ApplyHalfHighlight(_currentHalf);
            }
        }
    }

    // ── Card data: populate split halves and prepare full card view ────────

    /// <summary>Wire the parent <see cref="DeckUiManager"/> so this card can notify it on hover (used to slide neighbor cards aside).</summary>
    public void SetDeckUiManager(DeckUiManager manager) => _deckUiManager = manager;

    /// <summary>
    /// Bind a runtime <see cref="Card"/> to this UI. Safe to call before <c>_Ready</c>,
    /// since the card data is stashed in <c>_pendingCard</c> and applied once nodes are cached.
    /// </summary>
    public void SetCard(Card card)
    {
        CardInstance = card;
        TopHalf = card.TopHalf;
        BottomHalf = card.BottomHalf;

        if (_isReady)
            ApplyCardData(card.TopHalf, card.BottomHalf);
        else
            _pendingCard = card; // Will be applied in _Ready()
    }

    /// <summary>
    /// Bind raw <see cref="CardHalf"/> halves directly without a parent <see cref="Card"/>.
    /// Used by the card library / preview screens where there is no shuffled <see cref="Card"/>
    /// instance. <see cref="CardInstance"/> stays null in this path.
    /// </summary>
    public void SetCard(CardHalf top, CardHalf bottom)
    {
        TopHalf = top;
        BottomHalf = bottom;

        if (_isReady)
            ApplyCardData(top, bottom);
        else
        {
            // Create a temporary card to hold the halves for deferred apply
            _pendingCard = new Card { TopHalf = top, BottomHalf = bottom };
        }
    }

    /// <summary>
    /// Actually populates labels, borders, and styles. Only call when nodes are cached.
    /// </summary>
    private void ApplyCardData(CardHalf top, CardHalf bottom)
    {

        // ── Populate top split half ─────────────────────────────────
        PopulateSplitHalf(top,
            _topManaLabel, _topNameLabel, _topRulesLabel, _topElementTags);

        // ── Populate bottom split half ──────────────────────────────
        PopulateSplitHalf(bottom,
            _botManaLabel, _botNameLabel, _botRulesLabel, _botElementTags);

        // ── Apply school-colored borders ────────────────────────────
        var school = top?.School ?? bottom?.School ?? CardSchool.Adept;
        var borderCol = SchoolColors.GetBorderColor(school);
        var darkCol = SchoolColors.GetDarkColor(school);

        ApplyPanelBorder(_topPanel, borderCol, true);
        ApplyPanelBorder(_bottomPanel, borderCol, false);
        ApplyGlow(borderCol);

        string sigilCardId = CardInstance?.BlueprintId;
        if (string.IsNullOrEmpty(sigilCardId)) sigilCardId = top?.SourceCardId ?? bottom?.SourceCardId ?? "";
        ApplySigil(_topPanel, top, sigilCardId, "top");
        ApplySigil(_bottomPanel, bottom, sigilCardId, "bottom");

        if (_splitDivider != null)
        {
            var rarityCol = CardInstance != null
                ? UITheme.GetRarityColor(CardInstance.Rarity)
                : UITheme.RarityCommon;
            _splitDivider.Color = rarityCol;
        }


        // Style mana pips with school dark color
        StyleManaPip($"{SplitTop}/NameBar/ManaPip", darkCol);
        StyleManaPip($"{SplitBot}/NameBar/ManaPip", darkCol);

        // (2026-07-10) Channel badge RETIRED from the split name bar: CanChannel
        // defaults true on every half, so the ⟳ appeared on all ~328 halves.
        // An always-on indicator carries no information and squeezed SpellName.
        // The channel affordance lives in the full-card hover (ChannelStrip).
        SetChannelBadge($"{SplitTop}/NameBar", false);
        SetChannelBadge($"{SplitBot}/NameBar", false);
    }

    private void PopulateSplitHalf(CardHalf half,
        Label mana, Label name, RichTextLabel rules,
        HBoxContainer elementTags)
    {
        // U3e: taxed price, not printed. Routed through the same helper the
        // affordability refresh uses so populate-time and refresh-time can never
        // disagree. At populate time the DeckUiManager back-reference may not be set
        // yet, in which case this falls back to the printed cost and the first
        // RefreshAffordability corrects it.
        ApplyManaPip(mana, half);
        FitName(name, half?.Name, UITheme.CardNameMaxWidth);
        ApplyRulesText(rules, half);
        PopulateElementTags(elementTags, half);
    }

    /// <summary>
    /// Sets the name and steps the font size down (never below
    /// <see cref="UITheme.CardNameMinFontSize"/>) until it fits <paramref name="maxWidth"/>,
    /// so long names shrink a point or two instead of truncating. The label keeps
    /// its ellipsis for anything that still does not fit at the floor.
    /// </summary>
    private static void FitName(Label name, string text, float maxWidth)
    {
        if (name == null) return;
        name.Text = text ?? "";
        var font = name.GetThemeFont("font");
        int size = UITheme.CardNameFontSize;
        while (size > UITheme.CardNameMinFontSize
            && font.GetStringSize(name.Text, HorizontalAlignment.Left, -1, size).X > maxWidth)
        {
            size--;
        }
        name.AddThemeFontSizeOverride("font_size", size);
    }

    /// <summary>
    /// The half's play speed as a small-caps badge in the speed colour: ember for
    /// Reflex (the halves that can answer an enemy action), slate for Studied. It
    /// lives in the tag row, right-aligned, so the name bar belongs to the name.
    /// On the full view's dark art panel the badge is solid with light text.
    /// </summary>
    private static Label MakeSpeedBadge(CardHalf half, bool onDark)
    {
        bool reflex = IsReflex(half);
        var col = reflex ? UITheme.CardSpeedReflex : UITheme.CardSpeedStudied;
        var badge = new Label
        {
            Name = "SpeedBadge",
            Text = reflex ? "Reflex" : "Studied",
            Uppercase = true,
            CustomMinimumSize = new Vector2(0, 16),
            SizeFlagsHorizontal = SizeFlags.ShrinkEnd,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Off,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        badge.AddThemeFontSizeOverride("font_size", UITheme.CardSpeedFontSize);

        StyleBoxFlat style;
        if (onDark)
        {
            badge.AddThemeColorOverride("font_color", ElementColors.GetTextColor(col));
            style = new StyleBoxFlat { BgColor = col };
        }
        else
        {
            badge.AddThemeColorOverride("font_color", col);
            var fill = col;
            fill.A = UITheme.CardChipFillAlpha;
            style = new StyleBoxFlat { BgColor = fill, BorderColor = col };
            style.SetBorderWidthAll(1);
        }
        style.SetCornerRadiusAll(3);
        style.ContentMarginLeft = 5;
        style.ContentMarginRight = 5;
        style.ContentMarginTop = 1;
        style.ContentMarginBottom = 1;
        badge.AddThemeStyleboxOverride("normal", style);
        return badge;
    }

    /// <summary>
    /// Rules text through the render-time emphasis pass (see CardTextMarkup).
    /// The split halves and the full view both call this, so they read the same.
    /// </summary>
    private static void ApplyRulesText(RichTextLabel rules, CardHalf half)
    {
        if (rules == null) return;
        rules.BbcodeEnabled = true;
        rules.Text = CardTextMarkup.Emphasize(half?.RulesText);

        // Text too long for its box steps down in size, as FitName does for names.
        for (int size = UITheme.CardRulesFontSize; size >= UITheme.CardRulesMinFontSize; size--)
        {
            foreach (string font in new[] { "normal_font_size", "bold_font_size" })
                rules.AddThemeFontSizeOverride(font, size);
            if (RulesHeight(rules) <= UITheme.CardRulesMaxHeight)
                break;
        }
    }

    /// <summary>Height the text needs. The containers have not sized a new card's box yet, so
    /// the width is set here first.</summary>
    private static float RulesHeight(RichTextLabel rules)
    {
        rules.Size = new Vector2(UITheme.CardRulesWidth, Mathf.Max(rules.Size.Y, UITheme.CardRulesMaxHeight));
        return rules.GetContentHeight();
    }

    /// <summary>For the card fit check: sets a half's rules text on the card face, then returns
    /// the height it needs and the font size it was given.</summary>
    internal (float Needed, int FontSize) MeasureRules(CardHalf half)
    {
        ApplyRulesText(_topRulesLabel, half);
        return (RulesHeight(_topRulesLabel), _topRulesLabel.GetThemeFontSize("normal_font_size"));
    }

    // ── Card face decor (card_face_typography, layer 1) ───────────────────
    // Textures are shared by every CardUi in the scene; loaded once.
    private static Texture2D _grainTex, _frameTopTex, _frameBotTex, _bevelTopTex, _bevelBotTex, _gemTex;

    private static void EnsureFaceTextures()
    {
        _grainTex ??= GD.Load<Texture2D>(UITheme.CardGrainTexture);
        _frameTopTex ??= GD.Load<Texture2D>(UITheme.CardFrameTopTexture);
        _frameBotTex ??= GD.Load<Texture2D>(UITheme.CardFrameBottomTexture);
        _bevelTopTex ??= GD.Load<Texture2D>(UITheme.CardBevelTopTexture);
        _bevelBotTex ??= GD.Load<Texture2D>(UITheme.CardBevelBottomTexture);
        _gemTex ??= GD.Load<Texture2D>(UITheme.CardManaGemTexture);
    }

    /// <summary>
    /// Dresses one split-half panel: parchment fill, paper grain, a school-tinted
    /// header band behind the name bar, and an inked frame modulated to the school
    /// colour in place of the old StyleBoxFlat border. Decor nodes are created on
    /// first call and restyled after that, so re-applying card data is cheap. All
    /// decor ignores the mouse; the half's hover control is unaffected.
    /// </summary>
    private void ApplyPanelBorder(Panel panel, Color borderCol, bool isTop)
    {
        if (panel == null) return;
        EnsureFaceTextures();

        // Fill only. The frame texture carries the border now.
        var style = new StyleBoxFlat { BgColor = UITheme.SurfaceLight };
        if (isTop)
        {
            style.CornerRadiusTopLeft = UITheme.CardFaceCornerRadius;
            style.CornerRadiusTopRight = UITheme.CardFaceCornerRadius;
        }
        else
        {
            style.CornerRadiusBottomLeft = UITheme.CardFaceCornerRadius;
            style.CornerRadiusBottomRight = UITheme.CardFaceCornerRadius;
        }
        panel.AddThemeStyleboxOverride("panel", style);

        // Paper grain, tiled under everything.
        var grain = panel.GetNodeOrNull<TextureRect>("Grain");
        if (grain == null)
        {
            grain = new TextureRect
            {
                Name = "Grain",
                Texture = _grainTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Tile,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            panel.AddChild(grain);
            panel.MoveChild(grain, 0);
            grain.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        // Rough-edged border in the school colour, then an unmodulated bevel
        // (light on top/left, shadow on bottom/right) just inside it. Both are
        // drawn after the content so they sit over the panel edges; neither reaches
        // the text box.
        var frame = panel.GetNodeOrNull<TextureRect>("Frame");
        if (frame == null)
        {
            frame = MakeOverlay("Frame", isTop ? _frameTopTex : _frameBotTex);
            panel.AddChild(frame);
            frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        frame.Modulate = borderCol;

        if (panel.GetNodeOrNull<TextureRect>("Bevel") == null)
        {
            var bevel = MakeOverlay("Bevel", isTop ? _bevelTopTex : _bevelBotTex);
            panel.AddChild(bevel);
            bevel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
    }

    /// <summary>
    /// The school watermark for one half (layer 2): a SchoolSigilView centred in
    /// the body box, above the grain and below the content, so the rules text
    /// runs over it. Created once, re-seeded on every apply.
    /// </summary>
    private static void ApplySigil(Panel panel, CardHalf half, string cardId, string whichHalf)
    {
        if (panel == null) return;
        var sigil = panel.GetNodeOrNull<SchoolSigilView>("Sigil");
        if (sigil == null)
        {
            sigil = new SchoolSigilView { Name = "Sigil", MouseFilter = MouseFilterEnum.Ignore };
            panel.AddChild(sigil);
            // Index 1: after Grain, before the content control.
            panel.MoveChild(sigil, Mathf.Min(1, panel.GetChildCount() - 1));
            // Centred in the body box (below the name bar, above the tag row),
            // which is where a watermark belongs; the alpha, not the position,
            // is what keeps it out of the text's way.
            float size = UITheme.CardSigilSize;
            float bodyTop = UITheme.CardBodyTop;
            float bodyBottom = panel.CustomMinimumSize.Y - UITheme.CardTagRowHeight;
            sigil.Position = new Vector2(
                (UITheme.LibraryCardWidth - size) * 0.5f,
                bodyTop + (bodyBottom - bodyTop - size) * 0.5f);
            sigil.Size = new Vector2(size, size);
        }
        sigil.Visible = half != null;
        if (half != null) sigil.SetHalf(half, cardId, whichHalf);
    }

    /// <summary>A full-rect, mouse-transparent TextureRect that scales to its parent instead of forcing its own size.</summary>
    private static TextureRect MakeOverlay(string name, Texture2D tex)
    {
        return new TextureRect
        {
            Name = name,
            Texture = tex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private void StyleManaPip(string pipPanelPath, Color darkCol)
    {
        StyleManaGem(GetNodeOrNull<Panel>(pipPanelPath), darkCol);
    }

    /// <summary>
    /// The mana pip as a faceted gem in the school's dark colour: the gem texture is
    /// white with an ink outline, so Modulate does the colouring. The pip panel
    /// itself goes transparent; the ManaLabel stays on top as before.
    /// </summary>
    private static void StyleManaGem(Panel pip, Color darkCol)
    {
        if (pip == null) return;
        EnsureFaceTextures();
        pip.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        var gem = pip.GetNodeOrNull<TextureRect>("Gem");
        if (gem == null)
        {
            // IgnoreSize: without it the 48px texture becomes the pip's minimum
            // size and the gem swallows the name bar.
            gem = MakeOverlay("Gem", _gemTex);
            pip.AddChild(gem);
            pip.MoveChild(gem, 0);
            gem.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        gem.Modulate = darkCol;
    }

    /// <param name="onDark">True for the full view's art panel, where the chips sit on
    /// the dark tinted art and need a solid fill to read; false on the parchment halves.</param>
    private void PopulateElementTags(HBoxContainer container, CardHalf half, bool onDark = false)
    {
        if (container == null) return;
        foreach (Node c in container.GetChildren()) c.QueueFree();

        // Element chips. Each tag is one level of attunement in that element, so
        // every tag is shown on its own; a four-element half shows four. When the
        // row cannot fit the words, CompactRowIfOverflowing below turns these
        // into colour swatches rather than dropping any.
        foreach (var tag in half?.Tags ?? Array.Empty<string>())
        {
            var chip = MakeChip(ElementColors.GetLabel(tag), ElementColors.Get(tag), "", onDark);
            chip.SetMeta("element", true);
            container.AddChild(chip);
        }

        // Aim chip (cover_and_zoc_v1 §11): what the half aims at and how it
        // travels, so the player reads "Bolt 6" or "Burst 2" before dropping it.
        // Bolts get the darkest chip because they are the ones a wall stops.
        var summary = TargetingSummary.Describe(half?.Targeting);
        if (!string.IsNullOrEmpty(summary.Label))
        {
            var tint = summary.Delivery switch
            {
                Delivery.Bolt => UITheme.CardChipBolt,
                Delivery.Burst => UITheme.CardChipBurst,
                Delivery.Arc => UITheme.CardChipArc,
                _ => UITheme.CardChipGround
            };
            var chip = MakeChip(summary.Label, tint, summary.Tooltip, onDark);
            container.AddChild(chip);
            container.MoveChild(chip, 0);   // first in the row: aim before flavour
        }

        // Once (2026-10-04): a fight-long half can be cast once per fight. Rendered
        // from the same flag the rules check (CardHalf.OncePerFight), so the card
        // face and the rule cannot disagree. Reads "Used" after it has been cast.
        if (half != null && half.OncePerFight)
        {
            bool used = HalfSpentProvider != null && HalfSpentProvider(half);
            var once = MakeChip(used ? "Used" : "Once", used ? UITheme.TextDim : UITheme.Gold, OnceTooltip, onDark);
            once.Name = "OnceChip";
            container.AddChild(once);
        }

        // Speed badge at the far right of the row. The split-view row is a plain
        // HBox, so an expanding spacer pushes it over; the full view's row is
        // already right-aligned and needs none.
        if (!onDark)
        {
            container.AddChild(new Control
            {
                Name = "Spacer",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        container.AddChild(MakeSpeedBadge(half, onDark));

        // A row too wide for the half (three or four element tags, or a long aim
        // label beside two) drops the element chips to colour swatches, one per
        // tag, so the attunement count survives. Measured from the chips' own
        // minimum sizes, so no layout pass is needed.
        if (!onDark) CompactRowIfOverflowing(container);
    }

    private const string OnceTooltip =
        "Once: this half can be cast once per fight. Its effect lasts the rest of the fight, "
        + "and every copy of this card shares the limit.";

    /// <summary>Flips an existing Once chip to "Used" (or back) without rebuilding the row.</summary>
    private void RefreshOnceChip(HBoxContainer row, CardHalf half)
    {
        if (row == null || half == null || !half.OncePerFight)
            return;
        if (row.GetNodeOrNull<Label>("OnceChip") is not Label chip)
            return;
        bool used = HalfSpentProvider != null && HalfSpentProvider(half);
        string text = used ? "Used" : "Once";
        if (chip.Text == text)
            return;
        chip.Text = text;
        var tint = used ? UITheme.TextDim : UITheme.Gold;
        if (chip.GetThemeStylebox("normal") is StyleBoxFlat old)
        {
            var st = (StyleBoxFlat)old.Duplicate();
            var fill = tint;
            fill.A = UITheme.CardChipFillAlpha;
            st.BgColor = fill;
            st.BorderColor = tint;
            chip.AddThemeStyleboxOverride("normal", st);
        }
    }

    private static void CompactRowIfOverflowing(HBoxContainer row)
    {
        int sep = row.GetThemeConstant("separation");
        float width = 0f;
        int count = 0;
        foreach (Node n in row.GetChildren())
        {
            if (n is not Control c || c.Name == "Spacer") continue;
            width += c.GetCombinedMinimumSize().X;
            count++;
        }
        width += sep * Mathf.Max(0, count - 1);
        if (width <= UITheme.CardTagRowWidth) return;

        foreach (Node n in row.GetChildren())
        {
            if (n is not Label chip || !chip.HasMeta("element")) continue;
            chip.TooltipText = chip.Text + " (+1 attunement)";
            chip.MouseFilter = MouseFilterEnum.Pass;
            chip.Text = "";
            chip.CustomMinimumSize = new Vector2(UITheme.CardChipSwatchWidth, 16);

            // Solid pip. The pale fill exists to keep chip text legible; with no
            // text it just reads as an empty box, so the swatch takes the full
            // element colour with an ink edge.
            if (chip.GetThemeStylebox("normal") is StyleBoxFlat old)
            {
                var solid = new StyleBoxFlat { BgColor = old.BorderColor, BorderColor = UITheme.CardInk };
                solid.SetBorderWidthAll(1);
                solid.SetCornerRadiusAll(3);
                chip.AddThemeStyleboxOverride("normal", solid);
            }
        }
    }

    /// <summary>
    /// A footer chip. On the parchment face: tinted fill, one-pixel border and
    /// text all in <paramref name="tint"/>, so the chip sits under the card name
    /// in visual weight instead of over it. On a dark panel (<paramref name="onDark"/>):
    /// solid fill with contrast text, the only thing that reads there.
    /// Used for element tags and the aim pip.
    /// </summary>
    private static Label MakeChip(string text, Color tint, string tooltip, bool onDark)
    {
        var chip = new Label
        {
            Text = text,
            TooltipText = tooltip ?? "",
            CustomMinimumSize = new Vector2(0, 16),
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Off,
            MouseFilter = string.IsNullOrEmpty(tooltip) ? MouseFilterEnum.Ignore : MouseFilterEnum.Pass,
        };
        chip.AddThemeFontSizeOverride("font_size", UITheme.CardChipFontSize);

        StyleBoxFlat style;
        if (onDark)
        {
            chip.AddThemeColorOverride("font_color", ElementColors.GetTextColor(tint));
            style = new StyleBoxFlat { BgColor = tint };
        }
        else
        {
            // Ink, not the tint: pale tags (Glyph, Construct, Ice) do not carry
            // enough contrast on parchment as coloured text. The tint stays on
            // the border and fill, which is where the colour information lives.
            chip.AddThemeColorOverride("font_color", UITheme.CardInk);
            var fill = tint;
            fill.A = UITheme.CardChipFillAlpha;
            style = new StyleBoxFlat { BgColor = fill, BorderColor = tint };
            style.SetBorderWidthAll(1);
        }
        style.SetCornerRadiusAll(4);
        style.ContentMarginLeft = 5;
        style.ContentMarginRight = 5;
        style.ContentMarginTop = 1;
        style.ContentMarginBottom = 1;
        chip.AddThemeStyleboxOverride("normal", style);
        return chip;
    }

    private void SetChannelBadge(string nameBarPath, bool canChannel)
    {
        var nameBar = GetNodeOrNull<Control>(nameBarPath);
        if (nameBar == null) return;

        // Remove existing badge if present
        var existing = nameBar.GetNodeOrNull<Label>("ChannelBadge");
        existing?.QueueFree();

        if (!canChannel) return;

        var badge = new Label
        {
            Name = "ChannelBadge",
            Text = "⟳",
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        badge.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
        badge.AddThemeColorOverride("font_color", new Color(0.7f, 0.85f, 1f, 0.8f));
        nameBar.AddChild(badge);
    }

    // ── Full-card view (hover state: art on top, info on bottom) ───────────

    private void ShowFullCard(CardHalf half, bool isTop)
    {
        if (_fullCardView == null || half == null) return;

        var school = half.School;
        var borderColor = SchoolColors.GetBorderColor(school);
        var darkColor = SchoolColors.GetDarkColor(school);
        var rarityCol = UITheme.GetRarityColor(CardInstance.Rarity);

        // Art panel placeholder
        if (_artPanel != null)
        {
            var artStyle = new StyleBoxFlat();
            // The Enchanter's cipher is drawn for a dark ground and keeps it. Every other
            // school has no art yet, so its slot stays near parchment.
            artStyle.BgColor = school == CardSchool.Enchanter
                ? new Color(borderColor.R * 0.35f, borderColor.G * 0.35f, borderColor.B * 0.35f, 1f)
                : UITheme.SurfaceLight.Lerp(borderColor, UITheme.CardArtSlotTint);
            artStyle.CornerRadiusTopLeft = UITheme.CardFaceCornerRadius;
            artStyle.CornerRadiusTopRight = UITheme.CardFaceCornerRadius;
            artStyle.BorderColor = borderColor;
            artStyle.BorderWidthLeft = UITheme.BorderWidth;
            artStyle.BorderWidthTop = UITheme.BorderWidth;
            artStyle.BorderWidthRight = UITheme.BorderWidth;
            artStyle.BorderWidthBottom = 0;
            _artPanel.AddThemeStyleboxOverride("panel", artStyle);

            // Enchanter sigil. Every half of every Enchanter card has one and they
            // are generated, not authored, so this is the card art for the whole
            // school. Other schools fall through and keep the plain tinted panel.
            if (school == CardSchool.Enchanter)
            {
                if (_cipherView == null)
                {
                    _cipherView = new GlyphCipherView
                    {
                        Name = "CipherGlyph",
                        Lod = CipherLod.Card,
                        DarkBackground = true,
                        MouseFilter = MouseFilterEnum.Ignore,
                    };
                    // Parent BEFORE presetting: SetAnchorsAndOffsetsPreset derives its
                    // offsets from the current parent's rect, so calling it while the
                    // node is still orphaned produces a rect larger than the panel and
                    // the sigil spills over the card border. The margin keeps the rim
                    // off the border; index 0 keeps the badge and element tags on top.
                    _artPanel.AddChild(_cipherView);
                    _artPanel.MoveChild(_cipherView, 0);
                    _cipherView.SetAnchorsAndOffsetsPreset(
                        LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
                }

                // The ALLY hub punches its centre out, so the punch has to match
                // the art panel behind it.
                _cipherView.PaperColor = artStyle.BgColor;

                string cipherCardId = CardInstance?.BlueprintId;
                _cipherView.Visible = !string.IsNullOrEmpty(cipherCardId)
                    && _cipherView.SetSpell(cipherCardId, isTop ? "top" : "bottom", half);
            }
            else if (_cipherView != null)
            {
                _cipherView.Visible = false;
            }
        }

        // School badge
        if (_schoolBadge != null)
        {
            _schoolBadge.Text = SchoolColors.GetBadgeText(school);
            var badgeStyle = new StyleBoxFlat { BgColor = borderColor };
            badgeStyle.SetCornerRadiusAll(UITheme.CornerRadiusLg);
            _schoolBadge.AddThemeStyleboxOverride("normal", badgeStyle);
        }

        // Element tags (on the dark art panel, so solid chips)
        PopulateElementTags(_elementTagContainer, half, onDark: true);

        // Divider
        if (_fullDivider != null)
        {
            var divStyle = new StyleBoxFlat { BgColor = rarityCol };
            _fullDivider.AddThemeStyleboxOverride("panel", divStyle);
        }

        // Info panel border
        if (_fullInfoPanel != null)
        {
            var infoStyle = new StyleBoxFlat();
            infoStyle.BgColor = UITheme.SurfaceLight;
            infoStyle.BorderColor = borderColor;
            infoStyle.BorderWidthLeft = UITheme.BorderWidth;
            infoStyle.BorderWidthRight = UITheme.BorderWidth;
            infoStyle.BorderWidthBottom = UITheme.BorderWidth;
            infoStyle.BorderWidthTop = 0;
            infoStyle.CornerRadiusBottomLeft = UITheme.CardFaceCornerRadius;
            infoStyle.CornerRadiusBottomRight = UITheme.CardFaceCornerRadius;
            _fullInfoPanel.AddThemeStyleboxOverride("panel", infoStyle);
        }

        // Mana pip
        StyleManaGem(_fullManaLabel?.GetParent() as Panel, darkColor);

        // Spell info
        _lastFullHalf = half;                       // U3e: so RefreshManaPips can repaint it
        if (_fullManaLabel != null) ApplyManaPip(_fullManaLabel, half);
        FitName(_fullNameLabel, half.Name, UITheme.CardNameMaxWidth);

        // Channel strip
        bool canChannel = half?.CanChannel ?? false;
        string chText = canChannel ? $"[Shift+Drop] Channel: cast as Stage {(/* tier */ 0) + 1} (+1 mana)" : "";

        // Full-view rules: the authored text, through the same emphasis pass the
        // split halves use (ApplyRulesText), so the two views read identically.
        // The aim pip lives in the art panel's tag row (PopulateElementTags
        // above), and its tooltip carries the cover rule, so nothing is appended
        // here. The channel hint moved to the tooltip.
        if (_fullRulesLabel != null)
        {
            ApplyRulesText(_fullRulesLabel, half);
            _fullRulesLabel.TooltipText = (half?.CanChannel ?? false) ? "Hold Shift to channel (+1 mana)" : "";
        }

        // Hide channel panel entirely; it is no longer used
        if (_fullChannelPanel != null)
            _fullChannelPanel.Visible = false;

        _fullCardView.Visible = true;
        _fullCardView.Modulate = new Color(1, 1, 1, 0);
        _fullViewHalf = isTop ? "top" : "bottom";

        // Crossfade: split out, full in
        _transitionTween?.Kill();
        _transitionTween = CreateTween().SetParallel(true);
        _transitionTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);

        _transitionTween.TweenProperty(_splitView, "modulate",
            new Color(1, 1, 1, 0), UITheme.AnimNormal);

        _transitionTween.TweenProperty(_fullCardView, "modulate",
            Colors.White, UITheme.AnimNormal).SetDelay(0.05f);

        _fullCardView.Scale = new Vector2(0.97f, 0.97f);
        _transitionTween.TweenProperty(_fullCardView, "scale",
            Vector2.One, UITheme.AnimNormal).SetDelay(0.05f);
    }

    private void HideFullCard()
    {
        if (_fullCardView == null) return;

        _transitionTween?.Kill();
        _transitionTween = CreateTween().SetParallel(true);
        _transitionTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);

        _transitionTween.TweenProperty(_fullCardView, "modulate",
            new Color(1, 1, 1, 0), UITheme.AnimFast);
        _transitionTween.TweenProperty(_splitView, "modulate",
            Colors.White, UITheme.AnimNormal).SetDelay(0.03f);

        // Hide the full view node after fade completes to free up input
        _transitionTween.Chain().TweenCallback(Callable.From(() =>
        {
            if (_fullViewHalf == "none" && _fullCardView != null)
                _fullCardView.Visible = false;
        }));

        _fullViewHalf = "none";
    }

    // ═════════════════════════════════════════════════════════════════════
    //  Hover / lift
    // ═════════════════════════════════════════════════════════════════════

    private void OnCardEnter()
    {
        if (_cardIsLifted || !_entryTweenComplete) return;

        _cardIsLifted = true;
        _notOnCardTimer = 0f;

        _cardTween?.Kill();
        _cardTween = CreateTween().SetParallel(true);
        _cardTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _cardTween.TweenProperty(this, "rotation", _restRotation * 0.2f, 0.15f);
        _cardTween.TweenProperty(this, "scale", new Vector2(1.05f, 1.05f), 0.15f);
        ZIndex = 100;

        _deckUiManager?.OnCardHoverChanged(this, true);
        EmitSignal(SignalName.CardHalfHovered, this, _lastHoveredTop, true);
    }

    private void OnCardMaybeExit()
    {
        CallDeferred(nameof(CheckCardExit));
        EmitSignal(SignalName.CardHalfHovered, this, _lastHoveredTop, false);
    }

    private void CheckCardExit()
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        if (topArea.GetGlobalRect().HasPoint(mouse) ||
            bottomArea.GetGlobalRect().HasPoint(mouse)) return;
        DoCardExit();
    }

    private void DoCardExit()
    {
        if (!_cardIsLifted) return;

        _cardIsLifted = false;
        _notOnCardTimer = 0f;
        _currentHalf = "none";
        _pendingHalf = "none";
        _halfTimer = 0f;

        HideFullCard();

        // Ensure split view is fully visible (safety if transition tween was mid-fade)
        _transitionTween?.Kill();
        if (_splitView != null)
            _splitView.Modulate = Colors.White;
        if (_fullCardView != null)
        {
            _fullCardView.Visible = false;
            _fullCardView.Modulate = new Color(1, 1, 1, 0);
        }

        _cardTween?.Kill();
        _cardTween = CreateTween().SetParallel(true);
        _cardTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _cardTween.TweenProperty(this, "rotation", _restRotation, 0.12f);
        _cardTween.TweenProperty(this, "scale", Vector2.One * RestScale, 0.12f);
        ZIndex = 0;

        _deckUiManager?.OnCardHoverChanged(this, false);
        RefreshAffordability(_lastKnownMana);
    }

    // ═════════════════════════════════════════════════════════════════════
    //  Half highlight + full-card toggle
    // ═════════════════════════════════════════════════════════════════════

    // ── §7c reaction window ──────────────────────────────────────────────
    // While a priority window is open, halves that cannot be cast as a
    // response (not Reflex speed) render darkened + desaturated. Halves that
    // ARE Reflex keep the normal affordability read (dimmed when short).

    private bool _reactionWindow = false;

    /// <summary>Toggle reaction-window rendering (set by DeckUiManager when a
    /// priority window opens/closes). Re-resolves both halves' base colors.</summary>
    public void SetReactionWindow(bool open)
    {
        if (_reactionWindow == open)
            return;
        _reactionWindow = open;
        RefreshAffordability(_lastKnownMana);
    }

    private bool HalfReactionLocked(CardHalf half)
        => (_reactionWindow && !IsReflex(half))
           || (HalfSpentProvider != null && half != null && HalfSpentProvider(half));

    /// <summary>Set by CombatManager: true when the selected unit may cast this half as a
    /// response, printed speed and granted speed both counted.</summary>
    public static Func<CardHalf, bool> ReflexProvider;

    private static bool IsReflex(CardHalf half) =>
        half != null && (half.Speed == PlaySpeed.Reflex || (ReflexProvider?.Invoke(half) ?? false));

    /// <summary>Set by CombatManager: true for a once-per-fight half already cast this
    /// fight. Such a half reads as locked, exactly like a Studied half in a Reflex window.</summary>
    public static Func<CardHalf, bool> HalfSpentProvider;

    // ── U3e: the tithe has to be visible ON THE CARD ────────────────────────
    // Before this, the pip printed half.ManaCost and HalfBaseColor compared
    // half.ManaCost to available mana. Under a tithe_aura BOTH were wrong: the card
    // showed a price the player would not pay, and a half they could no longer afford
    // still read as castable. The action log said so; nobody reads the action log
    // while deciding which card to drag. Playtest PT-U3e-1.

    /// <summary>This half's price after the enemy mana tax. Falls back to the printed
    /// cost outside combat, where no provider is wired.</summary>
    private int EffCost(CardHalf half)
    {
        int printed = half?.ManaCost ?? 0;
        // Per-card (2026-07-29): priced against THIS card instance, so a discount on
        // one copy of Magic Missile does not repaint every copy in hand.
        return _deckUiManager?.EffectiveCost(printed, CardInstance) ?? printed;
    }

    private bool IsTaxed(CardHalf half) => EffCost(half) > (half?.ManaCost ?? 0);

    private bool IsDiscounted(CardHalf half) => EffCost(half) < (half?.ManaCost ?? 0);

    /// <summary>Repaints both mana pips with the taxed number, tinted when inflated.
    /// Called from RefreshAffordability rather than from ApplyCardData because the
    /// DeckUiManager back-reference is set AFTER SetCard, so at populate time there is
    /// nothing to ask.</summary>
    private void RefreshManaPips()
    {
        ApplyManaPip(_topManaLabel, TopHalf);
        ApplyManaPip(_botManaLabel, BottomHalf);
        if (_fullManaLabel != null && _lastFullHalf != null)
            ApplyManaPip(_fullManaLabel, _lastFullHalf);
    }

    private void ApplyManaPip(Label label, CardHalf half)
    {
        if (label == null)
            return;
        label.Text = EffCost(half).ToString();
        // Warning, not Danger: Danger already means "you cannot afford this". An
        // inflated price the player CAN still pay is a different fact and must read
        // as a different colour. A DISCOUNTED price (2026-07-29: Precognition's kept
        // card, a Perfected card) reads as a third: the affordance colour, because a
        // lowered price is an invitation.
        // Daylight glass trial: a price the player cannot pay is the one red thing on
        // the card, and it beats the tax and discount tints. The half itself is dimmed
        // (HalfBaseColor), not painted red.
        label.Modulate = EffCost(half) > _lastKnownMana ? UITheme.Danger
                       : IsTaxed(half) ? UITheme.Warning
                       : IsDiscounted(half) ? UITheme.Success
                       : Colors.White;
    }

    /// <summary>Idle base color for a half: reaction-locked beats affordability.</summary>
    private Color HalfBaseColor(CardHalf half)
    {
        if (HalfReactionLocked(half))
            return UITheme.CardReactionLocked;
        return EffCost(half) > _lastKnownMana
            ? UITheme.CardUnaffordable : UITheme.SurfaceLight;
    }

    /// <summary>Hover color for a half: a reaction-locked half never lights up
    /// as castable, so hovering it keeps the locked read.</summary>
    private Color HalfActiveColor(CardHalf half, Color activeColor)
        => HalfReactionLocked(half) ? UITheme.CardReactionLocked : activeColor;

    private void ApplyHalfHighlight(string activeHalf)
    {
        _halfTween?.Kill();
        _halfTween = CreateTween().SetParallel(true);
        _halfTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);

        if (activeHalf == "top")
        {
            _halfTween.TweenProperty(_topPanel, "modulate",
                HalfActiveColor(TopHalf, UITheme.CardTopActive), 0.1f);
            _halfTween.TweenProperty(_bottomPanel, "modulate",
                HalfReactionLocked(BottomHalf) ? UITheme.CardReactionLocked : UITheme.CardDim, 0.1f);
            ShowFullCard(TopHalf, true);
        }
        else if (activeHalf == "bottom")
        {
            _halfTween.TweenProperty(_topPanel, "modulate",
                HalfReactionLocked(TopHalf) ? UITheme.CardReactionLocked : UITheme.CardDim, 0.1f);
            _halfTween.TweenProperty(_bottomPanel, "modulate",
                HalfActiveColor(BottomHalf, UITheme.CardBottomActive), 0.1f);
            ShowFullCard(BottomHalf, false);
        }
        else
        {
            _halfTween.TweenProperty(_topPanel, "modulate", HalfBaseColor(TopHalf), 0.1f);
            _halfTween.TweenProperty(_bottomPanel, "modulate", HalfBaseColor(BottomHalf), 0.1f);
            HideFullCard();
        }
    }

    public void RefreshAffordability(int currentMana)
    {
        _lastKnownMana = currentMana;
        RefreshOnceChip(_topElementTags, TopHalf);
        RefreshOnceChip(_botElementTags, BottomHalf);

        // U3e: pips first, and OUTSIDE the discard-flag early-return below. A card
        // flagged for overflow discard still has a price the player needs to read.
        // The amber pulse owns the panel modulate, not the number.
        RefreshManaPips();
        RefreshGlow();

        // Don't override panel colors if discard flagged; the amber pulse takes visual priority
        if (_isDiscardFlagged) return;

        _topPanel.Modulate = HalfBaseColor(TopHalf);
        _bottomPanel.Modulate = HalfBaseColor(BottomHalf);
    }

    /// <summary>
    /// Daylight glass trial. Creates the glow behind the card on first call and
    /// tints it to the school colour. It stays hidden until RefreshGlow shows it.
    /// </summary>
    private void ApplyGlow(Color schoolCol)
    {
        if (_visualNode == null) return;
        if (_glow == null)
        {
            _glow = new Panel
            {
                Name = "Glow",
                MouseFilter = MouseFilterEnum.Ignore,
                Visible = false,
            };
            _visualNode.AddChild(_glow);
            _visualNode.MoveChild(_glow, 0);   // behind both views
            _glow.Position = Vector2.Zero;
            _glow.Size = new Vector2(UITheme.HandCardWidth, UITheme.HandCardHeight);
        }

        var style = new StyleBoxFlat
        {
            DrawCenter = false,
            ShadowColor = new Color(schoolCol.R, schoolCol.G, schoolCol.B, UITheme.CardGlowAlpha),
            ShadowSize = UITheme.CardGlowSize,
        };
        style.SetCornerRadiusAll(UITheme.CardGlowCornerRadius);
        _glow.AddThemeStyleboxOverride("panel", style);
        RefreshGlow();
    }

    /// <summary>A half the player could cast right now: affordable and not locked.</summary>
    private bool HalfCastable(CardHalf half)
        => half != null && !HalfReactionLocked(half) && EffCost(half) <= _lastKnownMana;

    /// <summary>
    /// The glow means "you can cast this now". It shows only on hand cards in a
    /// fight (the only cards with a DeckUiManager), and only while a half is castable.
    /// </summary>
    private void RefreshGlow()
    {
        if (_glow == null) return;
        _glow.Visible = _deckUiManager != null
            && (HalfCastable(TopHalf) || HalfCastable(BottomHalf));
    }

    public void SetDiscardFlagged(bool flagged)
    {
        if (_isDiscardFlagged == flagged) return;
        _isDiscardFlagged = flagged;

        _amberPulseTween?.Kill();

        if (flagged)
        {
            // Start pulsing amber on the whole card visual
            _amberPulseTween = CreateTween().SetLoops();
            _amberPulseTween.SetEase(Tween.EaseType.InOut)
                            .SetTrans(Tween.TransitionType.Sine);
            _amberPulseTween.TweenProperty(_visualNode, "modulate", UITheme.CardDiscardPulse, 0.5f);
            _amberPulseTween.TweenProperty(_visualNode, "modulate", Colors.White, 0.5f);
        }
        else
        {
            // Restore normal modulate; affordability will handle panel colors
            _visualNode.Modulate = Colors.White;
            RefreshAffordability(_lastKnownMana);
        }
    }

    // ═════════════════════════════════════════════════════════════════════
    //  Rest transform / draw-in animation
    // ═════════════════════════════════════════════════════════════════════

    public void SetRestTransform(Vector2 position, float rotation)
    {
        bool isFirstPlacement = !HasBeenPlaced;
        HasBeenPlaced = true;
        _originalPosition = position;
        _restRotation = rotation;
        _entryTweenComplete = false;
        _cardIsLifted = false;
        _notOnCardTimer = 0f;
        int generation = ++_restTransformGeneration;

        if (isFirstPlacement)
        {
            Vector2 screenSize = GetViewport().GetVisibleRect().Size;
            Position = new Vector2(position.X, screenSize.Y + 50f);
            Rotation = rotation;
            Modulate = new Color(1, 1, 1, 0f);
            Scale = Vector2.One * RestScale;

            float delay = GetIndex() * 0.09f;
            var tween = CreateTween().SetParallel(true);
            tween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
            tween.TweenProperty(this, "position", position, 0.45f).SetDelay(delay);
            tween.TweenProperty(this, "rotation", rotation, 0.45f).SetDelay(delay);
            tween.TweenProperty(this, "modulate", Colors.White, 0.30f).SetDelay(delay + 0.10f);

            var timer = GetTree().CreateTimer(delay + 0.45f);
            timer.Timeout += () =>
            {
                if (generation == _restTransformGeneration)
                    _entryTweenComplete = true;
            };
        }
        else
        {
            _entryTweenComplete = true;
        }
    }

    /// <summary>
    /// Forces the card into a static visible state immediately,
    /// bypassing the draw-in animation. Use for preview/library display.
    /// </summary>
    public void SetStaticDisplay(float scale = 1f)
    {
        _entryTweenComplete = true;
        HasBeenPlaced = true;
        SetProcess(false);

        // Cancel any in-flight tweens
        _cardTween?.Kill();

        Modulate = Colors.White;
        Rotation = 0f;
        Position = Vector2.Zero;
        Scale = new Vector2(scale, scale);
    }

    // ── Previews ─────────────────────────────────────────────────

    // Above 0 on a card made by AddPreview: _Ready pins the card at this scale in place of
    // parking it for the draw-in animation.
    private float _previewScale;
    private bool _previewHover;
    private bool _previewLitTop;
    private bool _previewLitBottom;

    /// <summary>A card shown for reading, on any screen outside the hand: still, at its place
    /// in <paramref name="host"/> and at this scale from its first frame, whether or not the
    /// host is in the tree yet. It ignores the mouse unless <paramref name="mouse"/> is set, so
    /// a button under it works. With <paramref name="hover"/> it also turns to its full art
    /// under the pointer. A lit half takes the brighter border of an upgrade.</summary>
    public static CardUi AddPreview(Control host, PackedScene scene, CardHalf top, CardHalf bottom, float scale,
                                    bool mouse = false, bool hover = false, bool litTop = false, bool litBottom = false)
    {
        var ui = scene.Instantiate<CardUi>();
        ui.SetCard(top, bottom);
        ui.PlacePreview(host, scale, mouse, hover, litTop, litBottom);
        return ui;
    }

    /// <summary>As above for a whole <see cref="Card"/>, which also colours the divider by its
    /// rarity.</summary>
    public static CardUi AddPreview(Control host, PackedScene scene, Card card, float scale,
                                    bool mouse = false, bool hover = false)
    {
        var ui = scene.Instantiate<CardUi>();
        ui.SetCard(card);
        ui.PlacePreview(host, scale, mouse, hover, false, false);
        return ui;
    }

    private void PlacePreview(Control host, float scale, bool mouse, bool hover, bool litTop, bool litBottom)
    {
        _previewScale = scale;
        _previewHover = hover;
        _previewLitTop = litTop;
        _previewLitBottom = litBottom;
        AnchorLeft = AnchorTop = AnchorRight = AnchorBottom = 0f;   // the scene anchors to a full screen
        OffsetLeft = OffsetTop = 0f;
        OffsetRight = UITheme.LibraryCardWidth;
        OffsetBottom = UITheme.LibraryCardHeight;
        PivotOffset = Vector2.Zero;
        SetProcess(false);
        if (!mouse)
            IgnoreMouse(this);
        host.AddChild(this);
    }

    private void PinPreview()
    {
        SetStaticDisplay(_previewScale);
        _entryTweenComplete = _previewHover;   // OnCardEnter answers the pointer only once this is set
        SetHalfHighlight(_previewLitTop, _previewLitBottom);
    }

    private static void IgnoreMouse(Control root)
    {
        root.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var child in root.GetChildren())
        {
            if (child is Control c)
                IgnoreMouse(c);
        }
    }

    /// <summary>
    /// Highlights one or both card halves with a brightened border tint.
    /// Call after SetStaticDisplay so the tint isn't overwritten by
    /// the affordability refresh or draw-in animation.
    /// </summary>
    public void SetHalfHighlight(bool highlightTop, bool highlightBottom)
    {
        if (_topPanel != null)
            _topPanel.Modulate = highlightTop
                ? new Color(2.0f, 1.2f, 0.6f, 1f)  // warm orange-gold for top
                : Colors.White;

        if (_bottomPanel != null)
            _bottomPanel.Modulate = highlightBottom
                ? new Color(0.6f, 1.4f, 2.0f, 1f)  // cool blue for bottom
                : Colors.White;
    }

    // ═════════════════════════════════════════════════════════════════════
    //  Drag handling
    // ═════════════════════════════════════════════════════════════════════

    private void OnCardGuiInput(InputEvent @event, bool isTop)
    {
        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed)
            {
                _dragPressed = true;
                _dragQueued = false;
                _dragStartPosition = mb.GlobalPosition;
                _dragTopCard = isTop;
            }
            else
            {
                _dragPressed = false;
                if (!_dragQueued) SnapBack();
            }
        }
        else if (_dragPressed && @event is InputEventMouseMotion motion)
        {
            if (!_dragQueued &&
                (motion.GlobalPosition - _dragStartPosition).Length() > DragThreshold)
            {
                _dragQueued = true;
                PlayGrabAnimation();
                GetViewport().SetInputAsHandled();
            }
        }
    }

    private void PlayGrabAnimation()
    {
        _cardTween?.Kill();
        _cardTween = CreateTween().SetParallel(true);
        _cardTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        _isDragging = true;
        HideFullCard();

        float tiltDir = _dragTopCard ? -0.06f : 0.06f;
        _cardTween.TweenProperty(this, "rotation", _restRotation * 0.2f + tiltDir, UITheme.AnimFast);
        _cardTween.TweenProperty(this, "scale", new Vector2(0.92f, 0.92f), UITheme.AnimFast);
        _cardTween.TweenProperty(this, "modulate", UITheme.CardDragGhost, UITheme.AnimFast);
        ZIndex = 200;

        // Notify GameRunner to show range highlight for the dragged half
        var half = _dragTopCard ? TopHalf : BottomHalf;
        EmitSignal(SignalName.CardHalfHovered, this, _dragTopCard, true);
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        _isDragging = true;
        DragPayloadManager.DraggedCard = this;
        DragPayloadManager.IsTopHalf = _dragTopCard;
        DragPayloadManager.IsDragging = true;
        return new Godot.Collections.Dictionary
        {
            { "card", this },
            { "is_top", _dragTopCard }
        };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        return data.Obj is Godot.Collections.Dictionary dict && dict.ContainsKey("card");
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.Obj is Godot.Collections.Dictionary dict &&
            dict.ContainsKey("card"))
        {
            var droppedCard = (CardUi)dict["card"].AsGodotObject();
            droppedCard._isDragging = false;
            droppedCard.Modulate = Colors.White;

            var container = GetParent();
            if (container is Control control)
            {
                int dropIndex = control.GetChildren().IndexOf(this);
                control.RemoveChild(droppedCard);
                control.AddChild(droppedCard);
                control.MoveChild(droppedCard, dropIndex);
                droppedCard.SnapBack();
                EmitSignal(SignalName.CardDropped);
            }
        }
        DragPayloadManager.IsDragging = false;
    }

    private void SnapBack()
    {
        _isDragging = false;
        DoCardExit();

        // Bug fix (2026-07-17): PlayGrabAnimation ghosts the ROOT modulate
        // (UITheme.CardDragGhost, α 0.88) on drag start, but DoCardExit only
        // restores rotation/scale, so a card returning from a FAILED cast
        // stayed slightly transparent in the hand. (_DropData's reorder path
        // already resets modulate; this path never did.) Restore explicitly,
        // independent of DoCardExit's early-return and its _cardTween.
        var restore = CreateTween();
        restore.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        restore.TweenProperty(this, "modulate", Colors.White, 0.12f);

        DragPayloadManager.IsDragging = false;
        EmitSignal(SignalName.CardDropped);
    }

    public void EndDrag()
    {
        SnapBack();
    }
}
