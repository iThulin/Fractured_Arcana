using Godot;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// ResolutionEncounterBuilder.cs
//
// Purpose:        Step 9 (quest_hooks_compendium §7). Builds the
//                 archmage RESOLUTION audience: a narrative
//                 encounter whose Unite / Coerce / Overthrow
//                 choices are gated by CampaignState.
//                 ResolutionOptions, plus the Overthrow boss
//                 combat definition. Audiences are authored in
//                 Data/Encounters/resolutions.json, one per
//                 archmage, with ArchmageId and ResolutionKind
//                 fields set.
// Layer:          System (Campaign)
// Collaborators:  CampaignState.cs (gating + disposition),
//                 ArchmageRegistry.cs (definitions),
//                 NarrativeEncounterPanel.cs (display + gating),
//                 CampusScreen.cs / ExpeditionManager.cs (hosts)
// ============================================================

/// <summary>Serves the authored resolution audiences and builds their Overthrow boss combats.</summary>
public static class ResolutionEncounterBuilder
{
    /// <summary>Difficulty multiplier base for archmage resolution boss fights,
    /// the campaign's hardest authored combats short of the finale.</summary>
    private const float ResolutionDifficultyMult = 1.8f;

    // ── Authored audiences (Data/Encounters/resolutions.json) ───────────
    // Authored encounters carry ArchmageId + choices with ResolutionKind. Standard encounter
    // JSON schema (camelCase, fields included), same as every other pool.
    private const string AuthoredPath = "res://Data/Encounters/resolutions.json";
    private static Dictionary<string, NarrativeEncounterData> _authored;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        IncludeFields = true,
    };

    private static void EnsureAuthoredLoaded()
    {
        if (_authored != null) return;
        _authored = new Dictionary<string, NarrativeEncounterData>(
            System.StringComparer.OrdinalIgnoreCase);
        if (!FileAccess.FileExists(AuthoredPath)) return;
        try
        {
            using var file = FileAccess.Open(AuthoredPath, FileAccess.ModeFlags.Read);
            if (file == null) return;
            var list = JsonSerializer.Deserialize<List<NarrativeEncounterData>>(
                file.GetAsText(), JsonOptions);
            if (list == null) return;
            foreach (var enc in list)
                if (enc != null && !string.IsNullOrEmpty(enc.ArchmageId))
                    _authored[enc.ArchmageId] = enc;
            GD.Print($"[Resolution] Loaded {_authored.Count} authored audience(s).");
        }
        catch (System.Exception e)
        {
            GD.PrintErr($"[Resolution] Failed to load {AuthoredPath}: {e.Message}");
        }
    }

    /// <summary>Testing hook: drop the authored cache so edited JSON reloads.</summary>
    public static void ClearCache() => _authored = null;

    /// <summary>The audience gate (Step 9 gating ruling, 2026-07-22): an
    /// audience requires (1) the archmage not already resolved, (2) having MET
    /// them, which is the dossier met flag, stamped the first time you cross
    /// their forces (Eternal, survives the unmake), and (3) engagement THIS
    /// cycle, meaning disposition Neutral, which only happens once sentiment has moved off
    /// zero. You cannot resolve a stranger. Returns the blocking reason for
    /// the disabled button label.</summary>
    public static (bool canSeek, string reason) AudienceGate(GuildSaveData save, string archmageId)
    {
        var campaign = save?.Cycle?.Campaign;
        if (campaign == null || string.IsNullOrEmpty(archmageId)) return (false, "-");

        var disp = campaign.GetDisposition(archmageId);
        if (disp != ArchmageDisposition.Unknown && disp != ArchmageDisposition.Neutral)
            return (false, disp.ToString()); // already resolved

        if (!DossierService.IsMet(save, archmageId))
            return (false, "Not yet met");

        if (disp == ArchmageDisposition.Unknown)
            return (false, "No dealings yet");

        return (true, "");
    }

    /// <summary>True when the archmage can still be resolved (not yet
    /// Allied/Coerced/Overthrown/Corrupted). The audience BUTTON uses the
    /// stricter <see cref="AudienceGate"/>; this remains the encounter-level
    /// sanity check.</summary>
    public static bool CanSeekAudience(CampaignState campaign, string archmageId)
    {
        if (campaign == null || string.IsNullOrEmpty(archmageId)) return false;
        var disp = campaign.GetDisposition(archmageId);
        return disp == ArchmageDisposition.Unknown || disp == ArchmageDisposition.Neutral;
    }

    /// <summary>Build the resolution audience encounter for an archmage, or null
    /// when no definition exists or the archmage is already resolved. A missing
    /// authored audience is a data error: it is logged and returns null.</summary>
    public static NarrativeEncounterData BuildAudience(CampaignState campaign, string archmageId)
    {
        if (campaign == null || ArchmageRegistry.Get(archmageId) == null) return null;
        if (!CanSeekAudience(campaign, archmageId)) return null;

        EnsureAuthoredLoaded();
        if (_authored.TryGetValue(archmageId, out var authored))
            return authored;

        GD.PushError($"[Resolution] No authored audience for '{archmageId}' in {AuthoredPath}.");
        return null;
    }

    /// <summary>Build the Overthrow boss combat for an archmage. School-flavored
    /// archetype composition scaled by the archmage's boss health multiplier
    /// (betrayal variant when the player faces their own school) and the
    /// campaign-year escalation. Returns null if no units resolve.</summary>
    public static EncounterDefinition BuildOverthrowCombat(CampaignState campaign,
                                                           string archmageId,
                                                           string playerSchool)
    {
        var def = ArchmageRegistry.Get(archmageId);
        if (def == null) return null;

        string[] arch = (def.School ?? "").ToLowerInvariant() switch
        {
            "adept"        => new[] { "Wizard", "Soldier", "Wizard" },
            "arcanist"     => new[] { "Wizard", "Wizard", "Defender" },
            "druid"        => new[] { "Ranger", "Brute", "Ranger" },
            "elementalist" => new[] { "Wizard", "Brute", "Wizard" },
            "enchanter"    => new[] { "Wizard", "Defender", "Soldier" },
            "necromancer"  => new[] { "Brute", "Wizard", "Brute" },
            "tinker"       => new[] { "Defender", "Wizard", "Defender" },
            _              => new[] { "Wizard", "Brute", "Soldier" },
        };

        bool betrayal = campaign != null && campaign.IsSchoolBetrayal(archmageId, playerSchool);
        float healthMult = betrayal ? def.BetrayalBossHealthMult : def.StandardBossHealthMult;
        float mult = ResolutionDifficultyMult * healthMult *
                     CampaignEscalation.CombatDifficultyMult(SaveManager.ActiveSave?.Cycle);

        var combat = new EncounterDefinition
        {
            Id = $"resolution_boss_{archmageId}",
            DisplayName = def.DisplayName,
            Tier = EncounterTier.Boss,
            RegionId = campaign?.GetRegionForArchmage(archmageId) ?? "",
            TerrainType = "Plains",
            DifficultyMult = mult,
        };
        foreach (var a in arch)
            if (UnitRegistry.TryResolveId(a, out var uid))
                combat.Enemies.Add(new EnemySlot(uid, mult));

        return combat.Enemies.Count > 0 ? combat : null;
    }
}
