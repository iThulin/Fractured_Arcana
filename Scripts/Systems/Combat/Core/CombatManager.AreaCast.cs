// ============================================================
// CombatManager.AreaCast.cs
//
// Purpose:        Fills the target set of a card whose MAIN targeting is a
//                 shape (burst, ring, cone, line) or "every enemy". The
//                 selectors do the work; this decides what they are aimed at.
//                 One place for hand casts, item casts, remote casts, recited
//                 pages and the damage preview.
// Layer:          Combat
// Collaborators:  TargetSelectors.cs, CombatManager.cs (AttemptCast,
//                 ComputePreviewDamage), CombatManager.Items.cs,
//                 CombatManager.RemoteCast.cs, CombatManager.Leaf.cs
// ============================================================

using Godot;

public partial class CombatManager
{
    /// <summary>True for targeting that names an area instead of one unit or tile.</summary>
    private static bool IsShapeTargeting(ITargetSelector t)
        => t is SelectAreaTarget or SelectGlobalTarget or SelectConeTarget or SelectLineTarget or SelectRingTarget;

    /// <summary>
    /// The units (and tiles, when the shape takes them) <paramref name="shape"/> covers when
    /// <paramref name="caster"/> casts it. A burst is centred on the caster unless the card
    /// aims it (<see cref="SelectAreaTarget.AimRange"/>); a cone or line runs toward
    /// <paramref name="aim"/>. Returns false, with the reason, when the shape covers nobody.
    /// </summary>
    private bool BuildShapeTargets(Unit caster, ITargetSelector shape, Vector2I aim, out TargetSet targets, out string why)
    {
        targets = new TargetSet();
        why = "";
        if (shape is SelectGlobalTarget { EnemiesOnly: false })
        {
            targets.Items.Add(Me);   // board-wide effects read the world themselves
            return true;
        }

        bool aroundCaster = shape is SelectAreaTarget { AimRange: 0 } or SelectGlobalTarget;
        var savedCaster = State.ActiveCasterUnit;
        var savedOrigin = State.RetargetOrigin;
        try
        {
            State.ActiveCasterUnit = caster;
            State.RetargetOrigin = aroundCaster ? null : new TargetSet { Aim = aim };
            bool found = shape.Select(State, Me, out targets) && targets != null;
            targets ??= new TargetSet();
            if (!aroundCaster)
                targets.Aim = aim;
            if (found && targets.Items.Count > 0)
                return true;
            why = shape switch
            {
                SelectConeTarget or SelectLineTarget => "nobody stands in that direction. Aim it at a tile with a target in line",
                SelectAreaTarget { AimRange: 0 } a => $"nobody it can affect is within {a.Radius}",
                _ => "nobody it can affect is there",
            };
            return false;
        }
        finally
        {
            State.ActiveCasterUnit = savedCaster;
            State.RetargetOrigin = savedOrigin;
        }
    }

    /// <summary>Where a shape points when nobody clicked a tile: the nearest enemy.</summary>
    private Vector2I DefaultAim(Unit caster)
        => NearestEnemyOf(caster)?.CurrentTile?.Axial ?? caster.CurrentTile.Axial;
}
