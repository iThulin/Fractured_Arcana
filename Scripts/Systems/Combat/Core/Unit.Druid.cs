using Godot;
using System;

// ============================================================
// Unit.Druid.cs  (partial of Unit)
//
// Purpose:        What the Druid's cards leave on a unit: the hunted
//                 mark, Woad, the battle-fury's own strike, a beast's
//                 free strike and free move, and the Alpha.
// Layer:          Systems / Combat / Core
// Collaborators:  DruidPackEffects.cs, DruidWarbandEffects.cs (set
//                 these), CombatManager.Druid.cs and
//                 ResolveMartialAttack (read them), GrowthManager.cs
//                 (living ground)
// See:            docs/class_identity_druid_v1.md §2c to §2e, §7
// ============================================================

public partial class Unit
{
    public const int WoadDamage = 2;
    public const int WoadDamageOnOldGrowth = 3;

    /// <summary>Bestiary key of a summoned beast, lower case ("wolf", "boar"). Empty for everyone else.</summary>
    public string WildlifeKind = "";

    /// <summary>While "hunted": what wildlife adds to its strikes on this unit, and what the beast
    /// that kills it heals.</summary>
    public int HuntedBonus;
    public int HuntedHeal;

    /// <summary>Above 0 on the Alpha: other wildlife of its side this close shares its traits.</summary>
    public int AlphaRadius;

    /// <summary>Strikes and moves this unit may still make this turn without paying AP (Pack Tactics).
    /// The move covers up to <see cref="FreeMoveTiles"/> tiles. Both end with the turn.</summary>
    public int FreeStrikes;
    public int FreeMoveTiles;

    /// <summary>While "riastrad": the damage of the strike it gives a unit that has no weapon, and
    /// the turns it roots an enemy struck on living ground.</summary>
    public int FuryStrike;
    public int FuryRoot;

    /// <summary>Traits a unit has from another: the Alpha's pack. Set by CombatManager.Druid.cs
    /// while a fight runs.</summary>
    public static Func<Unit, string, bool> BorrowedTag;

    public bool IsWildlife => HasStatus("wildlife");

    /// <summary>What Woad adds to this unit's damage where it stands: 0 unless it is painted and on
    /// living ground of its own side.</summary>
    public int WoadBonus => !HasStatus("woad") || !GrowthManager.IsOwnLiving(CurrentTile, this) ? 0
        : CurrentTile.GrowthStage >= GrowthManager.StageOldGrowth ? WoadDamageOnOldGrowth : WoadDamage;

    /// <summary>What a beast adds against a hunted unit.</summary>
    public int HuntBonusAgainst(Unit prey)
        => prey != null && IsWildlife && prey.HasStatus("hunted") ? prey.HuntedBonus : 0;

    /// <summary>Blue over the body for as long as the unit is painted.</summary>
    private void RefreshWoadLook()
    {
        var mesh = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (mesh == null)
            return;
        bool painted = Stats.StatusEffects.TryGetValue("woad", out int turns) && turns > 0;
        if (painted == (mesh.MaterialOverlay != null))
            return;
        mesh.MaterialOverlay = painted
            ? new StandardMaterial3D
            {
                AlbedoColor = UITheme.WoadPaint,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            }
            : null;
    }
}
