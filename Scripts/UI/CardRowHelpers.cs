using Godot;
using System;

public static class CardRowHelpers
{
    public static Label MakePip(string text, Color color)
    {
        var pip = new Label { Text = text };
        pip.CustomMinimumSize = new Vector2(24, 24);
        pip.HorizontalAlignment = HorizontalAlignment.Center;
        pip.VerticalAlignment = VerticalAlignment.Center;
        pip.MouseFilter = Control.MouseFilterEnum.Ignore;
        pip.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize + 1);
        pip.AddThemeColorOverride("font_color", ElementColors.GetTextColor(color));
        var style = new StyleBoxFlat { BgColor = new Color(color.R, color.G, color.B) };
        style.SetCornerRadiusAll(12);
        style.ContentMarginLeft = 4;
        style.ContentMarginRight = 4;
        pip.AddThemeStyleboxOverride("normal", style);
        return pip;
    }

    public static void AddElementTags(HBoxContainer parent, CardHalf half)
    {
        foreach (var tag in half?.Tags ?? Array.Empty<string>())
        {
            var pip = new Label
            {
                Text = ElementColors.GetLabel(tag),
                CustomMinimumSize = new Vector2(0, 14),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.Off,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            pip.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize - 1);
            pip.AddThemeColorOverride("font_color", ElementColors.GetTextColor(ElementColors.Get(tag)));
            var style = new StyleBoxFlat { BgColor = ElementColors.Get(tag) };
            style.SetCornerRadiusAll(3);
            style.ContentMarginLeft = 4;
            style.ContentMarginRight = 4;
            style.ContentMarginTop = 1;
            style.ContentMarginBottom = 1;
            pip.AddThemeStyleboxOverride("normal", style);
            parent.AddChild(pip);
        }
    }

    /// <summary>The frame of a card's row in a list: a thick left edge in the accent.</summary>
    public static StyleBoxFlat RowStyle(Color background, Color accent) => new()
    {
        BgColor = background,
        BorderColor = accent,
        BorderWidthLeft = 3,
        BorderWidthTop = 1,
        BorderWidthBottom = 1,
        BorderWidthRight = 1,
        CornerRadiusTopLeft = UITheme.CornerRadius - 1,
        CornerRadiusTopRight = UITheme.CornerRadius - 1,
        CornerRadiusBottomLeft = UITheme.CornerRadius - 1,
        CornerRadiusBottomRight = UITheme.CornerRadius - 1,
        ContentMarginLeft = 10,
        ContentMarginRight = 8,
        ContentMarginTop = 7,
        ContentMarginBottom = 7,
    };

    /// <summary>The left part of a card's row: its school, then each half's cost, name and
    /// elements, with rules between them and a spacer that pushes what follows to the right.
    /// <paramref name="compact"/> is for the narrow stash column: the school goes unsaid (the
    /// row's edge carries its colour) and the halves split the width evenly.</summary>
    public static HBoxContainer AddCardColumns(PanelContainer row, CardBlueprint bp, string blueprintId,
                                               float schoolWidth, bool compact = false)
    {
        var school = bp?.School ?? CardSchool.Adept;

        var hbox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 6);
        row.AddChild(hbox);

        var schoolLbl = new Label
        {
            Text = school.ToString(),
            Visible = !compact,
            CustomMinimumSize = new Vector2(compact ? 0 : schoolWidth, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
            ClipContents = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        schoolLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        schoolLbl.AddThemeColorOverride("font_color", SchoolColors.GetBorderColor(school));
        hbox.AddChild(schoolLbl);
        AddRule(hbox).Visible = !compact;   // no school label to divide from in a stash row

        var top = bp?.Prebuilt?.TopHalf;
        var bottom = bp?.Prebuilt?.BottomHalf;
        AddHalf(hbox, bp, top, top?.Name ?? blueprintId, 150, compact);
        if (!string.IsNullOrEmpty(bottom?.Name))
        {
            AddRule(hbox);
            AddHalf(hbox, bp, bottom, bottom.Name, 110, compact);
        }
        AddRule(hbox);

        hbox.AddChild(new Control
        {
            // In a stash row the halves take all the free width, and the spacer would claim
            // a third of it.
            SizeFlagsHorizontal = compact ? Control.SizeFlags.Fill : Control.SizeFlags.ExpandFill,
            Visible = !compact,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return hbox;
    }

    private static void AddHalf(HBoxContainer hbox, CardBlueprint bp, CardHalf half, string name,
                                float nameWidth, bool compact)
    {
        var sizing = compact ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin;
        var block = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(compact ? 0 : 340, 0),
            SizeFlagsHorizontal = sizing,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        block.AddThemeConstantOverride("separation", 4);
        hbox.AddChild(block);

        block.AddChild(MakePip((half?.ManaCost ?? 0).ToString(),
                               SchoolColors.GetDarkColor(bp?.School ?? CardSchool.Adept)));
        var label = new Label
        {
            Text = name,
            SizeFlagsHorizontal = sizing,
            CustomMinimumSize = new Vector2(compact ? 60 : nameWidth, 0),
            ClipContents = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.Off,
        };
        label.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        label.AddThemeColorOverride("font_color", UITheme.RarityColor((bp?.Rarity ?? CardRarity.Common).ToString()));
        block.AddChild(label);
        AddElementTags(block, half);
    }

    /// <summary>A thin upright rule between two parts of a row.</summary>
    private static ColorRect AddRule(HBoxContainer hbox)
    {
        var rule = new ColorRect
        {
            Color = new Color(0, 0, 0, 0.20f),
            CustomMinimumSize = new Vector2(1, 0),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        hbox.AddChild(rule);
        return rule;
    }
}
