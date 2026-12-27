using System.Collections.Generic;

// ============================================================
// UIContent.cs  (V2)
//
// Purpose:        Plain-language strings for the combat UI, keyed
//                 by BehaviorKey / tag / AbilityKey (combat_ui_v2
//                 §7b: content, not code, so authoring a unit means
//                 authoring its strings). Also the ability-icon
//                 glyph table (§6) from the proven Label3D/font
//                 glyph range.
// Layer:          UI (static content)
// Collaborators:  CombatUI.cs (roster rows + inspect blocks),
//                 UnitDefinition.cs (keys these describe).
// See:            combat_ui_v2 §6–7b
// ============================================================

/// <summary>Static lookup tables turning data keys into player-facing language.
/// Unknown keys return honest fallbacks rather than empty strings, because a missing
/// entry should read as a TODO in playtests, not vanish.</summary>
public static class UIContent
{
    // ── Modifier keys, named as on the player's keyboard ────────────────────
    /// <summary>"Alt", or "Option" on a Mac.</summary>
    public static string AltKey => Godot.OS.GetKeycodeString(Godot.Key.Alt);

    /// <summary>"Ctrl", or "Command" on a Mac, where Ctrl+click is a right click.</summary>
    public static string CtrlKey => Godot.OS.GetKeycodeString((Godot.Key)Godot.KeyModifierMask.MaskCmdOrCtrl);

    // ── Behavior lines (keyed by BehaviorKey): "rules and reach" language ──
    private static readonly Dictionary<string, string> BehaviorLines = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "melee_advance",           "Advances on the nearest unit and strikes." },
        { "melee_target_highest_hp", "Marks your healthiest unit and grinds toward it." },
        { "hold_until_near",         "Holds position and guards; strikes whatever comes adjacent." },
        { "hold_post",               "Holds its post and strikes anything within 3 tiles of it. Once hurt, it leaves the post and comes for you." },
        { "light_signal",            "Runs to the Signal Fire and lights it, which calls 2 more enemies 2 rounds later. Does not attack until the fire is lit, put out or broken." },
        { "man_winch",               "Mans the Gate Winch. On its turn it closes the gate if one of your units is within 4 tiles of the gate. A unit in the gateway takes 6 damage and is thrown out. After that it holds its post." },
        { "ranged_kite",             "Keeps its distance and shoots; retreats when pressed." },
        { "ranged_charge",           "Channels one turn, then releases a heavy blast; the target tile is locked when the channel begins." },
        { "melee_hunt_wounded",      "Hunts whichever of your units is closest to death, ignoring distance." },
        { "hunt_ward",               "Goes for the objective you are protecting and ignores taunts. With no objective standing, it advances on the nearest unit and strikes." },
        { "shove",                   "Pushes one of your units up to 3 tiles along the marked path. The push deals no damage; what the unit lands on can. Step off the marked tile to avoid it." },
        { "lane_charge",             "Lines up, then charges in a straight line and strikes the first unit in it. It cannot charge again the turn after. Step out of the line to avoid it." },
        { "warp_channeler",          "Channels, then teleports past walls to a tile beside its target. Any damage while it channels stops it." },
        { "inert",                   "Does not move or attack." },
        { "",                        "Does not move or attack." },
    };

    // ── Tag clauses (appended to the behavior line) ─────────────────────────
    private static readonly Dictionary<string, string> TagClauses = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "pack",     "+1 damage beside a packmate" },
        { "bulwark",  "plants itself in front of wounded allies" },
        { "charge",   "sprints its full speed and hits harder on arrival" },
        { "scout",    "circles for the flank; breaks off when crowded" },
        { "immobile", "never moves" },
        { "skirmisher", "shoots first, then backs away to cover" },
        { "pinner",   "stops beside your casters, so leaving gives it a free strike" },
        { "reckless", "does not avoid fire, traps or other dangerous ground" },
        { "cautious", "goes out of its way to avoid dangerous ground" },
        { "indirect", "its blast goes over walls and does not need to see its target" },
        { "unerring", "its shot hits its target wherever the target moves" },
        { "structure", "part of the building, not a fighter" },
    };

    // ── Ability icons (keyed by AbilityKey): proven glyph range only ────────
    // Every glyph below already renders somewhere in this UI. Do NOT add one that
    // does not: an unproven codepoint ships as a tofu box on the roster row, and a
    // roster row is exactly where the player looks to find out what they are fighting.
    private static readonly Dictionary<string, string> AbilityIcons = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "requiem",        "✦" },
        { "deathburst",     "✸" },
        // U3c: defensive shape
        { "chitin",         "◈" },
        { "veil",           "○" },
        { "retaliate",      "✕" },
        { "regrowth",       "❖" },
        { "mode_shift",     "◆" },
        // U3d: composition
        { "bodyguard",      "▲" },
        { "ritual",         "✧" },
        { "summon_cadence", "●" },
        { "field_repair",   "⚙" },
        // U3e: resource denial
        { "tithe_aura",     "☽" },
        { "redact",         "☰" },
        { "school_grudge",  "⚡" },
        { "action_tax",     "⚠" },
        { "binding_geas",   "⛓" },
        { "overdraw_ward",  "★" },
        { "hand_cap",       "✕" },
    };

    // ── Ability lines (keyed by AbilityKey). §5d: a key without its string is
    // not done. These are the FALLBACK: a unit JSON's own intelDescription wins,
    // because a Censor and a Tithe Warden should not read identically just because
    // they share a key. What this table guarantees is that no authored key can ever
    // render as blank on the inspect panel.
    private static readonly Dictionary<string, string> AbilityLines = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "requiem",        "Grows stronger each time one of its allies dies." },
        { "deathburst",     "Something else arrives when it dies." },
        { "chitin",         "Reduces every incoming hit. Chip damage does nothing; burst still lands." },
        { "veil",           "Cannot be harmed from more than a tile away. Close with it or leave it." },
        { "retaliate",      "Answers every adjacent strike with damage of its own." },
        { "regrowth",       "Closes its wounds entirely unless it is hurt badly enough in a single round." },
        { "mode_shift",     "Becomes something else once it has taken enough punishment." },
        { "bodyguard",      "Steps in front of nearby allies, so damage aimed at them lands on it instead." },
        { "ritual",         "Makes every one of its allies hit harder, again each round, up to a ceiling." },
        { "summon_cadence", "Brings reinforcements on a fixed clock. The count is public; race it." },
        { "field_repair",   "Armours whichever of its allies is worst hurt." },
        { "tithe_aura",     "Your spells cost more mana while it lives." },
        { "redact",         "Its attacks burn cards out of the hand of whoever it hits. Those cards are gone for the rest of the fight." },
        { "hand_cap",       "Your units hold fewer cards while it lives. The overflow is discarded at the end of your turn." },
        { "school_grudge",  "Grows permanently stronger every time you cast from one particular school." },
        { "action_tax",     "Your units begin their turn short of action points while standing near it." },
        { "binding_geas",   "Every step your units take costs them health." },
        { "overdraw_ward",  "Acts twice next round if you played too many cards this one." },
    };

    /// <summary>§5d: the plain-language line for an ability. The unit's authored
    /// intelDescription wins; this table is the floor. An unknown key says it has no
    /// description rather than returning an empty string, and the log names the key.</summary>
    public static string DescribeAbility(string abilityKey, string authoredLine = null)
    {
        if (!string.IsNullOrWhiteSpace(authoredLine))
            return authoredLine;
        return AbilityLines.TryGetValue(abilityKey ?? "", out var line)
            ? line : MissingLine("ability", abilityKey);
    }

    /// <summary>An unwritten line. The player reads plain words; the key goes to the log, where
    /// whoever can write it will see it.</summary>
    private static string MissingLine(string kind, string key)
    {
        Godot.GD.PushWarning($"[UIContent] No description for {kind} '{key}'.");
        return "No description yet.";
    }

    /// <summary>Behavior line + tag clauses in one sentence, e.g.
    /// "Advances on the nearest unit and strikes. Pack: +1 damage beside a packmate."</summary>
    public static string DescribeBehavior(string behaviorKey, IReadOnlyList<string> tags)
    {
        string line = BehaviorLines.TryGetValue(behaviorKey ?? "", out var b)
            ? b : MissingLine("behavior", behaviorKey);

        if (tags != null)
        {
            foreach (var tag in tags)
            {
                string clause = TagClauses.TryGetValue(tag, out var c)
                    ? c : null;
                if (clause == null)
                {
                    MissingLine("tag", tag);
                    continue;
                }
                line += $" {Capitalize(tag)}: {clause}.";
            }
        }
        return line;
    }

    public static string AbilityIcon(string abilityKey)
        => AbilityIcons.TryGetValue(abilityKey ?? "", out var icon) ? icon : "●";

    // ── Behavior-tag chips (v2.2: pack/charge/bulwark telegraph) ────────────
    // Letter chips from the proven ASCII range. The roster row telegraphs a
    // unit's tag mechanics at a glance; the tooltip carries the authored clause.
    private static readonly Dictionary<string, string> TagChipLetters = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "pack",     "P" },
        { "charge",   "C" },
        { "bulwark",  "B" },
        { "scout",    "S" },
        { "immobile", "▪" },
    };

    /// <summary>Chip letter for a behavior tag, or null when the tag has no
    /// authored chip (inert tags like flock/flying stay off the roster row,
    /// because a chip is a promise the mechanic is wired).</summary>
    public static string TagChipLetter(string tag)
        => TagChipLetters.TryGetValue(tag ?? "", out var letter) ? letter : null;

    /// <summary>Chip tooltip: "Pack: +1 damage beside a packmate."</summary>
    public static string TagChipTooltip(string tag)
        => TagClauses.TryGetValue(tag ?? "", out var c)
            ? $"{Capitalize(tag)}: {c}."
            : Capitalize(tag ?? "");

    /// <summary>Role marker glyph (§6): Line = dot, Elite = chevron, Boss = crest.</summary>
    public static string RoleMarker(string role) => role?.ToLowerInvariant() switch
    {
        "elite" => "»",
        "boss"  => "◆",
        _       => "·",
    };

    public static string RoleDisplay(string role) => role?.ToLowerInvariant() switch
    {
        "elite"  => "Elite",
        "boss"   => "Boss",
        "summon" => "Summon",
        _        => "Line",
    };

    private static string Capitalize(string s)
        => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    /// <summary>V3 (§9): THE ability log grammar is [Source] AbilityName: effect (state).
    /// Every ability handler routes through this so eight rosters don't invent
    /// eight formats. Movement/attack lines keep their terse forms.</summary>
    public static string FormatLogLine(string source, string ability, string effect, string state = null)
        => string.IsNullOrEmpty(state)
            ? $"[{source}] {ability}: {effect}"
            : $"[{source}] {ability}: {effect} ({state})";

    // ── Reaction line grammar (§9, v2.2 completion) ─────────────────────────
    // Dodge = the listed victim vacated the tile before resolution; Redirect =
    // a Reaction replaced the victim. Both route through FormatLogLine so
    // reactions read in the same grammar as abilities and item procs.

    /// <summary>"[Wolf 2] Dodge: vacated the tile, so Boar's charge whiffs".</summary>
    public static string ReactionDodgeLine(string dodgerName, string attackerName, string strikeNoun)
        => FormatLogLine(dodgerName, "Dodge", $"vacated the tile, so {attackerName}'s {strikeNoun} whiffs");

    /// <summary>"[Bear] Redirect: intercepts Ranger 1's shot (7 damage)".</summary>
    public static string ReactionRedirectLine(string newVictimName, string attackerName, string strikeNoun, int damage)
        => FormatLogLine(newVictimName, "Redirect", $"intercepts {attackerName}'s {strikeNoun}", $"{damage} damage");
}
