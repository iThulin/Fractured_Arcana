using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CardRewardScreen.cs
//
// Purpose:        Mid-run card reward screen. Shown after every
//                 combat win before returning to the overworld.
//                 Presents 3 draft choices (weighted by rarity;
//                 the last slot is always Adept for non-Adept
//                 schools, and a card from a school the party
//                 knows for an Adept; Legendaries are never
//                 offered, since they are Regalia). Player picks 1 or
//                 skips. Chosen card is added to PlayerDeckSave
//                 collection (stash) via PlayerDeckService.
//                 On skip or pick, routes back to overworld via
//                 EncounterRouter.
// Layer:          UI
// Collaborators:  CardDatabase.cs (DraftablePool / WeightedDraftPool),
//                 PlayerDeckService.cs (AddCardToCollection),
//                 SaveManager.cs (ActiveSave + Save),
//                 EncounterRouter.cs (ReturnToOverworld),
//                 CardUi.cs (card display, CardUIScene export),
//                 UITheme.cs, SchoolColors.cs
// ============================================================

public partial class CardRewardScreen : Control
{
    [Export] public PackedScene CardUIScene;

    // How many cards the draft offers. The LAST slot is always the Adept
    // (neutral) slot for non-Adept schools, the 2026-07-10 ruling, finally
    // enacted in the live path. For an Adept it is the off-school slot
    // (OffSchoolCards). See GenerateOffers.
    private const int SlotCount = 3;

    public const string ScenePath = "res://Scenes/UI/CardRewardScreen.tscn";

    private HBoxContainer _cardRow;
    private Label _titleLabel;
    private Label _subLabel;
    private Button _skipButton;

    // The three blueprints shown this draft
    private List<CardBlueprint> _offered = new();
    private CardSchool _school;   // the wizard's
    private bool _chosen = false;

    public override void _Ready()
    {
        CallDeferred(nameof(BuildUI));
    }

    // ═════════════════════════════════════════════════════════════════════
    // Build
    // ═════════════════════════════════════════════════════════════════════

    private void BuildUI()
    {
        GD.Print("[UpgradeScreen] BuildUI started");
        // Background overlay: a semi-opaque dark panel over combat remnants
        var bg = new ColorRect { Color = new Color(0.04f, 0.04f, 0.08f, 0.96f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        // Centered content column
        var center = new VBoxContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        center.AddThemeConstantOverride("separation", 24);
        // Margin so content isn't flush against edges
        var margin = new MarginContainer();
        margin.SetAnchorsPreset(LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 80);
        margin.AddThemeConstantOverride("margin_right", 80);
        margin.AddThemeConstantOverride("margin_top", 60);
        margin.AddThemeConstantOverride("margin_bottom", 60);
        AddChild(margin);
        margin.AddChild(center);

        // Title
        _titleLabel = new Label
        {
            Text = "VICTORY",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _titleLabel.AddThemeFontSizeOverride("font_size", UITheme.FontSizeTitle);
        _titleLabel.AddThemeColorOverride("font_color", UITheme.Gold);
        center.AddChild(_titleLabel);

        // Sub-title
        _subLabel = new Label
        {
            Text = "Choose a card to add to your collection, or skip.",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _subLabel.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        _subLabel.AddThemeColorOverride("font_color", UITheme.TextSecondary);
        center.AddChild(_subLabel);

        // Splinter reward info
        var router = EncounterRouter.Instance;
        if (router != null && router.SplinterReward > 0)
        {
            var splinterLbl = new Label
            {
                Text = $"+{router.SplinterReward} Arcane Splinters earned",
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            splinterLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            splinterLbl.AddThemeColorOverride("font_color", new Color(0.6f, 0.85f, 1f));
            center.AddChild(splinterLbl);
        }

        // Card row: three cards side by side
        _cardRow = new HBoxContainer();
        _cardRow.AddThemeConstantOverride("separation", 32);
        _cardRow.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _cardRow.SizeFlagsVertical = SizeFlags.ExpandFill;
        center.AddChild(_cardRow);

        // Generate offers
        GenerateOffers();
        PopulateCardRow();

        // Skip button
        _skipButton = new Button
        {
            Text = "Skip: Take Nothing",
            CustomMinimumSize = new Vector2(260, 48),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        };
        _skipButton.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        UITheme.ApplyButtonStyle(_skipButton, isPrimary: false);
        _skipButton.Pressed += OnSkip;
        center.AddChild(_skipButton);
    }

    // ═════════════════════════════════════════════════════════════════════
    // Card generation
    // ═════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Rolls the three offers. Two rules changed here on 2026-08-04
    /// (docs/progression_card_acquisition_v1.md §1d, §5, §6a):
    ///
    ///  • Pools now come from <see cref="CardDatabase.WeightedDraftPool"/>, which
    ///    applies the unlock gate and drops Legendaries. This screen used to build
    ///    its own pool filtered on school alone, so every card in the game was
    ///    offerable on run one and the Ledger's unlock list was write-only.
    ///
    ///  • The 2026-07-10 Adept-as-neutral ruling is now actually in effect: the
    ///    LAST slot always offers an Adept card. It had been implemented only in
    ///    the dead CardDatabase.GetDraftChoices, while this live path rolled an
    ///    independent 30% per slot, so ~34% of drafts offered no Adept card at
    ///    all. The old GenericChance constant is gone with it.
    /// </summary>
    private void GenerateOffers()
    {
        _offered.Clear();

        var save = SaveManager.ActiveSave;
        var school = Enum.TryParse<CardSchool>(save?.SelectedSchool, ignoreCase: true, out var s)
                     ? s : CardSchool.Elementalist;
        _school = school;

        // From the fight's own numbers, so a game closed on this screen offers the same cards again.
        var router = EncounterRouter.Instance;
        var rng = new Random((int)GlyphCipher.Fnv1a32($"{save?.Cycle?.WorldSeed}|{router?.SavedCombatHexCoord}|"
            + $"{router?.GoldReward}|{router?.SplinterReward}|{router?.MaterialReward}"));
#if DEBUG
        if (HeadlessCombat.OnCampaign)
            rng = new Random(HeadlessCombat.FieldShuffle);
#endif

        var schoolPool = CardDatabase.WeightedDraftPool(school, save);

        // The last slot. Other schools get the Adept fundamentals. An Adept gets a card from
        // a school the party knows, each equally likely, or an Adept card while it knows none.
        List<CardBlueprint> neutralPool;
        if (school != CardSchool.Adept)
        {
            neutralPool = CardDatabase.WeightedDraftPool(CardSchool.Adept, save);
        }
        else
        {
            var openPools = OffSchoolCards.OpenPools(save);
            neutralPool = openPools.Count > 0 ? openPools[rng.Next(openPools.Count)] : new List<CardBlueprint>();
        }

        var usedIds = new HashSet<string>();

        // Shardfall H6c: the Athenaeum Restored offers one more card.
        int slots = SlotCount + (Pinnacles.Has(save, Pinnacles.Athenaeum) ? Pinnacles.AthenaeumExtraCards : 0);
        for (int i = 0; i < slots; i++)
        {
            bool isNeutralSlot = (i == slots - 1) && neutralPool.Count > 0;
            var pool = isNeutralSlot ? neutralPool : schoolPool;

            // Either pool can be empty on a narrow unlock set, so fall through to
            // whichever still has cards rather than showing a blank slot.
            if (pool.Count == 0)
                pool = schoolPool.Count > 0 ? schoolPool : neutralPool;
            if (pool.Count == 0)
                break;

            // Try up to 10 times to avoid duplicates
            CardBlueprint pick = null;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                var candidate = pool[rng.Next(pool.Count)];
                if (!usedIds.Contains(candidate.Id))
                { pick = candidate; break; }
            }
            // Fallback: allow duplicate if pool too small
            pick ??= pool[rng.Next(pool.Count)];

            usedIds.Add(pick.Id);
            _offered.Add(pick);
        }

        if (_offered.Count == 0)
            GD.PrintErr($"[CardReward] No offers generated for {school}: " +
                        $"school pool {schoolPool.Count}, neutral pool {neutralPool.Count}.");
    }

    // ═════════════════════════════════════════════════════════════════════
    // Card row population
    // ═════════════════════════════════════════════════════════════════════

    private void PopulateCardRow()
    {
        foreach (Node child in _cardRow.GetChildren())
            child.QueueFree();

        if (_offered.Count == 0)
        {
            var none = new Label { Text = "No cards available." };
            none.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
            none.AddThemeColorOverride("font_color", UITheme.TextDim);
            _cardRow.AddChild(none);
            return;
        }

        foreach (var bp in _offered)
            _cardRow.AddChild(BuildCardSlot(bp));
    }

    private Control BuildCardSlot(CardBlueprint bp)
    {
        float scale = 0.90f;
        float cardW = UITheme.LibraryCardWidth * scale;
        float cardH = UITheme.LibraryCardHeight * scale;

        // Outer VBox: card + pick button below
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 12);
        col.SizeFlagsVertical = SizeFlags.ShrinkBegin;

        // Wrapper so the CardUi renders at the right size
        var wrapper = new Control
        {
            CustomMinimumSize = new Vector2(cardW, cardH),
            ClipContents = false,
        };
        col.AddChild(wrapper);

        if (CardUIScene != null)
        {
            CardUi.AddPreview(wrapper, CardUIScene, bp.Prebuilt.TopHalf, bp.Prebuilt.BottomHalf, scale, mouse: true);
        }
        else
        {
            // Fallback text card if CardUIScene not assigned
            var fallback = BuildTextCardFallback(bp);
            fallback.CustomMinimumSize = new Vector2(cardW, cardH);
            wrapper.AddChild(fallback);
        }

        // Rarity label
        var rarityLbl = new Label
        {
            Text = bp.Rarity.ToString().ToUpper(),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        rarityLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        rarityLbl.AddThemeColorOverride("font_color", UITheme.GetRarityColor(bp.Rarity));
        col.AddChild(rarityLbl);

        // What an off-school card needs from the board before it works. Every slot of an
        // Adept's draft keeps the room for it, so the buttons stay level.
        if (_school == CardSchool.Adept)
        {
            var needsLbl = new Label
            {
                Text = bp.School != CardSchool.Adept ? OffSchoolCards.NeedsLine(bp.Id) : "",
                HorizontalAlignment = HorizontalAlignment.Center,
                CustomMinimumSize = new Vector2(cardW, UITheme.DraftNeedsHeight),
            };
            needsLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            needsLbl.AddThemeColorOverride("font_color", UITheme.TextSecondary);
            col.AddChild(needsLbl);
        }

        // Pick button
        var pickBtn = new Button
        {
            Text = "Add to Collection",
            CustomMinimumSize = new Vector2(cardW, 40),
        };
        pickBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        UITheme.ApplyButtonStyle(pickBtn, isPrimary: true);
        var capturedBp = bp;
        pickBtn.Pressed += () => OnCardPicked(capturedBp);
        col.AddChild(pickBtn);

        return col;
    }

    /// <summary>Text-only fallback card panel used when CardUIScene is null.</summary>
    private Control BuildTextCardFallback(CardBlueprint bp)
    {
        var panel = new PanelContainer();
        var style = new StyleBoxFlat
        {
            BgColor = UITheme.SurfaceLight,
            BorderColor = SchoolColors.GetBorderColor(bp.School),
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            CornerRadiusTopLeft = UITheme.CornerRadius,
            CornerRadiusTopRight = UITheme.CornerRadius,
            CornerRadiusBottomLeft = UITheme.CornerRadius,
            CornerRadiusBottomRight = UITheme.CornerRadius,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 12,
            ContentMarginBottom = 12,
        };
        panel.AddThemeStyleboxOverride("panel", style);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 6);
        panel.AddChild(vbox);

        var topName = new Label { Text = bp.Prebuilt?.TopHalf?.Name ?? "" };
        topName.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        topName.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(topName);

        var topRules = new Label
        {
            Text = bp.Prebuilt?.TopHalf?.RulesText ?? "",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        topRules.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        topRules.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(topRules);

        vbox.AddChild(new HSeparator());

        var botName = new Label { Text = bp.Prebuilt?.BottomHalf?.Name ?? "" };
        botName.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        botName.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(botName);

        var botRules = new Label
        {
            Text = bp.Prebuilt?.BottomHalf?.RulesText ?? "",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        botRules.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        botRules.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(botRules);

        return panel;
    }

    // ═════════════════════════════════════════════════════════════════════
    // Actions
    // ═════════════════════════════════════════════════════════════════════

    private void OnCardPicked(CardBlueprint bp)
    {
        if (_chosen)
            return;
        _chosen = true;

        var save = SaveManager.ActiveSave;
        if (save != null)
        {
            var owned = PlayerDeckService.AddCardToCollection(save, bp.Id);
            SortieResume.CardSettled(save);
            SaveManager.Save();
            KeepSettled();
            GD.Print($"[CardReward] Added '{bp.Id}' to collection " +
                     $"(instance: {owned?.InstanceId[..8]}…)");
        }

        // Visual feedback: disable all buttons
        DisableAllButtons();

        // Brief delay so the player sees the selection before scene swap
        GetTree().CreateTimer(0.8f).Timeout += ReturnToOverworld;
    }

    private void OnSkip()
    {
        if (_chosen)
            return;
        _chosen = true;

        SortieResume.CardSettled(SaveManager.ActiveSave);
        SaveManager.SaveIfDirty();
        KeepSettled();
        GD.Print("[CardReward] Player skipped card reward.");
        DisableAllButtons();
        ReturnToOverworld();
    }

    /// <summary>The card is chosen: a load from here goes on to the scene that pays the rest. An expedition
    /// keeps that in its own save (SortieResume.CardSettled).</summary>
    private static void KeepSettled()
    {
        if (SceneMoments.Current?.Kind == SceneMoment.Return)
        {
            SceneMoments.RecordReturn(EncounterRouter.Instance.ReturnScenePath);
        }
    }

    private void DisableAllButtons()
    {
        if (_skipButton != null)
            _skipButton.Disabled = true;
        foreach (Node col in _cardRow.GetChildren())
        {
            foreach (Node child in col.GetChildren())
            {
                if (child is Button btn)
                    btn.Disabled = true;
            }
        }
    }

    private void ReturnToOverworld()
    {
        // Step 9: honor a campus return override so drafting after a
        // campus-launched fight routes home, not to the expedition map.
        string target = EncounterRouter.Instance?.ReturnScenePath
            ?? "res://Scenes/Overworld/ExpeditionScene.tscn";
        SceneTransition.Go(GetTree(), target, "Onward", "Back to the map.");
    }
}
