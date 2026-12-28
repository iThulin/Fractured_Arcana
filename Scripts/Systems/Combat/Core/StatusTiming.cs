using System;
using System.Collections.Generic;

// ============================================================
// StatusTiming.cs
//
// Purpose:        When a status loses a turn. Ruling of 2026-12-27: "for 1
//                 turn" lasts through the target's next turn. Harmful
//                 statuses therefore count down when their bearer's turn
//                 ENDS, and one gained during that same turn waits for the
//                 next. Every other status counts down when its bearer's
//                 turn starts, so a one-turn protection cast on your own
//                 turn covers the enemy turn that follows.
//                 Only about timing: what cleansing removes and
//                 stealing takes is StatusCatalog.IsHarmful / IsHelpful.
// Layer:          Systems / Combat / Core
// Collaborators:  Unit.cs (ApplyStatus, TickStatuses, TickHarmfulStatuses),
//                 CombatManager.cs (sets Unit.TurnUnderway, ends each side's turn)
// ============================================================

public static class StatusTiming
{
    private static readonly HashSet<string> Harmful = new(StringComparer.OrdinalIgnoreCase)
    {
        "frozen", "stunned", "bound", "rooted", "slowed", "temporal_drag",
        "blinded", "weakened", "named", "suppressed", "taunted", "mana_taxed",
        "silenced", "cursed", "hexed", "geas", "vulnerable",
        "burn", "bleed", "poisoned", "ball_lightning",
        "marked", "arcane_mark", "haunted", "owed", "tethered", "hunted",
    };

    public static bool IsHarmful(string status) => status != null && Harmful.Contains(status);
}
