using Godot;

// ============================================================
// ModalPanel.cs
//
// Purpose:        The frame of a full-screen choice: a dimmed sheet
//                 that takes every click, a bordered panel in the
//                 middle of the screen, and a padded column to fill.
//                 The caller owns the layer, the content and closing.
// Layer:          UI
// Collaborators:  StrategicView (help, depot, Conjunction, outcome),
//                 CombatSummaryPanel, NarrativeEncounterPanel,
//                 ScoutReportPanel, UITheme (colours, panel style).
//                 Small engine dialogs go through DialogFit instead.
// ============================================================
public static class ModalPanel
{
    /// <summary>Builds the frame under <paramref name="host"/> and returns its column. A
    /// height of 0 lets the content decide.</summary>
    public static VBoxContainer Open(Node host, Color dim, StyleBox style, Vector2 size,
        int padX, int padY, int separation)
    {
        var backdrop = new ColorRect { Color = dim, MouseFilter = Control.MouseFilterEnum.Stop };
        backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        host.AddChild(backdrop);

        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f,
            AnchorTop = 0.5f,
            AnchorRight = 0.5f,
            AnchorBottom = 0.5f,
            GrowHorizontal = Control.GrowDirection.Both,
            GrowVertical = Control.GrowDirection.Both,
            OffsetLeft = -size.X / 2f,
            OffsetRight = size.X / 2f,
            OffsetTop = -size.Y / 2f,
            OffsetBottom = size.Y / 2f,
        };
        panel.AddThemeStyleboxOverride("panel", style);
        host.AddChild(panel);

        var (margin, column) = PaddedColumn(padX, padY, separation);
        panel.AddChild(margin);
        return column;
    }

    /// <summary>The frame of a story panel on an expedition: <paramref name="root"/> covers the
    /// screen and takes every click, and the panel keeps its size however long the text is.
    /// With <paramref name="clip"/> nothing is drawn past its edge, so long text needs a scroll.</summary>
    public static VBoxContainer OpenStory(Control root, Vector2 size, Color border, int borderWidth, int separation,
        bool clip = false)
    {
        root.AnchorRight = 1f;
        root.AnchorBottom = 1f;
        root.MouseFilter = Control.MouseFilterEnum.Stop;

        var backdrop = new Panel { AnchorRight = 1f, AnchorBottom = 1f };
        backdrop.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = UITheme.NarrativeBackdrop });
        root.AddChild(backdrop);

        var panel = new Panel
        {
            AnchorLeft = 0.5f,
            AnchorTop = 0.5f,
            AnchorRight = 0.5f,
            AnchorBottom = 0.5f,
            GrowHorizontal = Control.GrowDirection.Both,
            GrowVertical = Control.GrowDirection.Both,
            OffsetLeft = -size.X / 2f,
            OffsetTop = -size.Y / 2f,
            OffsetRight = size.X / 2f,
            OffsetBottom = size.Y / 2f,
            ClipContents = clip,
        };
        var style = new StyleBoxFlat { BgColor = UITheme.NarrativePanelBg, BorderColor = border };
        style.SetBorderWidthAll(borderWidth);
        style.SetCornerRadiusAll(UITheme.NarrativePanelCorner);
        panel.AddThemeStyleboxOverride("panel", style);
        root.AddChild(panel);

        var column = new VBoxContainer
        {
            AnchorRight = 1f,
            AnchorBottom = 1f,
            OffsetLeft = 24,
            OffsetTop = 24,
            OffsetRight = -24,
            OffsetBottom = -24,
        };
        column.AddThemeConstantOverride("separation", separation);
        panel.AddChild(column);
        return column;
    }

    /// <summary>A column inside even padding, for any panel. Add the margin, fill the column.</summary>
    public static (MarginContainer margin, VBoxContainer column) PaddedColumn(int padX, int padY, int separation)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", padX);
        margin.AddThemeConstantOverride("margin_right", padX);
        margin.AddThemeConstantOverride("margin_top", padY);
        margin.AddThemeConstantOverride("margin_bottom", padY);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        margin.AddChild(column);
        return (margin, column);
    }
}
