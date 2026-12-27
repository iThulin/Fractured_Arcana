using Godot;

// ============================================================
// ElementColors.cs
//
// Purpose:        The one colour of each element, by card tag or by
//                 the element on a tile, and the elements' labels.
//                 The values are the board's own (UITheme.ElementTint*).
// Layer:          Style
// Collaborators:  CardUi.cs, SchoolAttunementUI.cs, TooltipManager.cs,
//                 ReactionChart.cs, ImbuementOverlay.cs, VfxLibrary.cs
// See:            README §5.2 (Card Half Fields, tags) for the
//                 set of element tag strings cards may emit
// ============================================================

/// <summary>
/// Static lookup table mapping element tag strings (as written in card JSON's `tags` field)
/// to the colour shown on element pips and the short label used in compact UI. Unknown tags
/// fall back to a neutral grey colour and a "?" label rather than throwing.
/// </summary>
public static class ElementColors
{
    /// <summary>Returns the pip colour for a given element tag. Tag matching is case-insensitive; unknown tags return a neutral grey.</summary>
    public static Color Get(string tag) => (tag ?? "").ToLower() switch
    {
        "fire"     => UITheme.ElementTintFire,
        "ice"      => UITheme.ElementTintFrost,
        "storm"    => UITheme.ElementTintLightning,
        "earth"    => UITheme.ElementTintEarth,
        "arcane"   => UITheme.ElementTintArcane,
        "necrotic" => new Color("#8B6FBE"),
        "spirit"   => new Color("#8EC8F0"),
        "temporal" => new Color("#1ABC9C"),
        "enchant"  => new Color("#E91E8C"),
        "construct"=> new Color("#F39C12"),
        "growth"   => new Color("#2E8B57"),
        "glyph"    => new Color("#C0A860"),
        _          => new Color("#888888"),
    };

    /// <summary>The colour of the element a tile carries. The board, the tile tooltip and the
    /// element's card tag all show the same one. None returns neutral grey.</summary>
    public static Color Get(TileElementType element) => element switch
    {
        TileElementType.Fire      => UITheme.ElementTintFire,
        TileElementType.Frost     => UITheme.ElementTintFrost,
        TileElementType.Lightning => UITheme.ElementTintLightning,
        TileElementType.Earth     => UITheme.ElementTintEarth,
        TileElementType.Water     => UITheme.ElementTintWater,
        TileElementType.Air       => UITheme.ElementTintAir,
        TileElementType.Arcane    => UITheme.ElementTintArcane,
        TileElementType.Shadow    => UITheme.ElementTintShadow,
        _                         => UITheme.Neutral,
    };

    /// <summary>Tint for an element reaction's tile marker, preview marker and tooltip
    /// row (class_identity_elementalist_v1 §2). None returns neutral grey.</summary>
    public static Color Reaction(ElementReaction reaction) => reaction switch
    {
        ElementReaction.Steam     => new Color("#D8DEE6"),
        ElementReaction.Fulgurite => new Color("#B9C26A"),
        ElementReaction.Magma     => new Color("#F06A2A"),
        ElementReaction.Wildfire  => new Color("#FFB040"),
        ElementReaction.Brittle   => new Color("#8FD0F0"),
        ElementReaction.Glacier   => new Color("#5FA8E8"),
        _                         => new Color("#888888"),
    };

    /// <summary>Returns the single-character label for an element tag. Unknown tags return "?".</summary>
    public static string GetLabel(string tag) => (tag ?? "").ToLower() switch
    {
        "fire"     => "Fire",
        "ice"      => "Ice",
        "storm"    => "Storm",
        "earth"    => "Earth",
        "arcane"   => "Arcane",
        "necrotic" => "Necrotic",
        "spirit"   => "Spirit",
        "temporal" => "Temporal",
        "enchant"  => "Enchant",
        "construct"=> "Construct",
        "growth"   => "Growth",
        "glyph"    => "Glyph",
        _ => tag,
    };

    /// <summary>
    /// Returns black or white text color depending on which reads
    /// better against the given background color.
    /// Uses the standard relative luminance formula.
    /// </summary>
    public static Color GetTextColor(Color bg)
    {
        // Perceived luminance, standard coefficients
        float luminance = 0.299f * bg.R + 0.587f * bg.G + 0.114f * bg.B;
        return luminance > 0.5f ? new Color("#1A1A1A") : Colors.White;
    }
}
