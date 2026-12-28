using Godot;
using System.Linq;

// ============================================================
// ElementalistOathEffects.cs
//
// Purpose:        Card effects of the Oathbound and the Stormcaller:
//                 • swear_oath: a lasting effect tied to one element
//                 • damage_on_element: hit each enemy standing on an element
//                 • black_ice: the next enemy slide ends beside the caster
//                 • call_weather / end_weather: Call the Front
//                 • slide_to_tile: Raise the Glacier's bottom
//                 • pull_to_element: Backdraft's bottom
// Layer:          Effects
// Collaborators:  ElementalOaths.cs (the rules they set in motion)
// See:            docs/class_identity_elementalist_v1.md §3B, §3D, §7
// ============================================================

/// <summary>Swear an Oath for the rest of the fight.
/// JSON: { "type": "swear_oath", "element": "fire", "clear_others": bool, plus the numbers of that Oath:
/// "spread_damage" | "frozen_bonus", "freeze_turns" | "conduct_damage" | "max_height", "bonus_armor" }</summary>
public sealed class SwearOathEffect : EffectBase
{
    public string Element = "fire";
    public bool ClearOthers;
    public int SpreadDamage, FrozenBonus = 2, FreezeTurns = 2, ConductDamage = 2, MaxHeight = 3, BonusArmor;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        if (u == null || CombatSim.Active || !ElementalAttunement.TryParseTag(Element, out var tag))
            return;
        if (ClearOthers && u.Attunement is ElementalAttunement a)
            a.ClearOthers(tag);
        // Built here, not kept: the fight owns the Oath, the card may be cast again.
        var oath = new ElementalOath
        {
            Element = tag, SpreadDamage = SpreadDamage, FrozenBonus = FrozenBonus, FreezeTurns = FreezeTurns,
            ConductDamage = ConductDamage, MaxHeight = MaxHeight, BonusArmor = BonusArmor,
        };
        ElementalOaths.Swear(u, oath);
        u.RefreshHealthBar();
        s.Log($"[Oath] {u.Name} swears the {oath.Name}. {oath.Describe()}");
    }
}

/// <summary>Damage each enemy standing on a tile of one element, and optionally give it a status.
/// JSON: { "type": "damage_on_element", "element": "fire", "amount": n, "status": "burn", "duration": n }</summary>
public sealed class DamageOnElementEffect : EffectBase
{
    public string Element = "fire", Status = "";
    public int Amount = 2, Duration = 1;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        var element = ElementReactions.ParseElement(Element);
        if (u == null || s?.UnitsInPlay == null || element == TileElementType.None)
            return;
        var struck = s.UnitsInPlay.Where(e => e != null && GodotObject.IsInstanceValid(e) && e.Stats.IsAlive
            && e.TeamId != u.TeamId && !e.IsMapObject && e.CurrentTile?.ElementType == element).ToList();
        foreach (var e in struck)
        {
            e.ApplyDamage(Amount, u);
            if (Status.Length > 0 && e.Stats.IsAlive)
                e.ApplyStatus(Status, Duration);
        }
        s.Log($"[Element] {struck.Count} enemies on {element}: {Amount} damage each.");
    }
}

/// <summary>Until the caster's next turn, the next enemy that slides runs on toward the caster,
/// stops beside them and is Slowed (or Frozen). JSON: { "type": "black_ice", "damage": n, "freezes": bool }</summary>
public sealed class BlackIceEffect : EffectBase
{
    public int Damage;
    public bool Freezes;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        if (u == null || CombatSim.Active)
            return;
        u.BlackIceDamage = Damage;
        u.BlackIceFreezes = Freezes;
        u.ApplyStatus(ElementalOaths.BlackIceStatus, 1);
    }
}

/// <summary>Call weather over the fight: it strikes now and as each later round starts.
/// JSON: { "type": "call_weather", "weather": "storm"|"snow"|"ash", "turns": n, "count": n, "damage": n }</summary>
public sealed class CallWeatherEffect : EffectBase
{
    public string Weather = "storm";
    public int Turns = 3, Count = 3, Damage;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        if (u == null || CombatSim.Active)
            return;
        BattleWeather.Call(s, u, new CalledWeather { Kind = Weather, Rounds = Turns, Targets = Count, Damage = Damage });
    }
}

/// <summary>End the weather over the fight and gain attunement in its element. Nothing happens
/// under a clear sky. JSON: { "type": "end_weather", "attunement": n }</summary>
public sealed class EndWeatherEffect : EffectBase
{
    public int Attunement = 2;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        if (u == null || CombatSim.Active)
            return;
        if (BattleWeather.End(s) is { } element)
        {
            ElementTags.Gain(u, element, Attunement);
            s.Log($"[Weather] The weather ends. {u.Name} gains {Attunement} {element} attunement.");
        }
        else
            s.Log("[Weather] There is no weather to end.");
    }
}

/// <summary>If the caster stands on Frost, slide to the adjacent target tile. The slide ends there.
/// JSON: { "type": "slide_to_tile" }</summary>
public sealed class SlideToTileEffect : EffectBase
{
    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        if (u?.CurrentTile == null || s?.Grid == null || CombatSim.Active || !u.CurrentTile.IsSlick)
            return;
        var to = ElementTags.Tiles(s, caster, targets, FindCasterUnit).FirstOrDefault();
        if (to == null || to == u.CurrentTile || !to.CanEnter(u) || !u.CanMoveByCard
            || s.Grid.Distance(u.CurrentTile.Axial, to.Axial) != 1 || to.Height - u.CurrentTile.Height >= 2)
            return;
        u.PlaceOnTile(to, MovementKind.Forced, new MoveContext(s.Grid) { NoSlide = true });
        s.Log($"[Slide] {u.Name} slides to {to.Axial}.");
    }
}

/// <summary>Drags each target toward the empty tile of an element nearest to it, and onto it if it
/// gets there. <see cref="Radius"/> above 0 also takes the enemies within that many tiles of the
/// target. Nothing moves when no such tile is on the board.
/// JSON: { "type": "pull_to_element", "element": "fire", "tiles": 2, "radius": 0 }</summary>
public sealed class PullToElementEffect : EffectBase
{
    public string Element = "fire";
    public int Tiles = 2, Radius;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        var u = FindCasterUnit(s, caster) ?? s?.ActiveCasterUnit;
        var element = ElementReactions.ParseElement(Element);
        if (u == null || s?.Grid == null || targets == null || CombatSim.Active || element == TileElementType.None)
            return;

        var aimed = targets.Items.Select(o => ResolveTargetUnit(s, o)).Where(v => v?.CurrentTile != null).ToList();
        var centers = aimed.Select(v => v.CurrentTile.Axial).ToList();
        var dragged = aimed.Union(NecroEffectUtil.LivingEnemies(s, u)
            .Where(e => Radius > 0 && centers.Any(c => s.Grid.Distance(c, e.CurrentTile.Axial) <= Radius))).ToList();

        // Whoever stands nearest to the element goes first, so it does not block the others.
        foreach (var victim in dragged.OrderBy(v => Nearest(s, v, element) is { } t ? s.Grid.Distance(v.CurrentTile.Axial, t.Axial) : 0))
        {
            var to = victim.Stats.IsAlive && victim.CurrentTile?.ElementType != element ? Nearest(s, victim, element) : null;
            int moved = to == null ? 0 : NecroEffectUtil.StepToward(s, victim, to.Axial, Tiles, dragged: true);
            s.Log($"[PullToElement] {victim.Name} is dragged {moved} tile(s) toward {Element}.");
        }
    }

    private static TileData Nearest(GameState s, Unit victim, TileElementType element) => victim.CurrentTile == null ? null
        : s.Grid.Tiles.Values.Where(t => t.ElementType == element && t.CanEnter(victim))
            .OrderBy(t => s.Grid.Distance(victim.CurrentTile.Axial, t.Axial)).ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y)
            .FirstOrDefault();
}
