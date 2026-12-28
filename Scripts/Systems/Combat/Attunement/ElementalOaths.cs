using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ElementalOaths.cs
//
// Purpose:        The Elementalist's lasting effects: the four Oaths
//                 (one element each, asleep while the holder has
//                 attunement in any other), Black Ice (the next enemy
//                 slide ends beside the holder) and the weather a
//                 wizard called. All of it lives on the holder's Unit,
//                 so a saved fight carries it without extra work.
// Layer:          System
// Collaborators:  ElementalistOathEffects.cs (the cards that set it),
//                 Unit.ApplyDamage (Rime), TileEntryReactions (Gale,
//                 Black Ice), ForcedMove.Push (Gale),
//                 AttunementResolver (Rime's burst), CombatManager
//                 (turn start and round boundary), StatusCatalog (chips)
// See:            docs/class_identity_elementalist_v1.md §3B, §3D, §7
// ============================================================

/// <summary>One sworn Oath. Only the numbers of its own element are read.</summary>
public sealed class ElementalOath
{
    public ElementTag Element;

    /// <summary>Pyre: damage to an enemy on a tile the Oath sets alight.</summary>
    public int SpreadDamage;
    /// <summary>Rime: extra damage a Frozen enemy takes from each hit.</summary>
    public int FrozenBonus = 2;
    /// <summary>Rime: turns the holder's Ice burst freezes for.</summary>
    public int FreezeTurns = 2;
    /// <summary>Gale: damage to an enemy that walks onto Storm, and to its neighbours.</summary>
    public int ConductDamage = 2;
    /// <summary>Mountain: the height the holder's tile stops rising at.</summary>
    public int MaxHeight = 3;
    /// <summary>Mountain: armor each turn on top of the tile's height.</summary>
    public int BonusArmor;

    public string Name => Element switch
    {
        ElementTag.Fire => "Oath of the Pyre",
        ElementTag.Ice => "Oath of the Rime",
        ElementTag.Storm => "Oath of the Gale",
        _ => "Oath of the Mountain",
    };

    /// <summary>What it does, for the condition tooltip.</summary>
    public string Describe() => Element switch
    {
        ElementTag.Fire => "At the start of your turn, each Fire tile your side made spreads to the open tile beside it nearest an enemy."
            + (SpreadDamage > 0 ? $" An enemy standing there takes {SpreadDamage} damage." : ""),
        ElementTag.Ice => $"Frozen enemies take +{FrozenBonus} damage from every hit. Your Ice burst freezes for {FreezeTurns} turns.",
        ElementTag.Storm => $"Tiles a pushed enemy crosses become Storm. An enemy that walks onto Storm takes {ConductDamage} damage, and so does each enemy beside it.",
        _ => $"At the start of your turn, your tile rises by 1 (up to height {MaxHeight}) and you gain armor equal to its height"
            + (BonusArmor > 0 ? $" plus {BonusArmor}." : "."),
    };

    /// <summary>Swearing the same Oath again keeps the better of each number.</summary>
    public void Raise(ElementalOath other)
    {
        SpreadDamage = Math.Max(SpreadDamage, other.SpreadDamage);
        FrozenBonus = Math.Max(FrozenBonus, other.FrozenBonus);
        FreezeTurns = Math.Max(FreezeTurns, other.FreezeTurns);
        ConductDamage = Math.Max(ConductDamage, other.ConductDamage);
        MaxHeight = Math.Max(MaxHeight, other.MaxHeight);
        BonusArmor = Math.Max(BonusArmor, other.BonusArmor);
    }
}

/// <summary>Weather a wizard called over the fight. One runs at a time.</summary>
public sealed class CalledWeather
{
    /// <summary>"storm", "snow" or "ash".</summary>
    public string Kind = "storm";
    /// <summary>Strikes left, one at the start of each round.</summary>
    public int Rounds;
    public int Targets = 3;
    /// <summary>Damage each struck enemy takes. The storm adds <see cref="StormDamage"/>.</summary>
    public int Damage;

    public const int StormDamage = 3;

    public string Name => Kind switch { "snow" => "Blizzard", "ash" => "Ashfall", _ => "Thunderstorm" };
    public int DamageDealt => Damage + (Kind == "storm" ? StormDamage : 0);
    public ElementTag Element => BattleWeather.ElementOf(Kind);

    public string Describe()
    {
        string hit = DamageDealt > 0 ? $"takes {DamageDealt} damage, " : "";
        return $"At the start of each round, each of the {Targets} enemies nearest you " + Kind switch
        {
            "snow" => $"{hit}is Slowed for 1 turn, and its tile becomes Frost.",
            "ash" => DamageDealt > 0 ? $"takes {DamageDealt} damage, and its tile becomes Fire." : "has its tile turned to Fire.",
            _ => $"takes {DamageDealt} damage, and its tile becomes Storm.",
        };
    }
}

/// <summary>The rules of the Oaths and of Black Ice.</summary>
public static class ElementalOaths
{
    /// <summary>Status key for Black Ice. It lasts until the holder's next turn.</summary>
    public const string BlackIceStatus = "black_ice";

    /// <summary>An Oath works only while its holder has attunement in no other element.</summary>
    public static bool IsActive(Unit holder, ElementalOath oath)
        => oath != null && (holder?.Attunement is not ElementalAttunement a
                            || a.Charges.All(c => c.Key == oath.Element || c.Value == 0));

    /// <summary>The unit's working Oath of an element, or null.</summary>
    public static ElementalOath Working(Unit holder, ElementTag element)
    {
        if (holder == null || !holder.Stats.IsAlive)
            return null;
        var oath = holder.Oaths.Find(o => o.Element == element);
        return IsActive(holder, oath) ? oath : null;
    }

    public static void Swear(Unit holder, ElementalOath oath)
    {
        var held = holder.Oaths.Find(o => o.Element == oath.Element);
        if (held == null)
            holder.Oaths.Add(oath);
        else
            held.Raise(oath);
    }

    /// <summary>The working Oath of <paramref name="element"/> held against this unit's side,
    /// and who holds it. Read from the board, so nothing has to be kept in step.</summary>
    private static (Unit holder, ElementalOath oath) Against(Unit unit, ElementTag element)
    {
        if (unit == null || unit.IsMapObject || HexGridManager.Current is not { } grid)
            return default;
        foreach (var tile in grid.Tiles.Values)
        {
            var u = tile?.Occupant;
            if (u == null || u.Oaths.Count == 0 || u.TeamId == unit.TeamId)
                continue;
            if (Working(u, element) is { } oath)
                return (u, oath);
        }
        return default;
    }

    // ── Rime ────────────────────────────────────────────────────────────

    /// <summary>Extra damage a hit on a Frozen unit deals. Read before the hit can thaw it.</summary>
    public static int FrozenBonus(Unit victim)
        => victim != null && victim.HasStatus("frozen") ? Against(victim, ElementTag.Ice).oath?.FrozenBonus ?? 0 : 0;

    // ── Gale ────────────────────────────────────────────────────────────

    /// <summary>A unit walked onto Storm. If a Gale is held against it, the tile conducts
    /// to it and to its own side beside it.</summary>
    public static void ConductWalk(Unit unit, TileData tile, HexGridManager grid)
    {
        var (holder, oath) = Against(unit, ElementTag.Storm);
        if (oath == null)
            return;
        unit.ApplyDamage(oath.ConductDamage, holder);
        if (grid == null)
            return;
        foreach (var nb in grid.GetNeighbors(tile.Axial))
        {
            var occ = grid.GetTile(nb)?.Occupant;
            if (occ != null && occ != unit && occ.TeamId == unit.TeamId && !occ.IsMapObject && occ.Stats.IsAlive)
                occ.ApplyDamage(oath.ConductDamage, holder);
        }
    }

    /// <summary>After a push: every tile the enemy crossed, and the one it stopped on,
    /// becomes Storm. <paramref name="steps"/> is only used when the push killed it.</summary>
    public static void PushTrail(HexGridManager grid, Unit victim, Vector2I from, Vector2I dir, int steps)
    {
        if (CombatSim.Active || steps <= 0)
            return;
        var (holder, oath) = Against(victim, ElementTag.Storm);
        if (oath == null)
            return;
        // A push is a straight line, and a slide after it keeps the line.
        if (victim.CurrentTile != null)
        {
            int along = grid.Distance(from, victim.CurrentTile.Axial);
            if (from + dir * along == victim.CurrentTile.Axial)
                steps = along;
        }
        for (int i = 1; i <= steps; i++)
            if (grid.GetTile(from + dir * i) is { IsWalkable: true, IsBlocked: false } tile)
                ElementReactions.Imbue(tile, TileElementType.Lightning, 1f, holder);
    }

    // ── Black Ice ───────────────────────────────────────────────────────

    /// <summary>A unit is about to slide. If an enemy of it holds Black Ice, that slide is
    /// caught: it runs on toward the holder until it is beside them or cannot go further.
    /// True when caught.</summary>
    public static bool CatchSlide(Unit unit, MoveContext ctx)
    {
        if (CombatSim.Active || unit == null || unit.IsMapObject)
            return false;
        var holder = ctx.Grid.Tiles.Values.Select(t => t?.Occupant).FirstOrDefault(u =>
            u != null && u.TeamId != unit.TeamId && u.Stats.IsAlive && u.HasStatus(BlackIceStatus));
        if (holder == null)
            return false;

        holder.RemoveStatus(BlackIceStatus);   // the next slide only
        ctx.NoSlide = true;
        GD.Print($"[BlackIce] {unit.Name} slides toward {holder.Name}.");
        while (unit.Stats.IsAlive && !unit.IsDeathQueued && unit.CurrentTile != null && holder.CurrentTile != null
               && !ctx.HaltForced && ctx.ForcedTilesRemaining > 0)
        {
            var goal = holder.CurrentTile.Axial;
            var here = unit.CurrentTile;
            int far = ctx.Grid.Distance(here.Axial, goal);
            if (far <= 1)
                break;
            var next = ctx.Grid.GetNeighbors(here.Axial).Select(ctx.Grid.GetTile)
                .FirstOrDefault(t => t != null && t.CanEnter(unit) && t.Height - here.Height < 2
                                     && ctx.Grid.Distance(t.Axial, goal) < far);
            if (next == null)
                break;
            ctx.ForcedTilesRemaining--;
            unit.PlaceOnTile(next, MovementKind.Forced, ctx);
        }
        ctx.HaltForced = true;   // the walk or push that began this ends here

        if (!unit.Stats.IsAlive || unit.IsDeathQueued)
            return true;
        unit.ApplyStatus(holder.BlackIceFreezes ? "frozen" : "slowed", 1);
        if (holder.BlackIceDamage > 0)
            unit.ApplyDamage(holder.BlackIceDamage, holder);
        return true;
    }

    // ── Start of the holder's turn ──────────────────────────────────────

    public static void TurnStart(GameState s, Unit holder, Action<string> log)
    {
        if (s?.Grid == null || holder?.CurrentTile == null || holder.Oaths.Count == 0)
            return;
        if (Working(holder, ElementTag.Fire) is { } pyre)
            SpreadPyre(s, holder, pyre, log);
        if (Working(holder, ElementTag.Earth) is { } mountain)
            RaiseMountain(s, holder, mountain, log);
    }

    private static void SpreadPyre(GameState s, Unit holder, ElementalOath oath, Action<string> log)
    {
        // Every target is chosen before any is lit, so a new flame waits a turn.
        var lit = new HashSet<TileData>();
        foreach (var from in s.Grid.Tiles.Values
                     .Where(t => t != null && t.ElementType == TileElementType.Fire && t.ElementTeam == holder.TeamId).ToList())
            if (ElementReactions.PickSpreadTarget(s, s.Grid, from, holder.TeamId, lit, spareTeam: true) is { } target)
                lit.Add(target);
        foreach (var tile in lit)
        {
            var enemy = tile.Occupant;
            ElementReactions.Imbue(tile, TileElementType.Fire, 1f, holder);
            if (oath.SpreadDamage > 0 && enemy != null && GodotObject.IsInstanceValid(enemy) && enemy.Stats.IsAlive)
                enemy.ApplyDamage(oath.SpreadDamage, holder);
        }
        if (lit.Count > 0)
            log?.Invoke($"{oath.Name}: Fire spreads to {lit.Count} tile(s).");
    }

    private static void RaiseMountain(GameState s, Unit holder, ElementalOath oath, Action<string> log)
    {
        var tile = holder.CurrentTile;
        if (tile.Height < oath.MaxHeight)
        {
            tile.Height++;
            s.Grid.RebuildTileAndNeighbors(tile.Axial);   // the unit on it rides along
        }
        int armor = Math.Max(0, tile.Height) + oath.BonusArmor;
        holder.Stats.Armor += armor;
        holder.RefreshHealthBar();
        log?.Invoke($"{oath.Name}: {holder.Name} stands at height {tile.Height} and gains {armor} armor.");
    }
}

/// <summary>The weather over a fight: what a wizard called, or what the field brings.</summary>
public static class BattleWeather
{
    public static ElementTag ElementOf(string kind) => kind switch
    {
        "snow" or "rain" => ElementTag.Ice,
        "ash" => ElementTag.Fire,
        _ => ElementTag.Storm,
    };

    public static Unit Caller(GameState s)
        => s?.UnitsInPlay?.Find(u => u != null && GodotObject.IsInstanceValid(u) && u.Stats.IsAlive && u.Weather != null);

    /// <summary>The field's own weather events hold off while a called weather runs, and
    /// stop for good once a spell has ended them.</summary>
    public static bool FieldWeatherHeld(GameState s) => s != null && (s.FieldWeatherEnded || Caller(s) != null);

    public static void Call(GameState s, Unit caller, CalledWeather weather)
    {
        if (Caller(s) is { } before)
            before.Weather = null;
        caller.Weather = weather;
        s.Log($"[Weather] {caller.Name} calls {weather.Name}: {weather.Describe()}");
        Strike(s, caller);
    }

    /// <summary>One strike of the called weather. The last one ends it.</summary>
    public static void Strike(GameState s, Unit caller)
    {
        var w = caller?.Weather;
        if (w == null || s?.Grid == null || caller.CurrentTile == null)
            return;
        var from = caller.CurrentTile.Axial;
        var struck = s.UnitsInPlay
            .Where(u => u != null && GodotObject.IsInstanceValid(u) && u.Stats.IsAlive && u.CurrentTile != null
                        && u.TeamId != caller.TeamId && !u.IsMapObject && !u.IsStructure)
            .OrderBy(u => s.Grid.Distance(from, u.CurrentTile.Axial))
            .ThenBy(u => u.CurrentTile.Axial.X).ThenBy(u => u.CurrentTile.Axial.Y)
            .Take(w.Targets).ToList();
        foreach (var u in struck)
        {
            var tile = u.CurrentTile;
            if (tile == null || !u.Stats.IsAlive)
                continue;   // an earlier strike's reaction reached it first
            if (w.Kind == "snow")
                u.ApplyStatus("slowed", 1);
            if (w.DamageDealt > 0)
                u.ApplyDamage(w.DamageDealt, caller);
            ElementReactions.Imbue(tile, ElementPick.ToTile(w.Element), 1f, caller);
        }
        s.Log($"[Weather] {w.Name} strikes {struck.Count} enemies.");
        if (--w.Rounds <= 0)
            caller.Weather = null;
        caller.RefreshHealthBar();
    }

    /// <summary>End the weather over the fight. Returns its element, or null if the sky was clear.</summary>
    public static ElementTag? End(GameState s)
    {
        if (Caller(s) is { } caller)
        {
            var element = caller.Weather.Element;
            caller.Weather = null;
            caller.RefreshHealthBar();
            return element;
        }
        if (s?.Grid == null || s.FieldWeatherEnded)
            return null;
        foreach (var ev in s.Grid.ActiveMapEvents)
            if (ev?.Kind == "weather_turns" && !ev.Spent)
            {
                s.FieldWeatherEnded = true;
                return ElementOf(ev.GetStr("weather", "storm"));
            }
        return null;
    }
}
