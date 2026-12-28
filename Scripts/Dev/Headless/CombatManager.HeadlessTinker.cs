#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessTinker.cs
//
// Purpose:        Cast every half of the redesigned Tinker cards on a
//                 staged board in a real fight, check what each one
//                 did, then let the fight run on with constructs,
//                 parts and links in it. A case asks for it with
//                 "drill": "tinker".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, CombatManager.Constructs.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck),
//                 tools/combat_playtest (suite "tinker")
// See:            docs/class_identity_tinker_v1.md
// ============================================================

public partial class CombatManager
{
    private async Task RunTinkerDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        var ledger = (TinkerAttunement)hero.Attunement;
        SelectUnit(hero);
        foreach (Unit foe in PlayFoes())
            foe.Stats.MaxHealth = foe.Stats.Health = 90;

        List<TileData> Open(Unit from, int min, int max) => grid.Tiles.Values
            .Where(t => t != null && t.IsWalkable && !t.IsBlocked && !t.IsOccupied && !t.IsHazardous
                && grid.Distance(t.Axial, from.CurrentTile.Axial) >= min && grid.Distance(t.Axial, from.CurrentTile.Axial) <= max
                && grid.HasLineOfSight(from.CurrentTile.Axial, t.Axial))
            .OrderBy(t => grid.Distance(t.Axial, from.CurrentTile.Axial)).ToList();
        Unit Build(string kind, TileData tile = null) => State.OnSummonRequested(kind, tile ?? Open(hero, 1, 2)[0], 0);
        List<Unit> Mine() => ConstructRegistry.All(State, 0).ToList();
        int Lost(Unit unit) => unit.Stats.MaxHealth - unit.Stats.Health;

        // A soldier that stands still and takes notes.
        Unit Dummy(TileData tile)
        {
            Unit body = SpawnRegistryUnit(DrillBody, tile, 1);
            body.Stats.MaxHealth = body.Stats.Health = 200;
            body.Stats.Armor = body.Stats.Shield = 0;
            return body;
        }

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }

        async Task Reset()
        {
            ledger.OnCombatStart();
            foreach (Unit unit in Mine().Concat(PlayFoes().Where(f => f.IsMidFightSummon)).ToList())
                NecroEffectUtil.Dismiss(State, unit);
            await Settle();
            ledger.OnCombatStart();
            State.LastLostConstruct = null;
            State.ActiveEffects.Clear();
            State.OncePerFightSpent.Clear();
            ConduitLinkSystem.Clear();
            foreach (Unit unit in new[] { hero, friend })
            {
                unit.Stats.MaxHealth = unit.Stats.Health = 60;
                unit.Stats.Shield = unit.Stats.Armor = 0;
                unit.Stats.StatusEffects.Clear();
            }
            hero.DeckData.Hand.Clear();
        }

        Card Make(string id, bool top, int tier) => tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName("tinker_" + id))
            : CardUpgradeApplier.Apply("tinker_" + id, top ? tier : 1, top ? 1 : tier);

        // The second tile answers a card with two picks. The last value answers a choice.
        async Task<bool> Cast(string id, bool top, Unit target = null, TileData tile = null, TileData second = null, int tier = 0, bool? wanted = true, int pick = 0)
        {
            Card card = Make(id, top, tier);
            hero.DeckData.Hand.Add(card);
            hero.Stats.MaxMana = Math.Max(hero.Stats.MaxMana, 20);
            hero.Stats.Mana = 20;
            string name = (top ? card.TopHalf : card.BottomHalf).Name;
            bool cast = PlayHalf(hero, card, top, target ?? hero, (tile ?? (target ?? hero).CurrentTile).Axial, "cast", second);
            for (int i = 0; i < 6; i++)
            {
                await PlayFrame();
                if (_activeChoice is not { } ask)
                    continue;
                _choiceSelected.Clear();
                _choiceSelected.AddRange(ask.Candidates.Skip(pick).Take(ask.PickCount));
                OnChoiceConfirmed();
            }
            await Settle();
            hero.DeckData.Hand.Remove(card);
            if (wanted is { } should)
                DrillCheck($"{name} {(should ? "casts" : "is refused")}", cast == should, cast ? "cast" : "refused");
            return cast;
        }

        // Parts: two to a construct, chips on the nameplate, one Schematics each when lost.
        await Reset();
        Unit turret = Build("turret");
        await Cast("bolt_on_furnace", true, turret);
        DrillEqual("Furnace damage", 8, turret.AttackDamage);
        await Cast("plating_kit", true, turret);
        DrillEqual("Plating HP", 16, turret.Stats.Health);
        DrillEqual("Plating armor", 2, turret.Stats.Armor);
        DrillEqual("Chips for two parts", 2, StatusCatalog.Collect(turret).Count(c => c.Key.StartsWith("part:")));
        await Cast("bolt_on_grapple", true, turret, wanted: false);
        Unit other = Build("turret");
        await Cast("plating_kit", false, turret, second: other.CurrentTile, pick: 1);
        DrillCheck("Refit moves the chosen part", turret.Parts.Single().Name == "Furnace" && other.Parts.Single().Name == "Plating",
            $"{string.Join(",", turret.Parts.Select(p => p.Name))} and {string.Join(",", other.Parts.Select(p => p.Name))}");
        DrillEqual("Refit takes the HP along", 10, turret.Stats.MaxHealth);
        await Cast("bolt_on_furnace", false);
        DrillEqual("Leather Apron with a part", 5, hero.Stats.Armor);
        Unit bait = Dummy(Open(other, 2, 2)[0]);
        DrillCheck("Plating draws an enemy", FindNearestPlayerUnit(bait) == other, $"{FindNearestPlayerUnit(bait)?.Name}");
        turret.KillFromEffect();
        await Settle();
        DrillEqual("Schematics for a construct and its part", 2, ledger.Tier);
        DrillEqual("The next construct is stronger", 12, Build("turret").Stats.Health);

        await Reset();
        await Cast("bolt_on_furnace", false);
        DrillEqual("Leather Apron alone", 3, hero.Stats.Armor);
        Unit sketch = Build("prototype");
        await Cast("bolt_on_furnace", true, sketch);
        await Cast("bolt_on_grapple", true, sketch);
        await Cast("conduit_feedback", false, sketch);
        DrillEqual("Prototype doubles its parts", 4 + 6 + 4, sketch.AttackDamage);
        Unit prey = Dummy(Open(sketch, 3, 3)[0]);
        await PlayFrame();
        bool shot = ConstructFire(sketch, prey, 0);
        DrillCheck("Prototype shot", shot && Lost(prey) == 14, $"{Lost(prey)} damage");
        DrillEqual("Two Furnace Heat", 2, sketch.Heat);
        DrillEqual("Double Grapple pull", 1, grid.Distance(sketch.CurrentTile, prey.CurrentTile));

        // Emplacement.
        await Reset();
        turret = Build("turret");
        other = Build("cannon");
        DrillEqual("Cannon setup", 1, other.SetupTurnsRemaining);
        await Cast("firing_solution", false, other);
        DrillEqual("Sight Adjustment", 0, other.SetupTurnsRemaining);
        TileData range = Open(hero, 1, 6).FirstOrDefault(t => new[] { turret, other }.All(c =>
            grid.Distance(c.CurrentTile.Axial, t.Axial) is >= 1 and <= 3 && grid.HasLineOfSight(c.CurrentTile.Axial, t.Axial)));
        prey = Dummy(range);
        await Cast("firing_solution", true, prey);
        DrillEqual("Firing Solution", 5 + 1 + 8 + 1, Lost(prey));
        await Cast("artificer_s_magnum_opus", false);
        DrillEqual("Full Salvo", 15 + 5 + 8, Lost(prey));
        await Cast("deploy_mortar", false);
        DrillCheck("Sandbags", Mine().All(c => c.Stats.Armor == 3), string.Join(",", Mine().Select(c => c.Stats.Armor)));

        await Reset();
        await Cast("deploy_mortar", true, null, Open(hero, 1, 2)[0]);
        Unit mortar = Mine().Single();
        mortar.SetupTurnsRemaining = 0;
        prey = Dummy(Open(mortar, 2, 3)[0]);
        DrillCheck("A Mortar cannot hit close", !ConstructFire(mortar, prey, 0), $"{Lost(prey)} damage");
        Unit far = Dummy(Open(mortar, 4, 6)[0]);
        DrillCheck("A Mortar hits far", ConstructFire(mortar, far, 0) && Lost(far) == 6, $"{Lost(far)} damage");
        far.PlaceOnTile(grid.Tiles.Values.First(t => t.IsWalkable && !t.IsBlocked && !t.IsOccupied
            && grid.Distance(t.Axial, mortar.CurrentTile.Axial) is >= 4 and <= 6), MovementKind.Teleport);

        // Heat and Burnout.
        await Reset();
        turret = Build("turret", Open(hero, 1, 1)[0]);
        prey = Dummy(Open(turret, 1, 1)[0]);
        turret.AddHeat(3);
        await Cast("vent", true, turret);
        DrillEqual("Vent damage", 3, Lost(prey));
        DrillEqual("Vent spares you", 0, Lost(hero));
        DrillEqual("Vent empties the Heat", 0, turret.Heat);
        await Cast("vent", true, turret, wanted: false);
        turret.Stats.Health = 5;
        await Cast("vent", false, turret);
        DrillEqual("Stoke repairs", 8, turret.Stats.Health);
        DrillEqual("Stoke Heat", 1, turret.Heat);
        await Cast("redline", false, turret, wanted: false);
        turret.AddHeat(1);
        await Cast("redline", true);
        DrillEqual("Redline fires, then Burnout", 3 + (5 + 4) + 4, Lost(prey));
        DrillEqual("Burnout hurts you", 4, Lost(hero));
        DrillEqual("Burnout destroys it", 0, Mine().Count);
        DrillEqual("Schematics for a Burnout", 1, ledger.Tier);

        await Reset();
        await Cast("controlled_demolition", true);
        turret = Build("turret", Open(hero, 1, 1)[0]);
        turret.AddHeat(9);
        ConstructActNow(turret);
        await Settle();
        DrillEqual("Controlled Demolition spares you", 0, Lost(hero));
        DrillEqual("Controlled Demolition Schematics", 2, ledger.Tier);
        await Reset();
        turret = Build("turret", Open(hero, 1, 1)[0]);
        prey = Dummy(Open(turret, 1, 1)[0]);
        turret.AddHeat(5);
        await Cast("redline", false, turret);
        DrillEqual("Blow the Valve", 10, Lost(prey));
        DrillEqual("Blow the Valve spares you", 0, Lost(hero));

        await Reset();
        turret = Build("turret");
        TileData site = turret.CurrentTile;
        await Cast("controlled_demolition", false, turret, wanted: false);
        hero.DeckData.Hand.Add(Make("deploy_cannon", true, 0));
        await Cast("controlled_demolition", false, turret);
        DrillCheck("Clear the Site", site.Occupant?.ConstructKind == "cannon", $"{site.Occupant?.Name}");
        DrillEqual("Clear the Site uses the card", 0, hero.DeckData.Hand.Count);

        // The Conduit Network.
        await Reset();
        turret = Build("turret", Open(hero, 1, 1)[0]);
        await Cast("daisy_chain", true, turret, second: hero.CurrentTile);
        prey = Dummy(Open(turret, 1, 3).First(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial)));
        await Cast("conduit_bolt", true, prey);
        DrillEqual("Daisy Chain answers a spell once", 6 + 5, Lost(prey));
        turret.Stats.Health = 4;
        await Cast("daisy_chain", false);
        DrillEqual("Shared Current", 6, turret.Stats.Health);
        await Cast("ground_fault", true, wanted: false);
        await Cast("ground_fault", false, hero);
        DrillCheck("Trip the Breaker", hero.Stats.Shield == 4 && turret.Stats.Shield == 4 && !ConduitLinkSystem.IsLinked(hero), $"{hero.Stats.Shield} and {turret.Stats.Shield}");

        await Reset();
        prey = Dummy(Open(hero, 2, 3)[0]);
        far = Dummy(Open(hero, 2, 4)[0]);
        await Cast("capacitor_bank", true, null, Open(hero, 1, 2)[0]);
        Unit bank = Mine().Single();
        await Cast("capacitor_bank", false, wanted: false);
        ConduitLinkSystem.CreatePair(prey, far, LinkMode.Split, 0, 0);
        await Cast("ground_fault", true);
        DrillCheck("Ground Fault", Lost(prey) == 4 && Lost(far) == 4, $"{Lost(prey)} and {Lost(far)}");
        DrillEqual("Volts for two hits", 2, bank.Volts);
        foreach (Unit foe in PlayFoes().Where(f => f != prey && f != far).ToList())
            DrillCheck("The dummies stand nearest", grid.Distance(bank.CurrentTile, foe.CurrentTile) >= grid.Distance(bank.CurrentTile, prey.CurrentTile), foe.Name);
        await Cast("capacitor_bank", false);
        DrillCheck("Discharge", Lost(prey) == 8 && Lost(far) == 8 && bank.Volts == 0, $"{Lost(prey)}, {Lost(far)}, {bank.Volts} Volts");
        await Cast("conductors_baton", true, prey);
        DrillCheck("Conductor's Baton", Lost(prey) == 12 && Lost(far) == 12, $"{Lost(prey)} and {Lost(far)}");

        // Write It Down.
        await Reset();
        await Cast("write_it_down", false, null, Open(hero, 1, 2)[0], wanted: false);
        await Cast("prototype", false);
        DrillEqual("Field Notes", 1, ledger.Tier);
        await Cast("write_it_down", true);
        turret = Build("turret");
        await Cast("bolt_on_furnace", true, turret);
        turret.KillFromEffect();
        await Settle();
        DrillEqual("Doubled Schematics, part kept", 3, ledger.Tier);
        other = Build("turret");
        DrillCheck("The part moves on", other.Parts.Count == 1 && ledger.WaitingParts.Count == 0, $"{other.Parts.Count} part(s)");
        other.KillFromEffect();
        await Settle();
        await Cast("write_it_down", false, null, Open(hero, 1, 2)[0]);
        DrillEqual("The copy has its part and the kept one", 2, Mine().Single().Parts.Count);

        // The reworded cards.
        await Reset();
        prey = Dummy(Open(hero, 3, 3)[0]);
        await Cast("impact_calculus", true, prey, wanted: false);
        await Cast("conduit_link", false, prey);
        DrillEqual("Clamp with no construct", 3, grid.Distance(hero.CurrentTile, prey.CurrentTile));
        turret = Build("turret", Open(hero, 1, 1).OrderBy(t => grid.Distance(t.Axial, prey.CurrentTile.Axial)).First());
        await Cast("impact_calculus", true, prey);
        DrillEqual("Impact Calculus", 4 + 8, Lost(prey));
        DrillEqual("Impact Calculus recoil", 4, Lost(turret));
        await Cast("conductors_baton", false, turret);
        DrillEqual("Shock Coupling", 1, Lost(turret));
        await Cast("conduit_link", false, prey);
        DrillEqual("Clamp pulls to the construct", 1, grid.Distance(turret.CurrentTile, prey.CurrentTile));
        await Cast("shock_net", true, prey);
        DrillCheck("Shock Net", prey.HasStatus("slowed") && !prey.HasStatus("rooted") && Lost(prey) == 20, $"{Lost(prey)} damage");
        await Cast("chainflex", false, turret, second: Open(turret, 1, 2)[0]);
        DrillCheck("Redeploy sits out", turret.SitsOut && !ConstructFire(turret, prey, 0), $"{turret.SitsOut}");
        await Cast("overclock", false);
        await Cast("voltaic_lattice", false, null, Open(prey, 1, 2).First(t => grid.Distance(t.Axial, hero.CurrentTile.Axial) <= 4));
        Unit disruptor = Mine().Single(c => c.PulseAttack);
        DrillEqual("Pre-Assembly HP", 9, disruptor.Stats.Health);
        prey.Stats.StatusEffects.Clear();
        int before = Lost(prey);
        await RunConstructPhase();
        DrillEqual("Disruptor damage", 6, Lost(prey) - before);
        DrillCheck("Disruptor slows", prey.HasStatus("slowed"), string.Join(",", prey.Stats.StatusEffects.Keys));
        DrillCheck("Redeploy lasts one phase", !turret.SitsOut, $"{turret.SitsOut}");

        await Reset();
        hero.School = CardSchool.Adept;
        hero.InitializeAttunement();
        DrillEqual("Construct cap without a Tinker", 2, GetConstructCap(0));
        hero.School = CardSchool.Tinker;
        hero.InitializeAttunement();
        ledger = (TinkerAttunement)hero.Attunement;

        // Every half of every card at every tier has to cast on a board that offers it all. The
        // seed picks a third of the cards, so the suite's three drill cases cover them together.
        foreach (CardBlueprint card in CardDatabase.Blueprints.Where(b => b.School == CardSchool.Tinker)
            .OrderBy(b => b.Id, StringComparer.Ordinal).Where((_, i) => i % 3 == HeadlessCombat.Case.Seed % 3).ToList())
            for (int step = 0; step <= 9; step++)
            {
                string id = card.Id["tinker_".Length..];
                if (step >= 2 && id == "conductors_baton")
                    continue;   // it has no upgrades yet
                await Reset();
                Build("turret").KillFromEffect();
                await Settle();
                ledger.OnCombatStart();
                hero.DeckData.Hand.Add(Make("deploy_cannon", true, 0));
                bank = Build("capacitor");
                bank.Volts = 3;
                Unit hot = Build("turret", Open(hero, 1, 2)[0]);
                ConstructParts.Attach(hot, new ConstructPart { Name = "Test", Damage = 1, Hp = 1 });
                hot.AddHeat(6);
                Unit cold = Build("cannon");
                TileData spot = Open(hot, 1, 3).First(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial) && grid.Distance(t.Axial, hero.CurrentTile.Axial) <= 3);
                Unit body = Dummy(spot);
                far = Dummy(Open(body, 1, 3)[0]);
                ConduitLinkSystem.CreatePair(body, far, LinkMode.Mirror, 0, 0);
                ConduitLinkSystem.CreatePair(hero, hot, LinkMode.Split, 0, 0);
                await PlayFrame();
                bool cast = false;
                var aims = new[] { body.CurrentTile, hot.CurrentTile, cold.CurrentTile, hero.CurrentTile, Open(hero, 1, 2).FirstOrDefault() };
                var seconds = new[] { cold.CurrentTile, hero.CurrentTile, Open(hot, 1, 2).FirstOrDefault() };
                foreach (TileData at in aims.Where(t => t != null))
                    foreach (TileData second in seconds)
                        if (!cast)
                            cast = await Cast(id, step % 2 == 0, at.Occupant, at, second, step / 2, wanted: null);
                DrillCheck($"{id} {(step % 2 == 0 ? "top" : "bottom")} tier {step / 2} casts", cast, cast ? "cast" : "refused");
            }

        // Left in play for the rest of the fight: parts, a relay link, a Capacitor and both rules.
        await Reset();
        await Cast("write_it_down", true);
        await Cast("controlled_demolition", true);
        turret = Build("turret");
        await Cast("bolt_on_furnace", true, turret);
        await Cast("bolt_on_grapple", true, turret);
        await Cast("daisy_chain", true, turret, second: hero.CurrentTile);
        Build("capacitor");
        sketch = Build("prototype");
        await Cast("plating_kit", true, sketch);
        Build("mortar");
        foreach (Unit foe in PlayFoes())
            foe.Stats.Health = Math.Min(foe.Stats.Health, 30);

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Tinker drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
