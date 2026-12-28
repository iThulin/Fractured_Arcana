#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessDruid.cs
//
// Purpose:        Cast the redesigned Druid cards on a staged board in
//                 a real fight, check what each one did, cast every
//                 half of every Druid card at every tier, then let the
//                 fight run on with the River, an Alpha and Woad in
//                 play. A case asks for it with "drill": "druid".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck,
//                 DrillEqual), CombatManager.Druid.cs,
//                 tools/combat_playtest (suite "druid")
// See:            docs/class_identity_druid_v1.md
// ============================================================

public partial class CombatManager
{
    private async Task RunDruidDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        var wilding = (WildingAttunement)hero.Attunement;
        GrowthManager growth = State.Growth;
        SelectUnit(hero);
        TileData heroStart = hero.CurrentTile, friendStart = friend.CurrentTile;

        bool Open(TileData t) => t != null && t.IsWalkable && !t.IsBlocked && !t.IsHazardous;
        bool Fertile(TileData t) => Open(t) && growth.GetProfile(t) is { MaxStage: >= GrowthManager.StageOldGrowth } p && p.Affinity != "Hostile";
        List<TileData> Around(Vector2I at, int range) => grid.Tiles.Values
            .Where(t => t != null && grid.Distance(t.Axial, at) <= range)
            .OrderBy(t => grid.Distance(t.Axial, at)).ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).ToList();

        // The stage: the roomiest level, fertile, empty ground on the map.
        TileData stage = grid.Tiles.Values.Where(t => t != null && Fertile(t) && (!t.IsOccupied || t.Occupant == hero))
            .OrderByDescending(t => Around(t.Axial, 3).Count(n => Fertile(n) && n.Height == t.Height && (!n.IsOccupied || n.Occupant == hero || n.Occupant == friend)))
            .ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).First();
        hero.PlaceOnTile(stage);
        List<TileData> At(int range) => Around(stage.Axial, range)
            .Where(t => grid.Distance(t.Axial, stage.Axial) == range && Fertile(t) && t.Height == stage.Height && !t.IsOccupied).ToList();
        friend.PlaceOnTile(At(2)[0]);
        TileData friendSpot = friend.CurrentTile;
        List<Unit> Beasts() => playerUnits.Where(u => IsValidActor(u) && u.IsWildlife).ToList();
        int Count(Func<TileData, bool> wanted) => grid.Tiles.Values.Count(t => t != null && wanted(t));

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }

        Unit dummy = null;
        async Task Reset(int charges = 0)
        {
            foreach (Unit unit in Beasts())
                NecroEffectUtil.Dismiss(State, unit);
            if (dummy != null && IsValidActor(dummy))
                NecroEffectUtil.Dismiss(State, dummy);
            dummy = null;
            await Settle();
            State.ActiveEffects.Clear();
            foreach (TileData tile in grid.Tiles.Values.Where(t => t != null))
            {
                if (GrowthManager.CanHarvest(tile))
                    growth.Harvest(tile);
                tile.CarcassTicks = 0;
            }
            foreach (Unit unit in new[] { hero, friend })
            {
                foreach (string status in unit.Stats.StatusEffects.Keys.ToList())
                    unit.RemoveStatus(status);
                unit.Stats.MaxHealth = 60;
                unit.Stats.Health = 30;
                unit.Stats.Shield = unit.Stats.Armor = 0;
            }
            hero.PlaceOnTile(stage);
            friend.PlaceOnTile(friendSpot);
            hero.DeckData.Hand.Clear();
            hero.DeckData.DiscardPile.Clear();
            hero.DeckData.DrawPile.Clear();
            hero.DeckData.DrawPile.AddRange(CardDatabase.Blueprints.Where(b => b.School == CardSchool.Druid).Take(12).Select(CardDatabase.Instantiate));
            wilding.Spend();
            if (charges > 0)
                wilding.GainCharges(charges);
            SelectUnit(hero);
        }

        Unit Dummy(TileData at)
        {
            Unit body = SpawnRegistryUnit(DrillBody, at, 1);
            body.Stats.MaxHealth = body.Stats.Health = 90;
            body.Stats.Armor = body.Stats.Shield = 0;
            dummy = body;
            return body;
        }

        void Grow(TileData tile, int to) => growth.Seed(tile, to, hero);

        Unit Beast(string kind, TileData at)
        {
            var before = Beasts();
            growth.SummonWildlifeAt(at, kind);
            Unit beast = Beasts().Except(before).Single();
            if (beast.CurrentTile != at && !at.IsOccupied)
                beast.PlaceOnTile(at);
            return beast;
        }

        async Task<bool> Cast(string id, bool top, Unit target = null, TileData tile = null, int tier = 0, bool report = true)
        {
            Card card = tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName("druid_" + id))
                : CardUpgradeApplier.Apply("druid_" + id, top ? tier : 1, top ? 1 : tier);
            hero.DeckData.Hand.Add(card);
            hero.Stats.MaxMana = Math.Max(hero.Stats.MaxMana, 20);
            hero.Stats.Mana = 20;
            string name = (top ? card.TopHalf : card.BottomHalf).Name;
            bool cast = PlayHalf(hero, card, top, target ?? hero, (tile ?? (target ?? hero).CurrentTile).Axial, "cast");
            for (int i = 0; i < 6; i++)
            {
                await PlayFrame();
                if (_activeChoice is not { } ask)
                    continue;
                _choiceSelected.Clear();
                _choiceSelected.AddRange(ask.Candidates.Take(ask.PickCount));
                OnChoiceConfirmed();
            }
            await Settle();
            if (report)
                DrillCheck($"{name} casts", cast, cast ? "cast" : "refused");
            return cast;
        }

        // ── The Grove-Tender ────────────────────────────────────────────
        await Reset();
        TileData near = At(1)[0];
        Grow(near, 2);
        await Cast("witness_the_land", true);
        DrillCheck("Witness the Land spreads the Thicket", Count(t => t.GrowthStage > 0) >= 2, $"{Count(t => t.GrowthStage > 0)} living");
        DrillCheck("Witness the Land Wilding", wilding.Charges >= 1, $"{wilding.Charges}");

        await Reset();
        foreach (TileData tile in At(1).Take(2))
            Grow(tile, 1);
        await Cast("witness_the_land", false);
        DrillEqual("Held by Green heals 2 a tile", 34, hero.Stats.Health);
        foreach (TileData tile in At(1))
            Grow(tile, 1);
        await Cast("witness_the_land", false);
        DrillEqual("Held by Green stops at 6", 40, hero.Stats.Health);

        await Reset();
        Grow(friend.CurrentTile, 2);
        await Cast("permitted_to_close", true, friend);
        DrillEqual("Permitted to Close heals 3 a stage", 36, friend.Stats.Health);
        friend.ApplyStatus("poisoned", 3);
        DrillCheck("The ward stops poison", !friend.HasStatus("poisoned"), string.Join(",", friend.Stats.StatusEffects.Keys));
        await Cast("permitted_to_close", false);
        DrillEqual("Ground Underfoot advances", 3, friend.CurrentTile.GrowthStage);

        // ── The Pack ────────────────────────────────────────────────────
        await Reset();
        Unit prey = Dummy(At(2)[0]);
        await Cast("scent_of_blood", true, prey);
        Unit wolf = Beast("Wolf", Around(prey.CurrentTile.Axial, 1).First(t => Open(t) && !t.IsOccupied));
        DrillEqual("Hunted adds 3 for a Wolf", 3, wolf.HuntBonusAgainst(prey));
        DrillEqual("Hunted adds nothing for you", 0, hero.HuntBonusAgainst(prey));
        int health = prey.Stats.Health;
        wolf.CurrentActionPoints = 1;
        SelectUnit(wolf);
        TryMartialAttack(wolf, prey);
        await Settle();
        DrillEqual("The Wolf bites the hunted enemy", wolf.AttackDamage + 3, health - prey.Stats.Health);
        prey.Stats.Health = 1;
        wolf.Stats.Health = 5;
        wolf.CurrentActionPoints = 1;
        TryMartialAttack(wolf, prey);
        await Settle();
        DrillEqual("The kill heals the Wolf", 9, wolf.Stats.Health);

        await Reset();
        Grow(At(1)[0], 1);
        await Cast("scent_of_blood", false);
        DrillEqual("Out of the Green calls a Wolf", 1, Beasts().Count(b => b.WildlifeKind == "wolf"));

        await Reset();
        prey = Dummy(At(2)[0]);
        TileData beside = Around(prey.CurrentTile.Axial, 1).First(t => Open(t) && !t.IsOccupied);
        wolf = Beast("Wolf", beside);
        await Cast("pack_tactics", true);
        wolf.CurrentActionPoints = 0;
        health = prey.Stats.Health;
        SelectUnit(wolf);
        TryMartialAttack(wolf, prey);
        await Settle();
        DrillEqual("Pack Tactics strikes with no AP", wolf.AttackDamage, health - prey.Stats.Health);
        DrillCheck("The free strike is spent", wolf.FreeStrikes == 0 && wolf.CurrentActionPoints == 0, $"{wolf.FreeStrikes} strike(s), {wolf.CurrentActionPoints} AP");
        TryMartialAttack(wolf, prey);
        await Settle();
        DrillEqual("A second strike needs AP", wolf.AttackDamage, health - prey.Stats.Health);
        prey.PlaceOnTile(Around(stage.Axial, 6).Last(t => Open(t) && !t.IsOccupied));
        TileData from = wolf.CurrentTile;
        SelectUnit(wolf);
        Vector2I step = grid.GetReachableTilesWithCost(wolf).Keys.First(a => a != from.Axial);
        DrillCheck("The free move reaches 2 tiles", grid.GetReachableTilesWithCost(wolf).Keys.All(a => grid.Distance(a, from.Axial) <= 2), $"{grid.GetReachableTilesWithCost(wolf).Count} tiles");
        TryMoveSelectedUnit(grid.GetTileView(step));
        await Settle();
        DrillCheck("Pack Tactics moves with no AP", wolf.CurrentTile != from && wolf.FreeMoveTiles == 0, $"moved {wolf.CurrentTile != from}, {wolf.FreeMoveTiles} left");
        wolf.PlaceOnTile(At(1)[0]);
        SelectUnit(hero);
        await Cast("pack_tactics", false);
        DrillEqual("Close Together armor", 3, wolf.Stats.Armor);

        await Reset();
        Unit boar = Beast("Boar", At(1)[0]);
        wolf = Beast("Wolf", At(1)[0]);
        DrillCheck("The Wolf has no Charge of its own", !wolf.HasBehaviorTag("charge"), "before the call");
        await Cast("alphas_call", true, boar);
        DrillCheck("The Alpha shares Charge", wolf.HasBehaviorTag("charge") && !wolf.HasOwnBehaviorTag("charge"), $"alpha radius {boar.AlphaRadius}");
        await Cast("alphas_call", true, wolf);
        DrillCheck("One Alpha at a time", boar.AlphaRadius == 0 && boar.HasBehaviorTag("pack"), $"{boar.AlphaRadius} and {wolf.AlphaRadius}");
        Grow(At(2)[0], 3);
        int beasts = Beasts().Count;
        await Cast("alphas_call", false);
        DrillEqual("What the Wood Sends", beasts + 1, Beasts().Count);

        await Reset();
        // A run of open level tiles for the Boar: from one side of you, past you, is not a line.
        TileData den = null, end = null;
        boar = Beast("Boar", At(2)[0]);
        foreach (TileData a in At(1).Concat(At(2)).Concat(At(3)))
        {
            boar.PlaceOnTile(a);
            end = At(1).Concat(At(2)).Concat(At(3)).FirstOrDefault(b => grid.Distance(a.Axial, b.Axial) == 3 && Around(b.Axial, 0).Any()
                && Enumerable.Range(1, 2).All(k => grid.GetTile(HexCoord.Round(a.Axial.X + (b.Axial.X - a.Axial.X) * k / 3f, a.Axial.Y + (b.Axial.Y - a.Axial.Y) * k / 3f)) is { } t
                    && Open(t) && !t.IsOccupied && t.Height == a.Height)
                && (a.Axial.X == b.Axial.X || a.Axial.Y == b.Axial.Y || a.Axial.X + a.Axial.Y == b.Axial.X + b.Axial.Y));
            if (end != null)
            {
                den = a;
                break;
            }
        }
        DrillCheck("There is room for a charge", den != null, $"{den?.Axial} to {end?.Axial}");
        prey = Dummy(end);
        health = prey.Stats.Health;
        await Cast("call_the_boar", false, prey);
        DrillEqual("Gore hits for the Boar's damage and 4", boar.AttackDamage + 4, health - prey.Stats.Health);
        DrillEqual("The Boar ran up to it", 1, grid.Distance(boar.CurrentTile.Axial, prey.CurrentTile.Axial));

        // ── The Woad Warband ────────────────────────────────────────────
        await Reset();
        await Cast("woad", true, friend);
        DrillEqual("Woad off living ground", 0, friend.WoadBonus);
        Grow(friend.CurrentTile, 1);
        DrillEqual("Woad on a Sapling", 2, friend.WoadBonus);
        growth.AdvanceTile(friend.CurrentTile);
        growth.AdvanceTile(friend.CurrentTile);
        DrillEqual("Woad on Old Growth", 3, friend.WoadBonus);
        int hand = hero.DeckData.Hand.Count;
        await Cast("woad", false);
        DrillEqual("Gather the Leaf draws", hand + 1, hero.DeckData.Hand.Count);

        await Reset();
        prey = Dummy(At(1)[0]);
        Grow(prey.CurrentTile, 2);
        health = prey.Stats.Health;
        await Cast("golden_sickle", true, prey);
        DrillEqual("Golden Sickle strikes", 6, health - prey.Stats.Health);
        DrillEqual("Golden Sickle heals 2 a stage", 34, hero.Stats.Health);
        DrillEqual("Golden Sickle harvests", 0, prey.CurrentTile.GrowthStage);
        await Cast("golden_sickle", false);
        DrillCheck("Stubble and Seed", hero.CurrentTile.GrowthStage == 1 && hero.Stats.Armor == 3, $"stage {hero.CurrentTile.GrowthStage}, armor {hero.Stats.Armor}");
        await Cast("riastrad", false);
        health = prey.Stats.Health;
        await Cast("golden_sickle", true, prey);
        DrillEqual("Woad sharpens the Sickle", 8, health - prey.Stats.Health);

        await Reset();
        Grow(friend.CurrentTile, 1);
        await Cast("warbands_blessing", true);
        DrillCheck("Warband's Blessing paints both", hero.HasStatus("woad") && friend.HasStatus("woad"), "woad");
        await Cast("warbands_blessing", false);
        DrillEqual("The Ground Remembers You heals who stands on growth", 33, friend.Stats.Health);
        DrillEqual("and nobody else", 30, hero.Stats.Health);

        await Reset();
        prey = Dummy(At(1)[0]);
        Grow(prey.CurrentTile, 1);
        await Cast("riastrad", true);
        DrillEqual("Ríastrad armor", 6, hero.Stats.Armor);
        health = prey.Stats.Health;
        hero.CurrentActionPoints = 1;
        SelectUnit(hero);
        TryMartialAttack(hero, prey);
        await Settle();
        DrillEqual("Ríastrad strikes", 7, health - prey.Stats.Health);
        DrillEqual("for 1 AP", 0, hero.CurrentActionPoints);
        DrillCheck("and roots on living ground", prey.HasStatus("rooted"), string.Join(",", prey.Stats.StatusEffects.Keys));

        // ── The Turning Year ────────────────────────────────────────────
        await Reset();
        prey = Dummy(At(2)[0]);
        Grow(prey.CurrentTile, 3);
        await Cast("leaf_fall", true, null, prey.CurrentTile);
        DrillCheck("Leaf-Fall drops the Old Growth", prey.CurrentTile is { IsDeadwood: true, GrowthStage: 0 }, $"stage {prey.CurrentTile.GrowthStage}");
        DrillEqual("Leaf-Fall poisons", 2, prey.Stats.StatusEffects.GetValueOrDefault("poisoned"));
        prey.RemoveStatus("poisoned");
        growth.RotUnder(new[] { prey });
        DrillEqual("Deadwood poisons an enemy at its turn", 1, prey.Stats.StatusEffects.GetValueOrDefault("poisoned"));
        TileData fallen = prey.CurrentTile;
        await Cast("samhain", false);
        DrillCheck("Clear the Fallen", !fallen.IsDeadwood && fallen.CarcassTicks > 0, $"deadwood {fallen.IsDeadwood}, carcass {fallen.CarcassTicks}");
        DrillEqual("Clear the Fallen draws 1", 1, hero.DeckData.Hand.Count);
        fallen.ClearOccupant(prey);
        fallen.TrySetOccupant(prey);
        await Cast("imbolc", false);
        DrillEqual("Something Under the Snow", 1, fallen.GrowthStage);

        await Reset(2);
        List<TileData> ring = At(1);
        Grow(ring[0], 3);
        Grow(ring[1], 1);
        await Cast("samhain", true);
        DrillCheck("Samhain fells the old", ring[0].IsDeadwood, $"stage {ring[0].GrowthStage}");
        DrillEqual("Samhain advances the young", 2, ring[1].GrowthStage);
        DrillEqual("Samhain leaves no Wilding", 0, wilding.Charges);

        await Reset();
        ring = At(1);
        Grow(ring[0], 2);
        Grow(ring[1], 2);
        await Cast("imbolc", true);
        int living = Count(t => t.GrowthStage > 0);
        growth.TickNow(hero);
        DrillEqual("Imbolc stops the spread", living, Count(t => t.GrowthStage > 0));
        wilding.Spend();
        ImbolcEffect hold = State.ActiveEffects.OfType<ImbolcEffect>().Single();
        for (int i = 0; i < 3; i++)
            hold.Tick(State);
        State.ActiveEffects.Remove(hold);
        hold.OnExpired(State);
        DrillEqual("Imbolc pays Wilding for living ground", 2, wilding.Charges);
        DrillCheck("Imbolc is over", !growth.IsHeld(hero), $"{State.ActiveEffects.Count} effect(s)");

        await Reset();
        Grow(At(2)[0], 1);
        await Cast("the_river_goes_where_it_wants", true);
        DrillCheck("The River offers a choice", SteerAction(hero, true) is { Enabled: true }, SteerAction(hero, true)?.Label ?? "no button");
        TileData aim = growth.SteerTargets(hero).Last();
        DrillCheck("Steering takes the tile", TrySteerGrowth(hero, aim.Axial), $"{aim.Axial}");
        growth.TickNow(hero);
        DrillCheck("The River goes where it is told", aim.GrowthStage > 0, $"stage {aim.GrowthStage}");
        DrillEqual("The choice is used up", 0, RiverFor(hero).Steered.Count);
        prey = Dummy(At(2)[0]);
        Grow(prey.CurrentTile, 1);
        await Cast("the_river_goes_where_it_wants", false);
        DrillCheck("The Banks Give Way", prey.CurrentTile.GrowthStage == 2 && prey.HasStatus("rooted"), $"stage {prey.CurrentTile.GrowthStage}");

        // ── The reworded cards ──────────────────────────────────────────
        await Reset();
        // Not behind your ally, or there is no way in.
        prey = Dummy(At(3).First(t => grid.Distance(t.Axial, friendSpot.Axial) > 1));
        await Cast("grasping_loam", true);
        DrillEqual("Grasping Loam leaves bare ground alone", 3, grid.Distance(prey.CurrentTile.Axial, stage.Axial));
        Grow(prey.CurrentTile, 1);
        await Cast("grasping_loam", true);
        DrillCheck("Grasping Loam drags and roots", grid.Distance(prey.CurrentTile.Axial, stage.Axial) == 2 && prey.HasStatus("rooted"), $"at {grid.Distance(prey.CurrentTile.Axial, stage.Axial)}");
        await Cast("pathmaker", false, prey);
        DrillCheck("Underfoot", prey.CurrentTile.GrowthStage == 2 && prey.HasStatus("slowed"), $"stage {prey.CurrentTile.GrowthStage}");

        await Reset();
        prey = Dummy(At(3).First(t => grid.Distance(t.Axial, friendSpot.Axial) > 1));
        Grow(prey.CurrentTile, 1);
        await Cast("nettle_bed", true);
        DrillCheck("Nettle Bed drags 2 and roots", grid.Distance(prey.CurrentTile.Axial, stage.Axial) == 1 && prey.HasStatus("rooted"), $"at {grid.Distance(prey.CurrentTile.Axial, stage.Axial)}");
        prey.RemoveStatus("rooted");
        health = prey.Stats.Health;
        await Cast("nettle_bed", false, prey, null, 4);
        DrillEqual("The Verge Closes hits", 8, health - prey.Stats.Health);
        DrillCheck("The Verge Closes seeds and roots", prey.CurrentTile.GrowthStage == 2 && prey.HasStatus("rooted"), $"stage {prey.CurrentTile.GrowthStage}");
        await Cast("hexweed", false, prey, null, 1);
        DrillEqual("Wither+ poisons for 3 turns", 3, prey.Stats.StatusEffects.GetValueOrDefault("poisoned"));

        // ── Poison runs out ─────────────────────────────────────────────
        // One enemy turn, in the order StartEnemyTurn and the enemy's own turn run it.
        void Suffer(Unit unit)
        {
            unit.TickStatuses();
            ProcessStatusEffects(new List<Unit> { unit });
            unit.TurnUnderway = true;
            unit.TickHarmfulStatuses();
        }
        await Reset();
        prey = Dummy(At(2)[0]);
        await Cast("hexweed", false, prey);
        prey.ApplyStatus("poisoned", 1);
        DrillEqual("A shorter poison adds nothing", 2, prey.Stats.StatusEffects.GetValueOrDefault("poisoned"));
        Suffer(prey);
        DrillEqual("Poison takes 3 max HP", 87, prey.Stats.MaxHealth);
        Suffer(prey);
        Suffer(prey);
        DrillEqual("Poison for 2 turns takes 6", 84, prey.Stats.MaxHealth);
        DrillCheck("Poison is over", !prey.HasStatus("poisoned"), string.Join(",", prey.Stats.StatusEffects.Keys));

        // Poison taken in the enemy turn, then Permitted to Close on yours: it is waited out.
        await Reset();
        friend.ApplyStatus("poisoned", 2);
        Suffer(friend);
        DrillEqual("One turn of poison on an ally", 57, friend.Stats.MaxHealth);
        Grow(friend.CurrentTile, 1);
        friend.ApplyStatus("poisoned", 2);
        await Cast("permitted_to_close", true, friend);
        Suffer(friend);
        DrillEqual("Permitted to Close holds the poison off", 57, friend.Stats.MaxHealth);
        friend.Stats.WitheredMaxHp = 0;

        // ── Fire and growth ─────────────────────────────────────────────
        await Reset();
        ring = At(1);
        foreach (TileData tile in ring.Take(4))
            Grow(tile, 3);
        growth.FallAsDeadwood(ring[3]);
        await Cast("imbolc", true);
        ElementReactions.Imbue(ring[0], TileElementType.Fire, 1f, hero);
        DrillEqual("Fire destroys Old Growth at once, under Imbolc too", 0, ring[0].GrowthStage);
        DrillCheck("Burned ground is open and leaves no carcass", !ring[0].BlocksLineOfSight && ring[0].CarcassTicks == 0, $"carcass {ring[0].CarcassTicks}");
        Grow(ring[0], 1);
        DrillEqual("Nothing takes root in Fire", 0, ring[0].GrowthStage);
        ElementReactions.Imbue(ring[1], TileElementType.Frost, 1f, hero);
        ElementReactions.Imbue(ring[1], TileElementType.Fire, 1f, hero);
        DrillEqual("Steam destroys nothing", 3, ring[1].GrowthStage);
        ElementReactions.Imbue(ring[3], TileElementType.Fire, 1f, hero);
        DrillCheck("Deadwood does not burn", ring[3].IsDeadwood, $"deadwood {ring[3].IsDeadwood}");
        TileData molten = Around(stage.Axial, 7).Last(Fertile);
        Grow(molten, 2);
        ElementReactions.Imbue(molten, TileElementType.Earth, 1f, hero);
        ElementReactions.Imbue(molten, TileElementType.Fire, 1f, hero);
        Grow(molten, 1);
        DrillCheck("Magma burns it too", molten.Reaction == ElementReaction.Magma && molten.GrowthStage == 0, $"{molten.Reaction}, stage {molten.GrowthStage}");
        CombatSim.Begin(State);
        ElementReactions.Imbue(ring[2], TileElementType.Fire, 1f, hero);
        CombatSim.End();
        DrillEqual("A preview burns nothing", 3, ring[2].GrowthStage);
        ElementReactions.WriteRaw(ring[0], TileElementType.None);
        ElementReactions.WriteRaw(ring[3], TileElementType.None);

        // Every half of every card at every tier has to cast on a board that offers it all.
        foreach (CardBlueprint card in CardDatabase.Blueprints.Where(b => b.School == CardSchool.Druid).ToList())
            for (int half = 2; half <= 9; half++)
            {
                await Reset();
                bool top = half % 2 == 0;
                prey = Dummy(At(1)[0]);
                Grow(prey.CurrentTile, 2);
                Grow(hero.CurrentTile, 1);
                Grow(friend.CurrentTile, 3);
                ring = At(1);
                Grow(ring[0], 3);
                Grow(ring[1], 1);
                growth.FallAsDeadwood(ring[0]);
                growth.LeaveCarcass(ring[2], hero);
                TileData line = Around(prey.CurrentTile.Axial, 1).FirstOrDefault(t => Open(t) && !t.IsOccupied && t != ring[1] && t != ring[2]
                    && Math.Abs(t.Height - prey.CurrentTile.Height) <= grid.CliffHeightThreshold);
                boar = Beast("Boar", line ?? At(1)[0]);
                hero.ApplyStatus("woad", 2);
                string id = card.Id["druid_".Length..];
                bool cast = false;
                foreach (TileData at in new[] { prey.CurrentTile, friend.CurrentTile, boar.CurrentTile, ring[1], hero.CurrentTile, At(2).FirstOrDefault() })
                    if (!cast && at != null)
                    {
                        hero.DeckData.Hand.Clear();
                        cast = await Cast(id, top, at.Occupant, at, half / 2, report: false);
                    }
                DrillCheck($"{id} {(top ? "top" : "bottom")} tier {half / 2} casts", cast, cast ? "cast" : "refused");
            }

        // Left in play for the rest of the fight: the River, an Alpha, a Boar and Woad.
        await Reset();
        hero.PlaceOnTile(heroStart);
        friend.PlaceOnTile(friendStart);
        TileData root = Around(heroStart.Axial, 2).First(t => Fertile(t) && !t.IsOccupied);
        Grow(root, 2);
        await Cast("the_river_goes_where_it_wants", true);
        Unit alpha = Beast("Wolf", Around(root.Axial, 2).First(t => Open(t) && !t.IsOccupied));
        Beast("Boar", Around(root.Axial, 2).First(t => Open(t) && !t.IsOccupied));
        await Cast("alphas_call", true, alpha);
        await Cast("woad", true, friend);
        await Cast("pack_tactics", true);
        hero.Stats.Health = friend.Stats.Health = 60;

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Druid drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
