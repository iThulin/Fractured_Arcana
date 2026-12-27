using Godot;

// ============================================================
// ButtonReason.cs
//
// Purpose:        A disabled button with its reason in visible
//                 text under it, so the reason is not only in a
//                 tooltip.
// Layer:          UI
// Collaborators:  Campus panels, ForcesScreen.cs, CardLibraryUi.cs,
//                 TimelineEndScreen.cs
// See:            docs/voice_and_terms_v1.md
// ============================================================

/// <summary>Pairs a button with the visible reason it is disabled.</summary>
public static class ButtonReason
{
    /// <summary>Narrowest column a reason is wrapped in, so it never breaks to one word a line.</summary>
    private const float MinReasonWidth = 170f;

    /// <summary>The button itself when <paramref name="why"/> is empty. Otherwise the button is
    /// disabled and returned in a column with the reason under it. Add the result to the layout
    /// in place of the button.</summary>
    public static Control Wrap(Button btn, string why)
    {
        if (string.IsNullOrEmpty(why))
        {
            return btn;
        }
        btn.Disabled = true;
        btn.TooltipText = why;
        var column = new VBoxContainer
        {
            SizeFlagsHorizontal = btn.SizeFlagsHorizontal,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(Mathf.Max(btn.CustomMinimumSize.X, MinReasonWidth), 0),
        };
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(btn);
        column.AddChild(ReasonLabel(why));
        return column;
    }

    /// <summary>What the guild is short of for a price, in words, or null when it can pay.</summary>
    public static string Shortfall(GuildSaveData save, int gold = 0, int splinters = 0)
    {
        var missing = new System.Collections.Generic.List<string>();
        if ((save?.Gold ?? 0) < gold)
        {
            missing.Add($"{gold} gold (you have {save?.Gold ?? 0})");
        }
        if ((save?.ArcaneSplinters ?? 0) < splinters)
        {
            missing.Add($"{splinters} splinters (you have {save?.ArcaneSplinters ?? 0})");
        }
        return missing.Count == 0 ? null : $"Needs {string.Join(" and ", missing)}.";
    }

    /// <summary>The reason line on its own, for a button whose reason changes while it is up.</summary>
    public static Label ReasonLabel(string why)
    {
        var label = new Label
        {
            Text = why ?? "",
            Visible = !string.IsNullOrEmpty(why),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(MinReasonWidth, 0),
        };
        label.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        label.AddThemeColorOverride("font_color", UITheme.Warning);
        return label;
    }
}
