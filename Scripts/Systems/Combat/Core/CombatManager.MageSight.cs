// ============================================================
// CombatManager.MageSight.cs
// Stage 0E of docs/enemy_combat_integration_v1.md (2026-12-15).
//
// Mage Sight, the innate reveal every caster has.
//
//   Cost:     1 mana, from the unit that casts it.
//   Target:   one enemy that unit can see (line of sight from its tile).
//   Effect:   that enemy's current intent is read in full: who or what
//             it is aimed at, the tiles it threatens, its number and
//             its riders.
//   Lasts:    until that enemy completes the intent. This is the
//             ordinary reveal, so it survives a postponed turn and ends
//             when the enemy plans again.
//
// It is an action-bar button ("Mage Sight (1 mana)"): press it, then
// click an enemy. It is not a card, so it is never missing from a hand.
// School cards (Glimpse, Survey, Flare, Arcane Sight) stay the wider,
// longer or cheaper versions.
//
// Also here: AimShownByDefault, the one question "is an unrevealed
// intent's aim on the board". Every fight answers the same way, and Mage
// Sight is offered in every fight (ruled 2026-12-15).
//
// Layer:          System (combat rules) and its action-bar entry
// Collaborators:  CombatManager.Actions.cs (ActionsFor, the armed
//                 action switch), CombatManager.EnemyIntents.cs
//                 (RevealIntent, RefreshThreatTiles),
//                 CombatManager.AimLines.cs
// ============================================================

using Godot;

public partial class CombatManager
{
    /// <summary>What Mage Sight costs the unit that casts it.</summary>
    public const int MageSightManaCost = 1;

    /// <summary>True when an unrevealed intent paints its threat tiles and aim line. Off in
    /// every fight since 2026-12-14 (ShowIntentAimByDefault).</summary>
    private bool AimShownByDefault =>
        ShowIntentKindByDefault
        && ShowIntentAimByDefault;

    /// <summary>The action bar's Mage Sight button for <paramref name="unit"/>, or null when
    /// the unit is not a caster or there is nothing hidden to read.</summary>
    private UnitActionDef MageSightAction(Unit unit, bool myTurn)
    {
        if (unit == null || unit.Stats.MaxMana <= 0)
            return null;

        string why = null;
        if (unit.Stats.Mana < MageSightManaCost)
            why = "not enough mana";
        else if (!AnyIntentUnread())
            why = "every enemy's intent is already read";

        return new UnitActionDef
        {
            Kind = UnitAction.MageSight,
            Label = $"Mage Sight ({MageSightManaCost} mana)",
            Tooltip = "Click an enemy this unit can see. Its current intent is read in full: its target, "
                      + "the tiles it threatens and its damage. Lasts until that enemy has acted."
                      + (why != null ? $" Not now: {why}." : ""),
            Why = why ?? "",
            Enabled = myTurn && why == null,
            Armed = _armedAction == UnitAction.MageSight,
        };
    }

    /// <summary>What the test version of Greater Mage Sight costs.</summary>
    public const int GreaterMageSightManaCost = 2;

    /// <summary>Greater Mage Sight for playtests: offered only in debug-launcher fights, so its
    /// cost and who may have it stay open (the sight draft). It reads an enemy's current intent
    /// and its next one.</summary>
    private UnitActionDef GreaterMageSightAction(Unit unit, bool myTurn)
    {
        if (!PlayerSession.DebugCombat || unit == null || unit.Stats.MaxMana <= 0)
            return null;
        bool afford = unit.Stats.Mana >= GreaterMageSightManaCost;
        return new UnitActionDef
        {
            Kind = UnitAction.GreaterMageSight,
            Label = $"Greater Mage Sight ({GreaterMageSightManaCost} mana)",
            Tooltip = "Test only. Click an enemy this unit can see. Its current intent is read in full, and so is "
                      + "what it will do the turn after." + (afford ? "" : " Not enough mana."),
            Why = afford ? "" : "not enough mana",
            Enabled = myTurn && afford,
            Armed = _armedAction == UnitAction.GreaterMageSight,
        };
    }

    /// <summary>Null when it was cast. Otherwise the reason, and nothing is spent.</summary>
    private string TryGreaterMageSight(Unit caster, Unit target)
    {
        if (caster?.CurrentTile == null || !caster.Stats.IsAlive)
            return "nobody is there to cast it";
        if (target == null || !IsInstanceValid(target) || target.IsMapObject || target.IsStructure
            || target.TeamId == caster.TeamId || !enemyUnits.Contains(target))
            return "that is not an enemy";
        if (!IsValidActor(target) || target.CurrentTile == null || target.CurrentIntent == null)
            return "it has no plan to read";
        if (target.CurrentIntent.Revealed && target.CurrentIntent.NextRevealed)
            return "its plans are already read";
        if (!grid.HasLineOfSight(caster.CurrentTile.Axial, target.CurrentTile.Axial))
            return "it is out of sight";
        if (!caster.TrySpendMana(GreaterMageSightManaCost))
            return "not enough mana";

        string who = caster.DisplayName.Length > 0 ? caster.DisplayName : caster.Name;
        string msg = $"{who} turns Greater Mage Sight on {target.Name} ({GreaterMageSightManaCost} mana).";
        GD.Print($"[MageSight] {msg}");
        combatUI?.AppendActionLog(msg);
        RevealForEffect(target, lookahead: true, permanent: false);
        return null;
    }

    private bool AnyIntentUnread()
    {
        foreach (var enemy in enemyUnits)
        {
            if (IsValidActor(enemy) && enemy.CurrentIntent != null && !enemy.CurrentIntent.Revealed)
                return true;
        }
        return false;
    }

    /// <summary>Casts Mage Sight from <paramref name="caster"/> on <paramref name="target"/>.
    /// Null when it was cast. Otherwise the reason it was not, and nothing is spent.</summary>
    private string TryMageSight(Unit caster, Unit target)
    {
        if (caster?.CurrentTile == null || !caster.Stats.IsAlive)
            return "nobody is there to cast it";
        if (target == null || !IsInstanceValid(target) || target.IsMapObject || target.IsStructure
            || target.TeamId == caster.TeamId || !enemyUnits.Contains(target))
            return "that is not an enemy";
        if (!IsValidActor(target) || target.CurrentTile == null || target.CurrentIntent == null)
            return "it has no plan to read";
        if (target.CurrentIntent.Revealed)
            return "its intent is already read";
        string who = caster.DisplayName.Length > 0 ? caster.DisplayName : caster.Name;
        if (!grid.HasLineOfSight(caster.CurrentTile.Axial, target.CurrentTile.Axial))
            return $"{who} cannot see it";
        if (!caster.TrySpendMana(MageSightManaCost))
            return "not enough mana";

        string msg = $"{who} turns Mage Sight on {target.Name} ({MageSightManaCost} mana).";
        GD.Print($"[MageSight] {msg}");
        combatUI?.AppendActionLog(msg);
        RevealIntent(target);
        return null;
    }
}
