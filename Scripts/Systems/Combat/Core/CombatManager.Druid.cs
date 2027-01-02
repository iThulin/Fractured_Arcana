using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.Druid.cs  (partial of CombatManager)
//
// Purpose:        The Druid's side of the fight that is not growth
//                 itself: who can strike and for how much (wildlife,
//                 martials, a Druid in the battle-fury, a card that
//                 swings a weapon), the Alpha's shared traits, the
//                 "requires" checks of Druid cards, and steering one
//                 spread per tick under The River Goes Where It Wants.
// Layer:          Systems / Combat / Core
// Collaborators:  ResolveMartialAttack and TryMartialAttack
//                 (CombatManager.cs), CombatManager.Actions.cs,
//                 Unit.Druid.cs, GrowthManager.cs, DruidEffects.cs,
//                 DruidPackEffects.cs, DruidWarbandEffects.cs,
//                 DruidYearEffects.cs
// See:            docs/class_identity_druid_v1.md
// ============================================================

public partial class CombatManager
{
    /// <summary>The traits that do something for a beast on your side. The others only steer enemies.</summary>
    private static readonly string[] PackTraits = { "pack", "charge", "bulwark" };

    private void InstallDruidHooks()
    {
        Unit.BorrowedTag = BorrowsTrait;
        State.WeaponStrike = CardStrike;
        ElementReactions.OnFireTook = tile => State?.Growth?.Burn(tile);
    }

    // ── Strikes ─────────────────────────────────────────────────────────

    /// <summary>A martial, or a caster while the battle-fury has it.</summary>
    private static bool CanStrike(Unit unit) => unit != null && (unit.IsMartial || unit.HasStatus("riastrad"));

    /// <summary>The fury's strike is melee, whatever the caster holds or mans.</summary>
    private static bool FightsBareHanded(Unit unit) => !unit.IsMartial && unit.HasStatus("riastrad");

    private static int StrikeBase(Unit unit) => FightsBareHanded(unit) ? unit.FuryStrike : unit.AttackDamage;

    /// <summary>What the strike costs in AP: nothing while a free one is owed.</summary>
    private static int StrikeCost(Unit unit) => unit.FreeStrikes > 0 ? 0
        : IsRangedWeapon(unit) ? MartialAPCosts.AttackRanged : MartialAPCosts.AttackMelee;

    /// <summary>What a strike adds to its base damage before stances and traits: a manned
    /// station, equipment that favours the healthy, and Woad on living ground.</summary>
    private static int StrikeBonus(Unit unit)
    {
        int bonus = unit.WoadBonus + (unit.IsMartial ? unit.StationDamageBonus : 0);
        if (unit.Stats.Health * 2 > unit.Stats.MaxHealth)
            foreach (var (tag, value, _) in unit.EquipmentPassives)
                if (tag == ItemPassiveTag.BonusDamageAboveHalfHP)
                    bonus += value;
        return bonus;
    }

    /// <summary>The figure the strike button and the hover hint show.</summary>
    private static int StrikeShown(Unit unit, Unit target)
        => StrikeBase(unit) + unit.WoadBonus + unit.HuntBonusAgainst(target);

    /// <summary>A card makes this unit strike for the damage it prints (GameState.WeaponStrike).
    /// In a preview it only records the hit.</summary>
    private void CardStrike(Unit attacker, Unit target, int damage)
    {
        if (!IsValidActor(attacker) || !IsValidActor(target))
            return;
        if (CombatSim.Active)
        {
            target.ApplyDamage(damage + StrikeBonus(attacker) + attacker.HuntBonusAgainst(target), attacker, Delivery.Melee);
            return;
        }
        ResolveMartialAttack(attacker, target, damage);
    }

    private void DrainAfterCardStrike()
    {
        if (!_priorityWindowOpen)
            KickTriggerDrain();
    }

    /// <summary>A beast struck a hunted unit: if that killed it, the beast heals.</summary>
    private void PayHuntKill(Unit beast, Unit prey, int heal)
    {
        if (heal <= 0 || !beast.Stats.IsAlive || prey.Stats.IsAlive)
            return;
        int healed = Math.Min(heal, beast.Stats.MaxHealth - beast.Stats.Health);
        beast.Stats.Health += healed;
        beast.RefreshHealthBar();
        combatUI?.AppendActionLog($"[Hunted] {beast.Name} made the kill and heals {healed} HP.");
    }

    // ── The Alpha ───────────────────────────────────────────────────────

    /// <summary>Alpha's Call: other wildlife close to its side's Alpha has the Alpha's traits.</summary>
    private bool BorrowsTrait(Unit unit, string tag)
    {
        if (!unit.IsWildlife || unit.AlphaRadius > 0 || unit.CurrentTile == null || State?.UnitsInPlay == null || grid == null)
            return false;
        foreach (Unit alpha in State.UnitsInPlay)
            if (alpha != null && alpha.AlphaRadius > 0 && alpha.TeamId == unit.TeamId && IsInstanceValid(alpha)
                && alpha.Stats.IsAlive && alpha.CurrentTile != null && alpha.HasOwnBehaviorTag(tag)
                && grid.Distance(alpha.CurrentTile.Axial, unit.CurrentTile.Axial) <= alpha.AlphaRadius)
                return true;
        return false;
    }

    // ── Requirements ────────────────────────────────────────────────────

    private bool MeetsDruidRequirement(string req, TargetSet targets, out string failReason)
    {
        failReason = "";
        Unit caster = selectedUnit;
        if (caster?.CurrentTile == null)
        {
            failReason = "The caster is not on the board!";
            return false;
        }
        IEnumerable<TileData> Tiles(Func<TileData, bool> wanted) => grid.Tiles.Values.Where(t => t != null && wanted(t));
        int FromCaster(TileData tile) => grid.Distance(caster.CurrentTile.Axial, tile.Axial);
        Unit aimed = FirstTargetTile(targets)?.Occupant;

        (bool met, string why) = req switch
        {
            "any_harvest" => (Tiles(GrowthManager.CanHarvest).Any(), "Requires growth or Deadwood on the board!"),
            "adjacent_growth" => (Tiles(t => FromCaster(t) == 1 && GrowthManager.IsOwnLiving(t, caster)).Any(),
                "Requires one of your living tiles next to you!"),
            "growth_within_3" => (Tiles(t => FromCaster(t) <= 3 && GrowthManager.IsOwnLiving(t, caster)).Any(),
                "Requires your living ground within 3 of you!"),
            "any_old_growth" => (Tiles(t => t.GrowthStage >= GrowthManager.StageOldGrowth && GrowthManager.IsOwnLiving(t, caster)).Any(),
                "Requires Old Growth of yours on the board!"),
            "old_growth_near_target" => (FirstTargetTile(targets) is { } aim && Tiles(t => t.GrowthStage >= GrowthManager.StageOldGrowth
                && grid.Distance(t.Axial, aim.Axial) <= 2).Any(), "Requires Old Growth within 2 of the target!"),
            "ally_on_young_growth" => (DruidPack.Side(State, caster).Any(u => u.CurrentTile.GrowthStage is > 0 and < GrowthManager.StageOldGrowth),
                "Requires you or an ally on a Sapling or a Thicket!"),
            "any_deadwood" => (Tiles(t => t.IsDeadwood).Any(), "Requires Deadwood on the board!"),
            "any_carcass" => (Tiles(t => t.CarcassTicks > 0 && t.GrowthStage == 0).Any(), "Requires carcass ground on the board!"),
            "any_wildlife" => (DruidPack.Beasts(State, caster).Any(), "Requires one of your wildlife on the board!"),
            "wildlife_nearby" => (DruidPack.Beasts(State, caster).Any(u => FromCaster(u.CurrentTile) <= 2),
                "Requires one of your wildlife within 2 of you!"),
            "alpha_target" => (aimed != null && aimed.IsWildlife && aimed.TeamId == caster.TeamId && PackTraits.Any(aimed.HasOwnBehaviorTag),
                "Must target your Wolf, Bear or Boar. Crows have no trait to share."),
            "boar_can_charge" => (DruidPack.ChargingBoars(State, caster, aimed).Any(),
                "Requires one of your Boars with a clear line to the target, close enough to reach it in one move!"),
            "painted_ally_on_growth" => (DruidPack.Side(State, caster).Any(u => u.WoadBonus > 0),
                "Requires a painted ally on your living ground!"),
            _ => (false, $"Unknown requirement {req}."),
        };
        failReason = met ? "" : why;
        return met;
    }

    // ── Steering growth ─────────────────────────────────────────────────

    private RiverEffect RiverFor(Unit unit)
        => State?.Growth?.RiverOf(unit) is { } river && river.Caster == unit ? river : null;

    /// <summary>The action-bar button of The River Goes Where It Wants, or null without it.</summary>
    private UnitActionDef SteerAction(Unit unit, bool myTurn)
    {
        RiverEffect river = RiverFor(unit);
        if (river == null)
            return null;
        bool open = river.Steered.Count > 0 || State.Growth.SteerTargets(unit).Count > 0;
        return new UnitActionDef
        {
            Kind = UnitAction.SteerGrowth,
            Label = $"Steer Growth ({river.Steered.Count}/{river.Steers})",
            Tooltip = $"Choose {(river.Steers == 1 ? "1 tile" : $"{river.Steers} tiles")} next to your growth. Your growth spreads there at the end of the enemy turn. "
                + "Free. Choose again each turn, or leave it and the growth picks for itself."
                + (open ? "" : " Not now: no open ground next to your growth."),
            Why = open ? "" : "no open ground next to your growth",
            Enabled = myTurn && open,
            Armed = _armedAction == UnitAction.SteerGrowth,
        };
    }

    /// <summary>A click with Steer Growth armed: choose the tile, or let go of a chosen one.
    /// True when the click did something.</summary>
    private bool TrySteerGrowth(Unit unit, Vector2I axial)
    {
        RiverEffect river = RiverFor(unit);
        if (river == null)
            return false;
        if (river.Steered.Remove(axial))
        {
            combatUI?.AppendActionLog($"Your growth no longer turns toward ({axial.X}, {axial.Y}).");
            QueueGrowthPreview();
            return true;
        }
        if (!State.Growth.SteerTargets(unit).Any(t => t.Axial == axial))
        {
            combatUI?.SetHintText("Steer Growth: click an open tile next to your growth. Right-click or Esc to cancel.");
            return false;
        }
        while (river.Steered.Count >= river.Steers)
            river.Steered.RemoveAt(0);
        river.Steered.Add(axial);
        combatUI?.AppendActionLog($"Your growth will spread to ({axial.X}, {axial.Y}) at the end of the enemy turn.");
        QueueGrowthPreview();
        return true;
    }

    /// <summary>Over the growth forecast: the sprouts you steered, and, while Steer Growth is
    /// armed, every tile you could steer to.</summary>
    private void ShowSteering()
    {
        if (_armedAction == UnitAction.SteerGrowth && RiverFor(selectedUnit) != null)
            foreach (TileData tile in State.Growth.SteerTargets(selectedUnit))
                if (_growthPreviewTiles.Add(tile))
                    tile.TileView?.SetGrowthPreview(4);

        foreach (Unit unit in playerUnits)
            if (RiverFor(unit) is { } river)
                foreach (Vector2I axial in river.Steered)
                    if (grid.GetTile(axial) is { } tile)
                    {
                        _growthPreviewTiles.Add(tile);
                        tile.TileView?.SetGrowthPreview(3);
                    }
    }
}
