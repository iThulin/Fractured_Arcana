#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessElementalist.cs
//
// Purpose:        Cast the Oathbound and Stormcaller cards, Backdraft
//                 and Cinder Cone on a staged board in a real fight,
//                 check what each one did, then let the fight run on
//                 with an Oath sworn and weather called. A case asks
//                 for it with "drill": "elementalist".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, ElementalOaths.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck),
//                 tools/combat_playtest (suite "elementalist")
// See:            docs/class_identity_elementalist_v1.md §7
// ============================================================

public partial class CombatManager
{
    private async Task RunElementalistDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        var charges = (ElementalAttunement)hero.Attunement;
        SelectUnit(hero);
        TileData home = hero.CurrentTile;
        var dummies = new List<Unit>();
        Dictionary<TileData, int> land = grid.Tiles.Values.ToDictionary(t => t, t => t.Height);

        TileData At(int range, Func<TileData, bool> wanted = null) => grid.Tiles.Values
            .Where(t => t != null && grid.Distance(t.Axial, hero.CurrentTile.Axial) == range && t.CanEnter(hero)
                        && grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial) && (wanted == null || wanted(t)))
            .OrderBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).First();
        int Owned(TileElementType e) => grid.Tiles.Values.Count(t => t.ElementType == e && t.ElementTeam == 0);
        void Hold(ElementTag e, int n) => charges.Charges[e] = n;

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }

        async Task<Unit> Dummy(TileData tile)
        {
            Unit body = SpawnRegistryUnit("generic_soldier", tile, 1);
            body.Stats.MaxHealth = body.Stats.Health = 90;
            body.Stats.Armor = body.Stats.Shield = 0;
            dummies.Add(body);
            await Settle();
            return body;
        }

        // Flat bare ground, no weather, no Oaths, no attunement, the hero back at the start.
        async Task Reset()
        {
            foreach (Unit body in dummies.Where(b => IsInstanceValid(b)))
                NecroEffectUtil.Dismiss(State, body);
            dummies.Clear();
            await Settle();
            var raised = new List<Vector2I>();
            foreach (TileData tile in grid.Tiles.Values)
            {
                if (tile.Reaction != ElementReaction.None)
                    ElementReactions.Dispel(tile, grid);
                ElementReactions.WriteRaw(tile, TileElementType.None);
                if (tile.Height == 0)
                    continue;
                tile.Height = 0;
                raised.Add(tile.Axial);
            }
            foreach (Vector2I coord in raised)
                grid.RebuildTileAndNeighbors(coord);
            if (hero.CurrentTile != home)
                hero.PlaceOnTile(home);
            foreach (Unit unit in PlayFoes())
            {
                unit.Stats.MaxHealth = unit.Stats.Health = 90;
                unit.Stats.Armor = unit.Stats.Shield = 0;
                unit.Stats.StatusEffects.Clear();
            }
            foreach (Unit unit in new[] { hero, friend })
            {
                unit.Stats.MaxHealth = unit.Stats.Health = 60;
                unit.Stats.Shield = unit.Stats.Armor = 0;
                unit.Stats.StatusEffects.Clear();
            }
            hero.Oaths.Clear();
            hero.Weather = null;
            State.FieldWeatherEnded = false;
            State.OncePerFightSpent.Clear();
            hero.DeckData.Hand.Clear();
            foreach (ElementTag e in ElementTags.All)
                Hold(e, 0);
        }

        async Task<bool> Cast(string id, bool top, TileData at = null, int tier = 0, int mode = 0, bool report = true)
        {
            Card card = tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName("elementalist_" + id))
                : CardUpgradeApplier.Apply("elementalist_" + id, top ? tier : 1, top ? 1 : tier);
            hero.DeckData.Hand.Add(card);
            hero.Stats.MaxMana = Math.Max(hero.Stats.MaxMana, 20);
            hero.Stats.Mana = 20;
            at ??= hero.CurrentTile;
            int casts = State.SpellsCastThisTurn;
            PlayHalf(hero, card, top, at.Occupant ?? hero, at.Axial, "cast");
            if (_activeChoice != null)
            {
                // The picker replays the drop, so the card's control has to be alive for it.
                var ui = new CardUi();
                ui.SetCard(card);
                _chooseOneIndex = mode;
                _activeChoice = null;
                TeardownChoiceUi();
                OnCardDroppedOnTile(ui, top, grid.GetTileView(at.Axial));
                ui.Free();
            }
            await Settle();
            bool cast = State.SpellsCastThisTurn > casts;
            if (report)
                DrillCheck($"{(top ? card.TopHalf : card.BottomHalf).Name} casts", cast, cast ? "cast" : "refused");
            return cast;
        }

        // ── Oath of the Pyre ────────────────────────────────────────────
        await Reset();
        Unit foe = await Dummy(At(3));
        ElementReactions.Imbue(At(1, t => grid.Distance(t.Axial, foe.CurrentTile.Axial) == 2), TileElementType.Fire, 1f, hero);
        ElementReactions.Imbue(At(4), TileElementType.Fire);   // the map's own Fire stays put
        await Cast("oath_of_the_pyre", true);
        DrillEqual("Fire attunement from the oath", 1, charges.Charges[ElementTag.Fire]);
        ElementalOaths.TurnStart(State, hero, GD.Print);
        DrillEqual("Pyre spreads one tile", 2, Owned(TileElementType.Fire));
        ElementalOaths.TurnStart(State, hero, GD.Print);
        DrillEqual("Pyre reaches the enemy", (int)TileElementType.Fire, (int)foe.CurrentTile.ElementType);
        int lit = Owned(TileElementType.Fire);
        Hold(ElementTag.Storm, 1);
        ElementalOaths.TurnStart(State, hero, GD.Print);
        DrillEqual("Pyre sleeps beside Storm attunement", lit, Owned(TileElementType.Fire));
        int before = foe.Stats.Health;
        Hold(ElementTag.Fire, 0);
        await Cast("oath_of_the_pyre", false);
        DrillEqual("Stoke the Coals", 2, before - foe.Stats.Health);

        // ── Oath of the Rime ────────────────────────────────────────────
        await Reset();
        foe = await Dummy(At(3));
        await Cast("oath_of_the_rime", true);
        before = foe.Stats.Health;
        foe.ApplyDamage(5, friend);
        DrillEqual("Rime leaves an unfrozen enemy alone", 5, before - foe.Stats.Health);
        foe.ApplyStatus("frozen", 1);
        before = foe.Stats.Health;
        foe.ApplyDamage(5, friend);
        DrillEqual("Rime on a Frozen enemy", 7, before - foe.Stats.Health);
        foe.Stats.StatusEffects.Clear();
        Hold(ElementTag.Ice, 3);
        await Cast("quench", true, foe.CurrentTile);
        DrillEqual("Rime's burst freezes for", 2, foe.Stats.StatusEffects.GetValueOrDefault("frozen"));

        // Black Ice: an enemy walks onto Frost and slides to the hero.
        await Reset();
        TileData far = At(4, t => grid.GetNeighbors(t.Axial).Select(grid.GetTile)
            .Any(n => n != null && n.CanEnter(hero) && grid.Distance(n.Axial, hero.CurrentTile.Axial) == 4));
        foe = await Dummy(far);
        TileData frost = grid.GetNeighbors(far.Axial).Select(grid.GetTile)
            .First(n => n != null && n.CanEnter(foe) && grid.Distance(n.Axial, hero.CurrentTile.Axial) == 4);
        ElementReactions.WriteRaw(frost, TileElementType.Frost);
        await Cast("oath_of_the_rime", false);
        DrillCheck("Black Ice waits", hero.HasStatus("black_ice"), string.Join(",", hero.Stats.StatusEffects.Keys));
        foe.PlaceOnTile(frost, MovementKind.Walked, new MoveContext(grid));
        DrillEqual("Black Ice stops it beside you", 1, grid.Distance(foe.CurrentTile.Axial, hero.CurrentTile.Axial));
        DrillCheck("Black Ice slows it and is spent", foe.HasStatus("slowed") && !hero.HasStatus("black_ice"), string.Join(",", foe.Stats.StatusEffects.Keys));

        // ── Oath of the Gale ────────────────────────────────────────────
        await Reset();
        bool Open(Vector2I at) => grid.GetTile(at) is { } t && t.CanEnter(hero);
        TileData beside = At(1, t => Open(t.Axial + (t.Axial - home.Axial)) && Open(t.Axial + 2 * (t.Axial - home.Axial)));
        Vector2I away = beside.Axial - home.Axial;
        foe = await Dummy(beside);
        await Cast("oath_of_the_gale", true);
        charges.Charges[ElementTag.Storm] = 0;
        await Cast("oath_of_the_gale", false, beside);
        DrillEqual("Squall pushes", 3, grid.Distance(home.Axial, foe.CurrentTile.Axial));
        DrillCheck("Gale leaves a trail of Storm", new[] { 1, 2 }.All(i => grid.GetTile(beside.Axial + away * i).ElementType == TileElementType.Lightning), $"{Owned(TileElementType.Lightning)} tiles");
        Unit second = await Dummy(grid.GetNeighbors(beside.Axial + away).Select(grid.GetTile)
            .First(t => t != null && t.CanEnter(hero) && t.ElementType == TileElementType.None));
        before = foe.Stats.Health;
        int other = second.Stats.Health;
        foe.PlaceOnTile(grid.GetTile(beside.Axial + away), MovementKind.Walked, new MoveContext(grid));
        DrillEqual("Gale conducts to a walker", 2, before - foe.Stats.Health);
        DrillEqual("Gale conducts to its neighbour", 2, other - second.Stats.Health);
        DrillEqual("Gale spares the holder", 60, hero.Stats.Health);

        // ── Oath of the Mountain ────────────────────────────────────────
        await Reset();
        await Cast("oath_of_the_mountain", true);
        for (int i = 0; i < 4; i++)
            ElementalOaths.TurnStart(State, hero, GD.Print);
        DrillEqual("Mountain stops at height", 3, home.Height);
        DrillEqual("Mountain armor over four turns", 1 + 2 + 3 + 3, hero.Stats.Armor);
        hero.Stats.Armor = 0;
        Hold(ElementTag.Earth, 0);
        await Cast("oath_of_the_mountain", false);
        DrillEqual("Stand Fast armor", 4, hero.Stats.Armor);
        ForcedMove.Push(grid, hero, away, 2);
        DrillCheck("Stand Fast holds you", hero.CurrentTile == home, $"{hero.CurrentTile.Axial}");

        // ── Call the Front ──────────────────────────────────────────────
        foreach (var (mode, kind, element) in new[] { (0, "storm", TileElementType.Lightning), (1, "snow", TileElementType.Frost), (2, "ash", TileElementType.Fire) })
        {
            await Reset();
            foe = await Dummy(At(2));
            // No element at 2 or more, or the cast's own auto-imbue would react with the weather.
            await Cast("call_the_front", true, null, 0, mode);
            DrillCheck($"{kind} is called", hero.Weather?.Kind == kind && hero.Weather.Rounds == 2, $"{hero.Weather?.Kind} {hero.Weather?.Rounds}");
            DrillEqual($"{kind} turns the enemy's tile", (int)element, (int)foe.CurrentTile.ElementType);
            DrillEqual($"{kind} damage", mode == 0 ? 3 : 0, 90 - foe.Stats.Health);
            DrillCheck($"{kind} slows", foe.HasStatus("slowed") == (mode == 1), string.Join(",", foe.Stats.StatusEffects.Keys));
            BattleWeather.Strike(State, hero);
            BattleWeather.Strike(State, hero);
            DrillCheck($"{kind} blows out after three rounds", hero.Weather == null, $"{hero.Weather?.Rounds}");
        }
        await Reset();
        await Cast("call_the_front", true, null, 0, 1);
        int ice = charges.Charges[ElementTag.Ice];
        await Cast("call_the_front", false);
        DrillCheck("Break the Weather ends it", hero.Weather == null && !State.FieldWeatherEnded, $"{hero.Weather?.Kind}");
        DrillEqual("Break the Weather attunement", ice + 2, charges.Charges[ElementTag.Ice]);
        await Reset();
        var raw = new Godot.Collections.Dictionary { ["weather"] = "storm" };
        var squall = new MapEventDef { Kind = "weather_turns", Round = 2, RepeatEvery = 1, Raw = raw };
        grid.InjectedMapEvents.Add(squall);
        bool sky = grid.ActiveMapEvents.First(e => e.Kind == "weather_turns") == squall;
        await Cast("call_the_front", false);
        DrillCheck("Break the Weather ends the field's own", State.FieldWeatherEnded && BattleWeather.FieldWeatherHeld(State), $"{State.FieldWeatherEnded}");
        if (sky)
            DrillEqual("Field weather attunement", 2, charges.Charges[ElementTag.Storm]);
        grid.InjectedMapEvents.Remove(squall);

        // ── Raise the Glacier ───────────────────────────────────────────
        await Reset();
        TileData wall = At(2);
        await Cast("raise_the_glacier", true, wall);
        DrillCheck("A Glacier rises", wall.Reaction == ElementReaction.Glacier && wall.IsBlocked, $"{wall.Reaction}");
        await Reset();
        TileData next = At(1);
        await Cast("raise_the_glacier", false, next);
        DrillCheck("No slide off bare ground", hero.CurrentTile == home && hero.Stats.Shield == 5, $"{hero.CurrentTile.Axial} {hero.Stats.Shield}");
        ElementReactions.WriteRaw(home, TileElementType.Frost);
        ElementReactions.WriteRaw(next, TileElementType.Frost);
        await Cast("raise_the_glacier", false, next);
        DrillCheck("Glissade slides one tile", hero.CurrentTile == next, $"{hero.CurrentTile.Axial}");

        // ── Backdraft ───────────────────────────────────────────────────
        // Damage is 1 over the printed number: the cast's own Fire attunement adds it.
        await Reset();
        foe = await Dummy(beside);
        await Cast("backdraft", true, beside);
        DrillEqual("Backdraft off Fire", 4, 90 - foe.Stats.Health);
        DrillEqual("Backdraft off Fire pushes nobody", 1, grid.Distance(home.Axial, foe.CurrentTile.Axial));
        await Reset();
        foe = await Dummy(beside);
        ElementReactions.WriteRaw(beside, TileElementType.Fire);
        await Cast("backdraft", true, beside);
        DrillEqual("Backdraft on Fire", 7, 90 - foe.Stats.Health);
        DrillEqual("Backdraft on Fire pushes", 3, grid.Distance(home.Axial, foe.CurrentTile.Axial));

        await Reset();
        foe = await Dummy(beside);
        await Cast("backdraft", false, beside);
        DrillCheck("Indraft without Fire only hurts", foe.CurrentTile == beside && foe.Stats.Health == 87, $"{foe.CurrentTile.Axial} {foe.Stats.Health}");
        await Reset();
        foe = await Dummy(beside);
        TileData blaze = grid.GetTile(beside.Axial + 2 * away);
        ElementReactions.WriteRaw(blaze, TileElementType.Fire);
        await Cast("backdraft", false, beside);
        DrillCheck("Indraft drags onto the Fire", foe.CurrentTile == blaze, $"{foe.CurrentTile.Axial}");
        DrillCheck("Indraft's Fire sears", foe.Stats.Health < 87, $"{foe.Stats.Health}");
        await Reset();
        foe = await Dummy(beside);
        second = await Dummy(grid.GetNeighbors(beside.Axial).Select(grid.GetTile)
            .First(t => t != null && t.CanEnter(hero) && t != home && t != blaze && grid.Distance(t.Axial, blaze.Axial) == 2));
        ElementReactions.WriteRaw(blaze, TileElementType.Fire);
        await Cast("backdraft", false, beside, 2);
        DrillEqual("Hungry Air drags the first onto the Fire", 1, new[] { foe, second }.Count(u => u.CurrentTile == blaze));
        DrillEqual("Hungry Air hurts only its target", 90, Math.Max(foe.Stats.Health, second.Stats.Health));

        // ── Cinder Cone ─────────────────────────────────────────────────
        await Reset();
        foe = await Dummy(At(2));
        await Cast("cinder_cone", true, foe.CurrentTile);
        DrillEqual("Cinder Cone damage", 4, 90 - foe.Stats.Health);
        DrillCheck("Cinder Cone lights the cone", foe.CurrentTile.ElementType == TileElementType.Fire && Owned(TileElementType.Fire) >= 3, $"{Owned(TileElementType.Fire)} tiles");
        foreach (var (tier, plates, wide) in new[] { (0, 2, false), (3, 5, true) })
        {
            await Reset();
            int reach = hero.Stats.BonusMoveRange;
            await Cast("cinder_cone", false, null, tier);
            DrillEqual($"Ash Step tier {tier} armor", plates, hero.Stats.Armor);
            DrillEqual($"Ash Step tier {tier} movement", tier == 0 ? 2 : 4, hero.Stats.BonusMoveRange - reach);
            hero.PlaceOnTile(grid.GetTile(home.Axial + away), MovementKind.Walked, new MoveContext(grid));
            DrillCheck($"Ash Step tier {tier} burns the tile you left", home.ElementType == TileElementType.Fire, $"{home.ElementType}");
            DrillCheck($"Ash Step tier {tier} trail width", Owned(TileElementType.Fire) > 1 == wide, $"{Owned(TileElementType.Fire)} tiles");
        }

        // ── Every half at every tier ────────────────────────────────────
        foreach (string id in new[] { "oath_of_the_pyre", "oath_of_the_rime", "oath_of_the_gale", "oath_of_the_mountain", "call_the_front", "raise_the_glacier", "backdraft", "cinder_cone" })
            for (int step = 2; step <= 9; step++)
            {
                await Reset();
                bool top = step % 2 == 0;
                foe = await Dummy(At(1));
                ElementReactions.WriteRaw(foe.CurrentTile, TileElementType.Fire);
                Hold(ElementTag.Storm, 1);
                TileData at = id == "raise_the_glacier" ? At(top ? 2 : 1) : id == "backdraft" || id == "cinder_cone" && top || id == "oath_of_the_gale" && !top ? foe.CurrentTile : null;
                bool cast = await Cast(id, top, at, step / 2, step % 3, report: false);
                DrillCheck($"{id} {(top ? "top" : "bottom")} tier {step / 2} casts", cast, cast ? "cast" : "refused");
                if (top && step >= 4 && id.StartsWith("oath") && id != "oath_of_the_gale")
                    DrillEqual($"{id} tier {step / 2} empties Storm", 0, charges.Charges[ElementTag.Storm]);
            }

        // Left in play for the rest of the fight, on the map's own ground.
        await Reset();
        foreach (var (tile, height) in land)
            tile.Height = height;
        foreach (TileData tile in land.Keys)
            grid.RebuildTileAndNeighbors(tile.Axial);
        await Cast("oath_of_the_pyre", true, null, 3);
        await Cast("oath_of_the_gale", true);
        await Cast("call_the_front", true, null, 0, 2);
        DrillEqual("Oaths left in play", 2, hero.Oaths.Count);
        foreach (Unit unit in PlayFoes())
            unit.Stats.Health = Math.Min(unit.Stats.Health, 30);

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Elementalist drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
