// ============================================================
// CardTierNames.cs
//
// Purpose:        The one set of names for a card half's upgrade
//                 stage, and the badge a whole card shows.
// Layer:          UI
// Collaborators:  DeckEditorUi.cs, CardLibraryUi.cs,
//                 CardUpgradeScreen.cs, OwnedCard (GuildSaveData.cs)
// See:            docs/voice_and_terms_v1.md
// ============================================================

/// <summary>Names for upgrade stages 0 to 4. "Mastered" is not one of them: mastery is the
/// count of casts, which is a different thing on the same screens.</summary>
public static class CardTierNames
{
    /// <summary>The name of one half's stage.</summary>
    public static string ForStage(int stage) => stage switch
    {
        0 => "Base",
        1 => "Inscribed",
        2 => "Refined",
        3 => "Attuned",
        4 => "Transcendent",
        _ => $"Stage {stage}"
    };

    /// <summary>The badge for an owned card: the name of its higher half's stage.</summary>
    public static string ForCard(OwnedCard owned)
        => ForStage(System.Math.Max(owned?.TopTier ?? 0, owned?.BotTier ?? 0));
}
