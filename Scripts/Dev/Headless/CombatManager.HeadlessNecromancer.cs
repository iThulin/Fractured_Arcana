#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessNecromancer.cs
//
// Purpose:        Cast every half of the redesigned Necromancer
//                 cards on a staged board in a real fight, check
//                 what each one did, then let the fight run on with
//                 risen enemies in it. A case asks for it with
//                 "drill": "necromancer".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, CombatManager.Tally.cs,
//                 tools/combat_playtest (suite "necromancer")
// See:            docs/class_identity_necromancer_v1.md
// ============================================================

public partial class CombatManager
{
    private const string DrillBody = "generic_soldier";
    private readonly List<string> _drillFailures = new();
    private int _drillChecks;

    private void DrillCheck(string what, bool passed, string found)
    {
        _drillChecks++;
        GD.Print($"[Drill] {(passed ? "ok" : "FAIL")} {what}: {found}");
        if (!passed)
            _drillFailures.Add($"{what} ({found})");
    }

    private void DrillEqual(string what, int wanted, int found) =>
        DrillCheck(what, wanted == found, $"wanted {wanted}, found {found}");

    private async Task RunNecromancerDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        var grief = (GriefAttunement)hero.Attunement;
        SelectUnit(hero);
        foreach (Unit foe in PlayFoes())
            foe.Stats.MaxHealth = foe.Stats.Health = 90;

        List<TileData> Near(Unit unit, int range) => grid.Tiles.Values
            .Where(t => t != null && grid.Distance(t.Axial, unit.CurrentTile.Axial) <= range && t.IsWalkable && !t.IsBlocked && !t.IsOccupied && !t.IsHazardous)
            .OrderBy(t => grid.Distance(t.Axial, unit.CurrentTile.Axial)).ToList();
        void Remember(TileData tile, MemorialStrength strength = MemorialStrength.Solid) =>
            State.Memorials.CreateMemorial(tile, "Drill", true, strength, 0);
        Unit Ghost(TileData tile, int hp = 8) => NecroEffectUtil.SpawnSpirit(State, "Spirit", tile, 0, hp, 4, 1, "Drill");
        List<Unit> Ghosts() => playerUnits.Where(u => IsValidActor(u) && u.IsSpirit).ToList();
        int Memorials() => State.Memorials.CountMemorials();
        int MemorialAt(TileData tile) => tile.HasMemorial ? 1 : 0;

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }

        // A clean board: no memorials, spirits or risen enemies, two wounded heroes, no Grief.
        async Task Reset(int startGrief = 0)
        {
            foreach (Unit unit in Ghosts().Concat(RisenUnits()).ToList())
                NecroEffectUtil.Dismiss(State, unit);
            await Settle();
            // A hallowed area lists one tile at a time.
            foreach (TileData tile in grid.Tiles.Values.Where(t => t.HasMemorial).ToList())
                State.Memorials.RemoveMemorial(tile);
            foreach (Unit foe in PlayFoes())
            {
                foe.Stats.Health = foe.Stats.MaxHealth;
                foe.Stats.StatusEffects.Clear();
            }
            State.ActiveEffects.Clear();
            State.FallenThisTurn.Clear();
            foreach (Unit unit in new[] { hero, friend })
            {
                unit.Stats.MaxHealth = 60;
                unit.Stats.Health = 30;
                unit.Stats.Shield = unit.Stats.Armor = 0;
            }
            hero.DeckData.Hand.Clear();
            hero.DeckData.DiscardPile.Clear();
            grief.SetChargesDirectly(startGrief);
        }

        List<Card> Fill(int count) => CardDatabase.Blueprints.Where(b => b.School == CardSchool.Necromancer)
            .Take(count).Select(CardDatabase.Instantiate).ToList();

        async Task<bool> Cast(string id, bool top, Unit target = null, TileData tile = null, int tier = 0, bool report = true)
        {
            Card card = tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName("necromancer_" + id))
                : CardUpgradeApplier.Apply("necromancer_" + id, top ? tier : 1, top ? 1 : tier);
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

        async Task<TileData> Fell(string mark = null)
        {
            TileData spot = Near(hero, 3).Last(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial));
            Unit body = SpawnRegistryUnit(DrillBody, spot, 1);
            await Settle();
            if (mark != null)
                await Cast(mark, true, body);
            body.ApplyDamage(999, hero);
            await Settle();
            return spot;
        }

        // Grief tiers: +2 HP at 1, +1 damage at 2, 2 more healing at 3.
        for (int level = 0; level <= 3; level++)
        {
            await Reset(level);
            Unit ghost = Ghost(Near(hero, 2)[0]);
            DrillEqual($"Spirit HP at {level} Grief", level >= 1 ? 10 : 8, ghost.Stats.Health);
            Unit foe = PlayFoes()[0];
            foe.Stats.Armor = foe.Stats.Shield = 0;
            int before = foe.Stats.Health;
            NecroEffectUtil.SpiritAttack(State, ghost, foe);
            GD.Print($"[Drill] a spirit at {level} Grief dealt {before - foe.Stats.Health}");
            Remember(Near(friend, 2)[0]);
            await Cast("a_seat_at_the_table", true, friend);
            DrillEqual($"A Seat at the Table at {level} Grief", 30 + 3 + (level >= 3 ? 2 : 0), friend.Stats.Health);
        }

        await Reset();
        Unit fallen = Ghost(Near(hero, 2)[0]);
        fallen.ApplyDamage(99);
        await Settle();
        DrillEqual("Grief when a spirit falls", 1, grief.Charges);

        await Reset();
        TileData[] ring = Near(hero, 2).Take(3).ToArray();
        foreach (TileData tile in ring)
            Remember(tile);
        await Cast("call_the_regulars", true);
        DrillEqual("Call the Regulars raises", 3, Ghosts().Count);
        await Cast("call_the_regulars", false);
        DrillCheck("Close Ranks armor", Ghosts().All(g => g.Stats.Armor == 2), string.Join(",", Ghosts().Select(g => g.Stats.Armor)));

        await Reset();
        TileData seat = Near(hero, 1)[0];
        Ghost(seat);
        Ghost(Near(hero, 3).First(t => grid.Distance(t.Axial, seat.Axial) == 1));
        await Cast("pallbearers", true, seat.Occupant);

        await Reset();
        Remember(seat);
        await Cast("pallbearers", false, null, seat);
        DrillCheck("Set Him Down", seat.Occupant is { IsSpirit: true, Stats.Health: 8 or 10 }, $"{seat.Occupant?.Name} {seat.Occupant?.Stats.Health}");

        await Reset();
        Remember(seat);
        await Cast("pour_one_out", false);
        DrillEqual("Lean on the Bar shield", 3, hero.Stats.Shield);
        await Cast("pour_one_out", true, null, seat);
        DrillEqual("Pour One Out spends its memorial", 0, MemorialAt(seat));
        DrillEqual("Grief for one memorial spent", 1, grief.Charges);
        DrillCheck("Pour One Out stays", State.ActiveEffects.Count > 0, $"{State.ActiveEffects.Count} effect(s)");

        await Reset();
        Unit purse = Ghost(seat, 9);
        await Cast("chip_in", true, purse);
        DrillCheck("Chip In shields", hero.Stats.Shield + friend.Stats.Shield == 9, $"{hero.Stats.Shield} and {friend.Stats.Shield}");
        DrillEqual("Chip In leaves a memorial", 1, MemorialAt(seat));
        DrillEqual("Chip In Grief", 1, grief.Charges);
        await Cast("chip_in", false);
        hero.Stats.Shield = 0;
        hero.ApplyDamage(500);
        await Settle();
        DrillEqual("On My Tab keeps you at", 1, hero.Stats.Health);
        DrillEqual("On My Tab spends the memorial", 0, Memorials());

        await Reset();
        friend.ApplyDamage(2);
        await Cast("a_seat_at_the_table", false);
        DrillEqual("Tell Me About It", 1, grief.Charges);

        await Reset();
        hero.Stats.Health = 60;
        Ghost(ring[0], 7);
        Ghost(ring[1], 5);
        await Cast("last_call", true);
        DrillEqual("Last Call heals", 42, friend.Stats.Health);
        DrillEqual("Last Call Grief", 2, grief.Charges);
        DrillEqual("Last Call leaves no spirits", 0, Ghosts().Count);

        await Reset();
        foreach (TileData tile in Near(hero, 1).Take(2))
            Remember(tile);
        await Cast("last_call", false);
        DrillEqual("One More Round heals you", 36, hero.Stats.Health);

        await Reset();
        hero.DeckData.DiscardPile.AddRange(Fill(8));
        hero.DeckData.DrawPile.AddRange(Fill(6));
        await Cast("rollcall_of_the_fallen", true);
        DrillEqual("Rollcall draws", 2, hero.DeckData.Hand.Count);
        int deck = hero.DeckData.DrawPile.Count;
        await Cast("rollcall_of_the_fallen", false);
        DrillEqual("Present puts one on the deck", deck + 1, hero.DeckData.DrawPile.Count);

        await Reset();
        Unit target = PlayFoes().Where(f => grid.Distance(PlayPosition(f), PlayPosition(hero)) <= 6
            && grid.HasLineOfSight(PlayPosition(hero), PlayPosition(f))).FirstOrDefault()
            ?? SpawnRegistryUnit(DrillBody, Near(hero, 3).Last(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial)), 1);
        target.Stats.MaxHealth = target.Stats.Health = 90;
        target.Stats.Armor = target.Stats.Shield = 0;
        await Cast("read_the_names", true);
        Remember(target.CurrentTile);
        hero.DeckData.DiscardPile.AddRange(Fill(3));
        int full = target.Stats.Health;
        await Cast("eulogy", true, target);
        GD.Print($"[Drill] Eulogy and Read the Names dealt {full - target.Stats.Health}");
        DrillCheck("Eulogy and Read the Names damage", full - target.Stats.Health >= 14, $"{full - target.Stats.Health}");
        DrillEqual("Eulogy Grief", 1, grief.Charges);
        TileData grave = Near(hero, 2).First(t => !t.HasMemorial);
        hero.DeckData.DiscardPile.AddRange(Fill(1));
        await Cast("eulogy", false, null, grave);
        DrillEqual("A Few Words leaves a memorial", 1, MemorialAt(grave));

        await Reset();
        hero.DeckData.DiscardPile.AddRange(Fill(10));
        await Cast("read_the_names", false);
        DrillEqual("Turn the Page Grief", 2, grief.Charges);
        DrillCheck("Turn the Page empties the discard", hero.DeckData.DiscardPile.Count <= 1, $"{hero.DeckData.DiscardPile.Count}");

        await Reset();
        await Cast("he_still_owes_me", false);
        DrillEqual("Mark It Paid with no death", 0, grief.Charges);
        await Fell("he_still_owes_me");
        DrillEqual("He Still Owes Me raises", 1, RisenUnits().Count());
        DrillEqual("Risen HP", 8, RisenUnits().First().Stats.Health);
        DrillCheck("Risen enemy has a plan", RisenUnits().First().CurrentIntent != null, $"{RisenUnits().First().CurrentIntent?.Kind}");
        grief.SetChargesDirectly(0);
        await Cast("he_still_owes_me", false);
        DrillEqual("Mark It Paid after a death", 1, grief.Charges);
        int hit = RisenUnits().First().AttackDamage;
        await Cast("settle_accounts", false);
        DrillEqual("Work It Off", hit + 2, RisenUnits().First().AttackDamage);
        int foes = PlayFoes().Sum(f => f.Stats.Health + f.Stats.Shield);
        await Cast("settle_accounts", true);
        DrillEqual("Settle Accounts empties the Tally", 0, RisenUnits().Count());
        DrillCheck("Settle Accounts strikes", PlayFoes().Sum(f => f.Stats.Health + f.Stats.Shield) < foes, $"{foes} to {PlayFoes().Sum(f => f.Stats.Health + f.Stats.Shield)}");

        await Reset();
        TileData corpse = await Fell();
        DrillEqual("An unmarked enemy stays down", 0, RisenUnits().Count());
        await Cast("borrow_the_body", true);
        DrillEqual("Borrow the Body turns", 2, RisenUnits().FirstOrDefault()?.RisenTurns ?? 0);
        if (!corpse.HasMemorial)
            Remember(corpse);
        await Cast("borrow_the_body", false, null, corpse);
        DrillEqual("Empty the Pockets spends the memorial", 0, MemorialAt(corpse));

        // The older cards heal only by spending a memorial, and hold instead of rooting.
        Unit Dummy()
        {
            TileData spot = Near(hero, 3).Last(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial));
            Unit body = SpawnRegistryUnit(DrillBody, spot, 1);
            body.Stats.MaxHealth = body.Stats.Health = 90;
            body.Stats.Armor = body.Stats.Shield = 0;
            return body;
        }
        foreach (var (id, top, tier, heals, pays) in new[]
        {
            ("communion", true, 0, 4, 1), ("communion", true, 2, 12, 1), ("communion", true, 3, 12, 1),
            ("call_to_purpose", false, 0, 4, 1), ("call_to_purpose", false, 2, 14, 1), ("call_to_purpose", false, 3, 7, 2),
            ("grief_strike", true, 2, 5, 1),
        })
        {
            await Reset();
            Unit body = Dummy();
            await Settle();
            await Cast(id, top, body, null, tier);
            DrillEqual($"{id} tier {tier} with no memorial heals", 30, hero.Stats.Health);
            DrillEqual($"{id} tier {tier} with no memorial gives Grief", 0, grief.Charges);
            Remember(id == "call_to_purpose" ? Near(hero, 1)[0] : body.CurrentTile, MemorialStrength.Strong);
            await Cast(id, top, body, null, tier);
            DrillEqual($"{id} tier {tier} heals", 30 + heals, hero.Stats.Health);
            DrillEqual($"{id} tier {tier} spends the memorial", 0, Memorials());
            DrillEqual($"{id} tier {tier} Grief", pays, grief.Charges);
            NecroEffectUtil.Dismiss(State, body);
            await Settle();
        }

        await Reset();
        Unit held = Dummy();
        Remember(Near(held, 1)[0]);
        await Cast("disturbed_rest", true, held, null, 4);
        DrillCheck("Mass Grave holds", held.HasStatus("tethered") && !held.HasStatus("rooted"), string.Join(",", held.Stats.StatusEffects.Keys));
        held.Stats.StatusEffects.Clear();
        await Cast("the_reckoning", true, null, null, 4);
        DrillCheck("The Day of Reckoning haunts", held.HasStatus("haunted"), string.Join(",", held.Stats.StatusEffects.Keys));
        NecroEffectUtil.Dismiss(State, held);
        await Settle();

        await Reset();
        await Cast("hollow_mantle", true, null, null, 2);
        Ghost(Near(hero, 2)[0]).ApplyDamage(99);
        await Settle();
        DrillEqual("Deep Mantle Grief for a fallen spirit", 2, grief.Charges);
        hero.RemoveStatus("immortal");

        // Every half of every card at every tier has to cast on a board that offers it all.
        foreach (CardBlueprint card in CardDatabase.Blueprints.Where(b => b.School == CardSchool.Necromancer).ToList())
            for (int step = 2; step <= 9; step++)
            {
                await Reset();
                bool top = step % 2 == 0;
                TileData stone = Near(hero, 1)[0];
                Remember(stone);
                Unit ghost = Ghost(Near(friend, 1).FirstOrDefault() ?? Near(hero, 2).Last());
                Ghost(Near(ghost, 1).FirstOrDefault() ?? Near(hero, 3).Last());
                Remember(Near(hero, 2).First(t => !t.HasMemorial));
                TileData fell = await Fell();
                Unit body = Dummy();
                Remember(body.CurrentTile);
                if (RisenUnits().Any() == false)
                    RaiseFallen(State.FallenThisTurn.LastOrDefault(f => !f.Rose && f.DefinitionId.Length > 0), 0, 0);
                State.FallenThisTurn.Add(new GameState.FallenRecord(DrillBody, "Drill", 1, 20, fell));
                hero.DeckData.DiscardPile.AddRange(Fill(6));
                await Settle();
                string id = card.Id["necromancer_".Length..];
                bool cast = false;
                foreach (TileData at in new[] { body.CurrentTile, ghost.CurrentTile, friend.CurrentTile, stone, hero.CurrentTile, Near(hero, 2).FirstOrDefault() })
                    if (!cast && at != null)
                    {
                        hero.DeckData.Hand.Clear();
                        cast = await Cast(id, top, at.Occupant, at, step / 2, report: false);
                    }
                DrillCheck($"{id} {(top ? "top" : "bottom")} tier {step / 2} casts", cast, cast ? "cast" : "refused");
                foreach (Unit foe in PlayFoes().Where(f => f.IsMidFightSummon).ToList())
                    NecroEffectUtil.Dismiss(State, foe);
                hero.Stats.StatusEffects.Clear();
                friend.Stats.StatusEffects.Clear();
                await Settle();
            }

        // Left in play for the rest of the fight: the Table, one borrowed and one owed enemy.
        await Reset();
        await Cast("the_long_table", true);
        await Fell();
        await Fell();
        DrillEqual("The Long Table raises one a round", 1, RisenUnits().Count());
        foreach (TileData tile in State.Memorials.GetAllMemorials().ToList())
            State.Memorials.RemoveMemorial(tile);
        Remember(Near(hero, 2)[0]);
        await Cast("the_long_table", false);
        DrillEqual("Come and Sit Down raises", 1, Ghosts().Count);
        DrillEqual("Come and Sit Down heals", 63, hero.Stats.Health + friend.Stats.Health);
        await Fell("he_still_owes_me");
        await Cast("borrow_the_body", true);
        DrillEqual("Risen enemies left in play", 3, RisenUnits().Count());
        foreach (Unit foe in PlayFoes())
            foe.Stats.Health = Math.Min(foe.Stats.Health, 20);

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Necromancer drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
