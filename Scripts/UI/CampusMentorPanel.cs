using Godot;
using System.Collections.Generic;

// ============================================================
// CampusMentorPanel.cs
//
// Purpose:        Step 9 (quest_hooks_compendium §7). The campus
//                 mentor's counsel on the seven archmagi: who they
//                 are (personality trait + roleplay note), what the
//                 dossiers have revealed of their weaknesses (gated
//                 by DossierService hint flags), and which
//                 resolution approach is currently within reach
//                 (read live from CampaignState.ResolutionOptions).
//                 Referenced-by-design from CampaignState's mentor
//                 fields (MentorVisitCount / MentorHintsDelivered).
// Layer:          UI
// Collaborators:  ArchmageRegistry.cs (hint content),
//                 DossierService.cs (hint gating),
//                 CampaignState.cs (approach gating + mentor state),
//                 CampusScreen.cs (host, Council tab)
// ============================================================

/// <summary>The mentor's standing counsel on each placed archmage. Rebuilt on each Council tab open via <see cref="Build"/>.</summary>
public partial class CampusMentorPanel : VBoxContainer
{
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
    }

    /// <summary>Clear and rebuild the counsel from current save state. Also
    /// advances CampaignState.MentorVisitCount (the note shown per archmage
    /// rotates with repeat visits) and records delivered hint ids.</summary>
    public void Build(GuildSaveData save)
    {
        foreach (var child in GetChildren())
            child.QueueFree();

        var campaign = save?.Cycle?.Campaign;
        if (campaign == null)
        {
            AddChild(MakeDim("The mentor has nothing to say. No campaign is in progress."));
            return;
        }

        var header = new Label
        {
            Text = "MENTOR'S COUNSEL",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        header.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        header.AddThemeColorOverride("font_color", UITheme.POINarrative);
        AddChild(header);

        AddChild(MakeDim("\"Seven seats, seven tempers. Listen before you knock.\""));

        int visit = campaign.MentorVisitCount;

        foreach (var pair in campaign.RegionArchmageMap)
        {
            string id = pair.Value;
            if (string.IsNullOrEmpty(id)) continue;
            var def = ArchmageRegistry.Get(id);
            if (def == null || def.IsVillainFaction) continue;

            var card = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            card.AddThemeConstantOverride("separation", 2);

            // Name, faction-colored, plus the single-word trait.
            var name = new Label { Text = $"{def.DisplayName}: {def.PersonalityTrait}" };
            name.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
            name.AddThemeColorOverride("font_color", new Color(def.FactionColorHex));
            card.AddChild(name);

            // One personality note, rotating with repeat visits.
            if (def.PersonalityNotes != null && def.PersonalityNotes.Count > 0)
            {
                string note = def.PersonalityNotes[visit % def.PersonalityNotes.Count];
                card.AddChild(MakeBody(note));
            }

            // Weakness hints: only what the dossiers have earned.
            int revealed = DossierService.HintsRevealed(save, id);
            if (def.WeaknessHints != null && def.WeaknessHints.Count > 0)
            {
                int shown = System.Math.Min(revealed, def.WeaknessHints.Count);
                for (int i = 0; i < shown; i++)
                {
                    card.AddChild(MakeBody($"• {def.WeaknessHints[i]}"));
                    string hintId = $"{id}_weakness_{i}";
                    if (!campaign.MentorHintsDelivered.Contains(hintId))
                        campaign.MentorHintsDelivered.Add(hintId);
                }
                if (shown < def.WeaknessHints.Count)
                    card.AddChild(MakeDim($"❖ {def.WeaknessHints.Count - shown} more weakness(es) in the dossier you have not found yet."));
            }

            // Approach counsel: a live read of what resolution is in reach.
            var disp = campaign.GetDisposition(id);
            string approach = disp switch
            {
                ArchmageDisposition.Allied     => "Allied. They fight on your side for the rest of this timeline.",
                ArchmageDisposition.Coerced    => "Coerced. They must help you this timeline, but they resent you for it.",
                ArchmageDisposition.Overthrown => "Overthrown. Their seat is empty and you hold their shard.",
                ArchmageDisposition.Corrupted  => "Lost to the Astrologer. You can no longer ally with, coerce or overthrow them this timeline.",
                _ => ApproachLine(campaign, id, save),
            };
            var approachLbl = MakeBody(approach);
            approachLbl.AddThemeColorOverride("font_color", UITheme.POINarrative);
            card.AddChild(approachLbl);

            AddChild(card);
            AddChild(new HSeparator());
        }

        campaign.MentorVisitCount = visit + 1;
        SaveManager.MarkDirty();
    }

    private static string ApproachLine(CampaignState campaign, string id, GuildSaveData save)
    {
        var (canUnite, canCoerce, _) = campaign.ResolutionOptions(id, save != null ? save.HasFlag : null);
        int sentiment = campaign.GetSentiment(id);
        string standing = $"Standing {sentiment}.";
        if (canUnite)
            return $"{standing} You can ally with them now. Seek an audience before corruption rises in their realm.";
        if (canCoerce)
            return $"{standing} You can coerce them now. To ally instead, raise standing to 40.";
        if (sentiment < -20)
            return $"{standing} You can only overthrow them. Raise standing to -20 to coerce or 40 to ally.";
        // In the coerce window but missing the dossier, or corruption-blocked.
        return sentiment < 40 && DossierService.HintsRevealed(save, id) < 2
            ? $"{standing} To coerce them, find 2 weaknesses for their dossier. To ally, raise standing to 40."
            : $"{standing} Corruption in their realm is too high to ally with or coerce them. Lower it, or overthrow them.";
    }

    private Label MakeBody(string text)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", UITheme.CampusBuildSmallFontSize);
        l.AddThemeColorOverride("font_color", UITheme.TextSecondary);
        return l;
    }

    private Label MakeDim(string text)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", UITheme.CampusBuildSmallFontSize);
        l.AddThemeColorOverride("font_color", UITheme.NegotiationHiddenTerm);
        return l;
    }
}
